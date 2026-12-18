FROM mcr.microsoft.com/dotnet/sdk:10.0 AS source
WORKDIR /workspace
COPY . .

FROM source AS tests
RUN for project in tests/*/*.csproj; do dotnet restore "$project" || exit $?; done
CMD ["sh", "-c", "for project in tests/*/*.csproj; do dotnet test \"$project\" --no-restore --configuration Release --logger \"console;verbosity=normal\" || exit $?; done"]

FROM source AS publish
RUN dotnet publish src/RoadtripPlanner.Api/RoadtripPlanner.Api.csproj -c Release -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=publish /out .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "RoadtripPlanner.Api.dll"]
