# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["FridgeChef.Worker.csproj", "./"]
RUN dotnet restore "FridgeChef.Worker.csproj"

COPY . .
RUN dotnet publish "FridgeChef.Worker.csproj" -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS final
WORKDIR /app

COPY --from=build --chown=app:app /app/publish .
# hadolint ignore=DL3018
RUN apk update && apk upgrade --no-cache
USER app

ENTRYPOINT ["dotnet", "FridgeChef.Worker.dll"]