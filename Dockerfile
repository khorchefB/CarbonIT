FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /workspace
COPY . .
RUN dotnet restore RoadtripPlanner.slnx

FROM restore AS tests
CMD ["dotnet", "test", "RoadtripPlanner.slnx", "--no-restore", "--configuration", "Release", "--logger", "console;verbosity=normal"]

FROM restore AS publish
RUN dotnet publish src/RoadtripPlanner.Api/RoadtripPlanner.Api.csproj -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=publish /out .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "RoadtripPlanner.Api.dll"]
