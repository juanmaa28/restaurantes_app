# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/Hosts/RestaurantesApp.Payments.Host/RestaurantesApp.Payments.Host.csproj
RUN dotnet publish src/Hosts/RestaurantesApp.Payments.Host/RestaurantesApp.Payments.Host.csproj \
    -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_URLS=http://+:8083
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8083

HEALTHCHECK --interval=15s --timeout=5s --retries=3 --start-period=20s \
    CMD wget -qO- http://localhost:8083/health/live || exit 1

ENTRYPOINT ["dotnet", "RestaurantesApp.Payments.Host.dll"]
