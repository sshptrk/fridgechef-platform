# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["FridgeChef.Api.csproj", "./"]
RUN dotnet restore "FridgeChef.Api.csproj"

COPY . .
RUN dotnet publish "FridgeChef.Api.csproj" -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app



COPY --from=build --chown=app:app /app/publish .
# hadolint ignore=DL3018
RUN apk update && apk upgrade --no-cache
USER app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=10s --retries=3 \
  CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "FridgeChef.Api.dll"]