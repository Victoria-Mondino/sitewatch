# --- build ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# Restore first for better layer caching
COPY global.json SiteWatch.sln ./
COPY SiteWatch.Core/SiteWatch.Core.csproj SiteWatch.Core/
COPY SiteWatch.Infrastructure/SiteWatch.Infrastructure.csproj SiteWatch.Infrastructure/
COPY SiteWatch.Api/SiteWatch.Api.csproj SiteWatch.Api/
COPY SiteWatch.Tests/SiteWatch.Tests.csproj SiteWatch.Tests/
RUN dotnet restore SiteWatch.Api/SiteWatch.Api.csproj
COPY . .
RUN dotnet publish SiteWatch.Api/SiteWatch.Api.csproj -c Release -o /app --no-restore

# --- runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "SiteWatch.Api.dll"]
