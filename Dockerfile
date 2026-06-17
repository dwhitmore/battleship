# Build stage: restore + publish the API (static client in wwwroot is included).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore as its own layer so it's cached unless the csproj changes.
COPY src/Battleship/Battleship.csproj src/Battleship/
RUN dotnet restore src/Battleship/Battleship.csproj

COPY src/ src/
RUN dotnet publish src/Battleship/Battleship.csproj -c Release -o /app/publish --no-restore

# Runtime stage: just the .NET runtime + published output.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# .NET 8 base images listen on 8080 by default.
EXPOSE 8080
ENTRYPOINT ["dotnet", "Battleship.dll"]
