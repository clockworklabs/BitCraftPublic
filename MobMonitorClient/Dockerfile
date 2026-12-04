FROM mcr.microsoft.com/dotnet/sdk:8.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app

# Prometheus port
EXPOSE 12040

# copy and publish app and libraries
COPY Assets/_Project/autogen Assets/_Project/autogen
COPY Assets/_Project/autogen-global Assets/_Project/autogen-global
COPY MobMonitorClient MobMonitorClient
WORKDIR /app/MobMonitorClient
RUN dotnet build --configuration Release

ENTRYPOINT ["bin/Release/net8.0/MobMonitorClient"]
