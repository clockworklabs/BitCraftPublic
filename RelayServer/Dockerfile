FROM mcr.microsoft.com/dotnet/sdk:8.0

# Prometheus port
EXPOSE 12030

WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
    clang zlib1g-dev
COPY RelayServer RelayServer
WORKDIR /app/RelayServer
COPY Assets/_Project/autogen-global autogen/global
COPY Assets/_Project/autogen autogen/region
RUN dotnet build --configuration Release

ENTRYPOINT ["bin/Release/net8.0/bitcraft-relay-server"]
