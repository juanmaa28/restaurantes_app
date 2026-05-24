# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/Hosts/RestaurantesApp.Identity.Host/RestaurantesApp.Identity.Host.csproj
RUN dotnet publish src/Hosts/RestaurantesApp.Identity.Host/RestaurantesApp.Identity.Host.csproj \
    -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_URLS=http://+:8085
ENV ASPNETCORE_ENVIRONMENT=Development
EXPOSE 8085

HEALTHCHECK --interval=15s --timeout=5s --retries=3 --start-period=20s \
    CMD wget -qO- http://localhost:8085/health/live || exit 1

ENTRYPOINT ["dotnet", "RestaurantesApp.Identity.Host.dll"]
