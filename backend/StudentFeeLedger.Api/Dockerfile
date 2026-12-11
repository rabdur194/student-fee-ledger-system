# Dockerfile - How to build the API image

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copying project file first (so Docker can cache restore)
COPY StudentFeeLedger.Api.csproj ./
RUN dotnet restore
# Copy everything else
COPY . ./
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Run (smaller image, no SDK, only runtime)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
# Listen on ALL interfaces, port 8080. NOT localhost.
# localhost inside Docker = only inside container, frontend can't reach it.
# * = reachable from outside.
EXPOSE 8080
ENTRYPOINT ["dotnet", "StudentFeeLedger.Api.dll"]