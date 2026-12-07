# =====================================================================================================
# Docker image for the C# API (+ the console app's admin commands). Used by docker-compose.yml, and built by
# the pipeline to check that it still builds. Azure doesn't use it: Azure gets a zip (azure-pipelines.yml).
#
# Two stages ("multi-stage build"): the first has the whole .NET SDK and compiles; the second is a small
# runtime image that only gets the compiled app. The final image has no source code and no SDK.
#
#   docker build -t prospectresearch-api .        (from the repository root; see .dockerignore)
# =====================================================================================================

# ---- Stage 1: build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The project files first, then restore. Docker caches each step, so the NuGet packages are only downloaded
# again when a .csproj changes, not on every code change.
COPY src/ProspectResearch.Core/ProspectResearch.Core.csproj src/ProspectResearch.Core/
COPY src/ProspectResearch.Api/ProspectResearch.Api.csproj src/ProspectResearch.Api/
COPY src/ProspectResearch.Console/ProspectResearch.Console.csproj src/ProspectResearch.Console/
RUN dotnet restore src/ProspectResearch.Api/ProspectResearch.Api.csproj \
 && dotnet restore src/ProspectResearch.Console/ProspectResearch.Console.csproj

# Then the code, and compile. The console app goes into a "console" folder next to the API, like on Azure.
COPY src/ src/
RUN dotnet publish src/ProspectResearch.Api/ProspectResearch.Api.csproj -c Release --no-restore -o /app \
 && dotnet publish src/ProspectResearch.Console/ProspectResearch.Console.csproj -c Release --no-restore -o /app/console

# ---- Stage 2: run ----
# Microsoft's ASP.NET Core runtime image. It already has what the app needs on Linux: time zones (the code
# uses Europe/Oslo), ICU (Norwegian formatting) and certificates for https calls to TED, Doffin, NAV etc.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Folders that docker-compose.yml mounts volumes on, owned by the image's non-root user "app" ($APP_UID), so
# the app can write there. /data = the SQLite database. DataProtection-Keys = the keys that encrypt the login
# cookie (without a volume they'd be new after every rebuild, and everyone would be logged out).
RUN mkdir -p /data /home/app/.aspnet/DataProtection-Keys \
 && chown -R $APP_UID /data /home/app/.aspnet

COPY --from=build /app .

# Settings with a double underscore are the same as "Database:Path" in appsettings.json.
ENV Database__Path=/data/prospects.db

# Never run as root: if someone broke into the app, they'd only have this user's rights.
USER $APP_UID

# ASP.NET Core in Microsoft's images listens on port 8080 (plain http; https is the host's job).
EXPOSE 8080
ENTRYPOINT ["dotnet", "ProspectResearch.Api.dll"]
