# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first, so `dotnet restore` is cached until the packages change.
COPY API/API.csproj API/
COPY DataAccess/DataAccess.csproj DataAccess/
RUN dotnet restore API/API.csproj

# Copy the rest of the source and publish the API (DataAccess is built as part of it).
COPY . .
RUN dotnet publish API/API.csproj -c Release -o /app/publish --no-restore

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Run as the non-root "app" user that ships with the .NET images.
USER $APP_UID

# .NET images listen on port 8080 by default.
EXPOSE 8080
ENTRYPOINT ["dotnet", "API.dll"]
