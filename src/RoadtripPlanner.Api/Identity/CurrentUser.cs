namespace RoadtripPlanner.Api;
public interface ICurrentUser { string UserId { get; } }
public sealed class HeaderCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string UserId
    {
        get
        {
            var headers = accessor.HttpContext?.Request.Headers;
            if (headers is null || !headers.TryGetValue("X-User-ID", out var values) || values.Count != 1)
                throw new InvalidUserHeaderException();
            var value = values[0];
            // Treat IDs as opaque, case-sensitive values. Restrict length and reject combined header values.
            if (string.IsNullOrWhiteSpace(value) || value.Length > 128 || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_' and not '.' and not '@'))
                throw new InvalidUserHeaderException();
            return value;
        }
    }
}
