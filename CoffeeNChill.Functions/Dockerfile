FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first so dependency downloads can be cached between code changes.
COPY CoffeeNChill.Functions.csproj ./
RUN dotnet restore CoffeeNChill.Functions.csproj
COPY . ./
RUN dotnet publish CoffeeNChill.Functions.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated8.0
LABEL org.opencontainers.image.authors="Tertius du Plessis"
LABEL org.opencontainers.image.title="CoffeeNChill Functions"
LABEL org.opencontainers.image.version="1.0"
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true \
    FUNCTIONS_WORKER_RUNTIME=dotnet-isolated
WORKDIR /home/site/wwwroot
COPY --from=build /app/publish ./
EXPOSE 80
