# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/Hosts/RestaurantesApp.Notifications.Worker/RestaurantesApp.Notifications.Worker.csproj
RUN dotnet publish src/Hosts/RestaurantesApp.Notifications.Worker/RestaurantesApp.Notifications.Worker.csproj \
    -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV DOTNET_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "RestaurantesApp.Notifications.Worker.dll"]
