# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

# Copy solution and project files first to leverage Docker layer caching
COPY ProductCatalogApi.sln ./
COPY src/ProductCatalogApi.Domain/ProductCatalogApi.Domain.csproj src/ProductCatalogApi.Domain/
COPY src/ProductCatalogApi.Application/ProductCatalogApi.Application.csproj src/ProductCatalogApi.Application/
COPY src/ProductCatalogApi.Infrastructure/ProductCatalogApi.Infrastructure.csproj src/ProductCatalogApi.Infrastructure/
COPY src/ProductCatalogApi.API/ProductCatalogApi.API.csproj src/ProductCatalogApi.API/

RUN dotnet restore ProductCatalogApi.sln

# Copy remaining source files and publish Release build
COPY src/ src/
RUN dotnet publish src/ProductCatalogApi.API/ProductCatalogApi.API.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Stage 2: Minimal Runtime Image
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS runtime
WORKDIR /app

# Create logs directory
RUN mkdir -p /app/logs

COPY --from=build /app/publish ./

# Bind to port 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "ProductCatalogApi.API.dll"]
