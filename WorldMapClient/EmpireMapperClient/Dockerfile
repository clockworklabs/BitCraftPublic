# ─── Build stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app/WorldMapClient/EmpireMapperClient

# Prometheus port
EXPOSE 12032

# 1. Copy and restore only the EmpireMapperClient .csproj
COPY WorldMapClient/EmpireMapperClient/EmpireMapperClient.csproj ./
RUN dotnet restore

# 2. Copy source + only the assets EmpireMapperClient needs at runtime
COPY WorldMapClient/EmpireMapperClient/ ./
COPY WorldMapClient/WorldMapClientCommon/ /app/WorldMapClient/WorldMapClientCommon/
COPY Assets/_Project/Scripts/GameSystems/Map/MapData/ /app/Assets/_Project/Scripts/GameSystems/Map/MapData/
COPY Assets/_Project/autogen/ /app/Assets/_Project/autogen/
COPY Assets/_Project/autogen-global/ /app/Assets/_Project/autogen-global/

# 3. Publish only the EmpireMapperClient project
RUN dotnet publish -c Release -o /app/publish

# ─── Runtime stage ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app

# Enable polling-based config reloads
ENV DOTNET_USE_POLLING_FILE_WATCHER=1

# Install native dependencies
RUN apt-get update && apt-get install -y \
    ca-certificates \
    libfontconfig1 \
    libfreetype6 \
    && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /app/Export

# Copy the published EmpireMapperClient binaries
COPY --from=build /app/publish ./

# Copy the asset folders that EmpireMapperClient needs at runtime
COPY --from=build /app/Assets/_Project/autogen/        ./Assets/_Project/autogen/
COPY --from=build /app/Assets/_Project/autogen-global/ ./Assets/_Project/autogen-global/

# Launch EmpireMapperClient.dll
ENTRYPOINT ["dotnet", "EmpireMapperClient.dll"]
