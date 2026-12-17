using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Domain.Roadtrips;
using RoadtripPlanner.Infrastructure.Persistence.Repositories;
using RoadtripPlanner.Infrastructure.Persistence;
using RoadtripPlanner.IntegrationTests.Support;

namespace RoadtripPlanner.IntegrationTests.Api;

[Collection(PostgreSqlCollection.Name)]
public sealed class RoadtripApiTests : IAsyncDisposable
{
    private const string RoadtripRoute = "/api/roadtrip";
    private const string CountriesRoute = "/api/countries";
    private const string UserIdHeader = "X-User-ID";
    private readonly string _userId = PostgresFixture.NewUser();
    private readonly Lazy<HttpClient> _publicClient;
    private readonly Lazy<HttpClient> _userClient;
    private readonly WebApplicationFactory<global::Program> _factory;

    private HttpClient PublicClient => _publicClient.Value;
    private HttpClient UserClient => _userClient.Value;
    public RoadtripApiTests(PostgresFixture fixture)
    {
        _factory = CreateApiFactory(fixture);
        _publicClient = new(() => CreateClient());
        _userClient = new(() => CreateClient(_userId));
    }

    [Fact]
    public async Task GivenCountryCatalogueWhenRequestedThenReturnsExpectedContractAndPaginationAsync()
    {
        // Given: the seeded country catalogue
        // When
        using var response = await PublicClient.GetAsync($"{CountriesRoute}?page=1&pageSize=100", TestContext.Current.CancellationToken);

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(CatalogueCountryCount, json.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, json.GetProperty("totalPages").GetInt32());
        var items = json.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(CatalogueCountryCount, items.Length);
        var france = Assert.Single(items, x => x.GetProperty("cca3").GetString() == FranceCountryCode);
        Assert.Equal(new[] { "capital", "cca3", "flag", "name", "population", "region" }, france.EnumerateObject().Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal("France", france.GetProperty("name").GetProperty("common").GetString());
        Assert.Equal(JsonValueKind.Array, france.GetProperty("capital").ValueKind);
        Assert.Equal(JsonValueKind.String, france.GetProperty("flag").ValueKind);
        Assert.Equal(69081996L, france.GetProperty("population").GetInt64());
    }

    [Theory]
    [InlineData("", 1, 10)]
    [InlineData("?page=2", 2, 10)]
    [InlineData("?pageSize=5", 1, 5)]
    public async Task GivenOmittedPaginationParametersWhenCountriesRequestedThenUsesDefaultsAsync(
        string queryString, int expectedPage, int expectedPageSize)
    {
        // Given: the seeded country catalogue
        // When
        using var response = await PublicClient.GetAsync($"{CountriesRoute}{queryString}", TestContext.Current.CancellationToken);

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(expectedPage, json.GetProperty("page").GetInt32());
        Assert.Equal(expectedPageSize, json.GetProperty("pageSize").GetInt32());
        Assert.Equal(expectedPageSize, json.GetProperty("items").GetArrayLength());
        Assert.Equal(CatalogueCountryCount, json.GetProperty("totalCount").GetInt32());
        Assert.Equal((int)Math.Ceiling((double)CatalogueCountryCount / expectedPageSize),
            json.GetProperty("totalPages").GetInt32());
    }

    [Theory]
    [InlineData("0", "10")]
    [InlineData("1", "101")]
    [InlineData("bad", "10")]
    public async Task GivenInvalidPaginationWhenCountriesRequestedThenReturnsBadRequestAsync(string page, string pageSize)
    {
        // Given: the seeded country catalogue
        // When
        using var response = await PublicClient.GetAsync($"{CountriesRoute}?page={page}&pageSize={pageSize}", TestContext.Current.CancellationToken);

        // Then
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GivenNewUserWhenRoadtripRequestedThenItIsEmptyAsync()
    {
        // Given: a new user without a roadtrip
        // When
        using var response = await UserClient.GetAsync(RoadtripRoute);

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await ReadJsonAsync(response)).GetProperty("countries").GetArrayLength());
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("multiple")]
    [InlineData("invalid")]
    public async Task GivenInvalidIdentityWhenRoadtripAccessedThenRejectsAllOperationsAsync(string scenario)
    {
        // Given
        using var client = CreateClientWithInvalidIdentity(scenario);

        // When
        using var get = await client.GetAsync(RoadtripRoute);
        using var put = await ReplaceRoadtripAsync(client, FranceCountryCode);
        using var post = await AddCountryAsync(client, FranceCountryCode);
        using var delete = await RemoveCountryAsync(client, FranceCountryCode);
        // Then
        foreach (var response in new[] { get, put, post, delete })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("INVALID_USER_HEADER", (await ReadJsonAsync(response)).GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task GivenNewUserWhenRoadtripModifiedThenOrderAndDeletionRulesAreRespectedAsync()
    {
        // Given: a new user without a roadtrip
        // When
        using var put = await ReplaceRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode);

        // When
        using var add = await AddCountryAsync(UserClient, LowercaseItalyCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        // When
        using var remove = await RemoveCountryAsync(UserClient, SpainCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, ItalyCountryCode);

        // When
        using var again = await RemoveCountryAsync(UserClient, SpainCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, ItalyCountryCode);

        // When
        using var reorder = await ReplaceRoadtripAsync(UserClient, ItalyCountryCode, FranceCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.OK, reorder.StatusCode);
        await AssertRoadtripAsync(UserClient, ItalyCountryCode, FranceCountryCode);

        // When
        using var clear = await ReplaceRoadtripAsync(UserClient);
        // Then
        Assert.Equal(HttpStatusCode.OK, clear.StatusCode);
        await AssertRoadtripAsync(UserClient);
    }

    [Theory]
    [InlineData(UnknownCountryCode, 422, "UNKNOWN_COUNTRIES")]
    [InlineData(FranceCountryCode, 409, "DUPLICATE_COUNTRY")]
    [InlineData(InvalidCountryCode, 400, "INVALID_COUNTRY_CODE")]
    public async Task GivenExistingRoadtripWhenInvalidCountryAddedThenRejectsWithoutChangesAsync(string countryCode, int expectedStatusCode, string expectedErrorCode)
    {
        // Given
        await PrepareRoadtripAsync(UserClient, FranceCountryCode);

        // When
        using var response = await AddCountryAsync(UserClient, countryCode);
        // Then
        Assert.Equal(expectedStatusCode, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(expectedErrorCode, (await ReadJsonAsync(response)).GetProperty("code").GetString());
        await AssertRoadtripAsync(UserClient, FranceCountryCode);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenReplacedWithInvalidCountriesThenPreservesOriginalAsync()
    {
        // Given
        await PrepareRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode);

        // When
        using var unknown = await ReplaceRoadtripAsync(UserClient, ItalyCountryCode, UnknownCountryCode, PortugalCountryCode);
        // Then
        Assert.Equal(422, (int)unknown.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode);

        // When
        using var duplicate = await ReplaceRoadtripAsync(UserClient, ItalyCountryCode, LowercaseItalyCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertRoadtripAsync(UserClient, FranceCountryCode, SpainCountryCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"countries":null}""")]
    [InlineData("""{"countries":[null]}""")]
    public async Task GivenMissingOrNullCountriesWhenRoadtripReplacedThenReturnsBadRequestAsync(string json)
    {
        // Given
        using var body = CreateJsonRequestBody(json);

        // When
        using var response = await UserClient.PutAsync(RoadtripRoute, body);

        // Then
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GivenTwoUsersWhenOneModifiesRoadtripThenTheOtherIsUnaffectedAsync()
    {
        // Given
        using var alice = await CreateUserWithRoadtripAsync(FranceCountryCode, SpainCountryCode);
        using var bob = await CreateUserWithRoadtripAsync(ItalyCountryCode);

        // When
        using var add = await AddCountryAsync(bob, FranceCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        await AssertRoadtripAsync(alice, FranceCountryCode, SpainCountryCode);
        await AssertRoadtripAsync(bob, ItalyCountryCode, FranceCountryCode);

        // When
        using var delete = await RemoveCountryAsync(bob, FranceCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        await AssertRoadtripAsync(alice, FranceCountryCode, SpainCountryCode);
        await AssertRoadtripAsync(bob, ItalyCountryCode);

        // When
        using var replace = await ReplaceRoadtripAsync(bob, GermanyCountryCode);
        // Then
        Assert.Equal(HttpStatusCode.OK, replace.StatusCode);
        await AssertRoadtripAsync(alice, FranceCountryCode, SpainCountryCode);
        await AssertRoadtripAsync(bob, GermanyCountryCode);
    }

    [Fact]
    public async Task GivenSameRoadtripVersionWhenTwoCountriesAddedConcurrentlyThenOneRequestConflictsAsync()
    {
        // Given
        await PrepareRoadtripAsync(UserClient, FranceCountryCode);
        var (factory, synchronization) = SetupConcurrentRequests(_userId);
        await using var racingFactory = factory;
        using var clientA = CreateClient(_userId, racingFactory);
        using var clientB = CreateClient(_userId, racingFactory);

        // When
        var taskA = AddCountryAsync(clientA, SpainCountryCode);
        var taskB = AddCountryAsync(clientB, ItalyCountryCode);
        await Task.WhenAll(taskA, taskB);
        using var firstResponse = await taskA;
        using var secondResponse = await taskB;
        // Then
        Assert.Equal(2, synchronization.ReadCount);
        Assert.Equal(new[] { 200, 409 }, new[] { (int)firstResponse.StatusCode, (int)secondResponse.StatusCode }.OrderBy(x => x));
        var conflict = firstResponse.StatusCode == HttpStatusCode.Conflict ? firstResponse : secondResponse;
        Assert.Equal("ROADTRIP_CONFLICT", (await ReadJsonAsync(conflict)).GetProperty("code").GetString());
        await AssertRoadtripAsync(UserClient, FranceCountryCode, firstResponse.StatusCode == HttpStatusCode.OK ? SpainCountryCode : ItalyCountryCode);
    }

    // Test setup and HTTP helpers
    private static WebApplicationFactory<global::Program> CreateApiFactory(PostgresFixture fixture)
    {
        return new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseContentRoot(FindApiContentRoot());
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Roadtrip"] = fixture.ConnectionString
            }));
        });
    }
    private static string FindApiContentRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "src", "RoadtripPlanner.Api");
            if (File.Exists(Path.Combine(candidate, "RoadtripPlanner.Api.csproj"))) return candidate;
        }
        throw new DirectoryNotFoundException("RoadtripPlanner.Api source directory not found.");
    }
    private HttpClient CreateClient(string? userId = null, WebApplicationFactory<global::Program>? factory = null)
    {
        var client = (factory ?? _factory).CreateClient();
        if (userId is not null) client.DefaultRequestHeaders.Add(UserIdHeader, userId);
        return client;
    }
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private static async Task AssertRoadtripAsync(HttpClient client, params string[] expectedCountryCodes)
    {
        using var response = await client.GetAsync(RoadtripRoute);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        var countries = json.GetProperty("countries").EnumerateArray().ToArray();
        Assert.Equal(expectedCountryCodes, countries.Select(country => country.GetProperty("cca3").GetString()));
        Assert.All(countries, country => Assert.Equal(
            new[] { "cca3", "order" },
            country.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal)));
        Assert.Equal(Enumerable.Range(1, expectedCountryCodes.Length), countries.Select(x => x.GetProperty("order").GetInt32()));
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    private HttpClient CreateClientWithInvalidIdentity(string scenario)
    {
        var client = CreateClient();
        if (scenario == "empty") client.DefaultRequestHeaders.TryAddWithoutValidation(UserIdHeader, "");
        if (scenario == "multiple") client.DefaultRequestHeaders.TryAddWithoutValidation(UserIdHeader, new[] { "alice", "bob" });
        if (scenario == "invalid") client.DefaultRequestHeaders.TryAddWithoutValidation(UserIdHeader, "alice,bob");
        return client;
    }

    private (WebApplicationFactory<global::Program> Factory, ConcurrentReadSynchronization Synchronization) SetupConcurrentRequests(string userId)
    {
        // Moq is only a synchronization seam. Both reads and writes delegate to PostgreSQL.
        // Force both requests to observe the same version rather than relying on timing/sleeps.
        var synchronization = new ConcurrentReadSynchronization();
        var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRoadtripRepository>();
            services.AddScoped<IRoadtripRepository>(provider =>
            {
                var roadtripRepository = new RoadtripRepository(provider.GetRequiredService<RoadtripDbContext>());
                var instrumentedRoadtripRepository = new Mock<IRoadtripRepository>(MockBehavior.Strict);
                instrumentedRoadtripRepository.Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .Returns(async (string requestedUserId, CancellationToken cancellationToken) =>
                    {
                        var snapshot = await roadtripRepository.GetAsync(requestedUserId, cancellationToken);
                        if (requestedUserId == userId)
                            await synchronization.WaitForBothReadsAsync(cancellationToken);
                        return snapshot;
                    });
                instrumentedRoadtripRepository.Setup(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
                    .Returns((Roadtrip trip, long? version, CancellationToken cancellationToken) => roadtripRepository.SaveAsync(trip, version, cancellationToken));
                instrumentedRoadtripRepository.Setup(x => x.GetRoadtripDtoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .Returns((string requestedUserId, CancellationToken cancellationToken) => roadtripRepository.GetRoadtripDtoAsync(requestedUserId, cancellationToken));
                return instrumentedRoadtripRepository.Object;
            });
        }));
        return (factory, synchronization);
    }

    private sealed class ConcurrentReadSynchronization
    {
        private int _readCount;
        private readonly TaskCompletionSource _bothRead = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int ReadCount => Volatile.Read(ref _readCount);

        public async Task WaitForBothReadsAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _readCount) == 2)
                _bothRead.TrySetResult();

            await _bothRead.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
        }
    }

    private static async Task PrepareRoadtripAsync(HttpClient client, params string[] countryCodes)
    {
        using var response = await ReplaceRoadtripAsync(client, countryCodes);
        response.EnsureSuccessStatusCode();
    }

    private async Task<HttpClient> CreateUserWithRoadtripAsync(params string[] countryCodes)
    {
        var client = CreateClient(PostgresFixture.NewUser());
        try
        {
            await PrepareRoadtripAsync(client, countryCodes);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static Task<HttpResponseMessage> ReplaceRoadtripAsync(HttpClient client, params string[] countryCodes)
        => client.PutAsJsonAsync(RoadtripRoute, new { countries = countryCodes });

    private static Task<HttpResponseMessage> AddCountryAsync(HttpClient client, string countryCode)
        => client.PostAsJsonAsync(RoadtripRoute + "/countries", new Dictionary<string, string> { ["cca3"] = countryCode });

    private static Task<HttpResponseMessage> RemoveCountryAsync(HttpClient client, string countryCode)
        => client.DeleteAsync($"{RoadtripRoute}/countries/{countryCode}");

    private static StringContent CreateJsonRequestBody(string json)
        => new(json, System.Text.Encoding.UTF8, "application/json");

    public async ValueTask DisposeAsync()
    {
        if (_publicClient.IsValueCreated) _publicClient.Value.Dispose();
        if (_userClient.IsValueCreated) _userClient.Value.Dispose();
        await _factory.DisposeAsync();
    }
}
