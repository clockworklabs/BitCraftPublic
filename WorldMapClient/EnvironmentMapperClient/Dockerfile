# ─── Build stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app/WorldMapClient/EnvironmentMapperClient

# Prometheus port (exposed by EnvironmentMapperClient)
EXPOSE 12031

# 1) Copy and restore only the EnvironmentMapperClient .csproj (so dependencies resolve correctly)
COPY WorldMapClient/EnvironmentMapperClient/EnvironmentMapperClient.csproj ./
RUN dotnet restore

# 2) Copy the rest of the EnvironmentMapperClient source
COPY WorldMapClient/EnvironmentMapperClient/ ./

# 3) Copy any runtime assets that EnvironmentMapperClient needs
#    (we preserve the same relative structure under /Assets/_Project)
COPY WorldMapClient/WorldMapClientCommon/ /app/WorldMapClient/WorldMapClientCommon/
COPY Assets/_Project/autogen/        /app/Assets/_Project/autogen/
COPY Assets/_Project/autogen-global/ /app/Assets/_Project/autogen-global/
COPY Assets/_Project/Scripts/GameSystems/Map/MapData/ \
                                       /app/Assets/_Project/Scripts/GameSystems/Map/MapData/

# 4) Publish the EnvironmentMapperClient project into /app/publish
RUN dotnet publish -c Release -o /app/publish

# ─── Runtime stage ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app

# Enable polling-based config reloads if needed
ENV DOTNET_USE_POLLING_FILE_WATCHER=1

# Install native dependencies for SkiaSharp (if your client uses SkiaSharp)
RUN apt-get update && apt-get install -y \
    libfontconfig1 \
    libfreetype6 \
    && rm -rf /var/lib/apt/lists/*

# Create Export folder if the app writes files at runtime
RUN mkdir -p /app/Export

# 1) Copy the published binaries (DLLs) from the build stage
COPY --from=build /app/publish ./

# 2) Copy any asset folders needed at runtime
COPY --from=build /app/Assets/_Project/autogen/        ./Assets/_Project/autogen/
COPY --from=build /app/Assets/_Project/autogen-global/ ./Assets/_Project/autogen-global/

# 3) Expose port 12031 for Prometheus metrics (as before)
EXPOSE 12031

# 4) Run the published DLL
ENTRYPOINT ["dotnet", "EnvironmentMapperClient.dll"]
