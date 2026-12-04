FROM mcr.microsoft.com/dotnet/sdk:8.0
WORKDIR /app

# Copy everything needed for building
COPY BotClient BotClient
WORKDIR /app/BotClient

RUN grep "Compile" -v ./BotClient.csproj > tmp.txt 
RUN grep "Link" -v ./tmp.txt > BotClient.csproj 

COPY Assets/_Project/autogen/ autogen/
COPY Assets/_Project/autogen-global/ autogen-global/
COPY Assets/_Project/Scripts/Lib/ProtobufExtensions/DimensionDescription.cs DimensionDescription.cs
COPY Assets/_Project/Scripts/Lib/ProtobufExtensions/WorldRegionState.cs WorldRegionState.cs
COPY Assets/_Project/Scripts/GameSystems/UserInput/WorldPathFinder_Settings.cs WorldPathFinder_Settings.cs

RUN dotnet build

ENTRYPOINT ["dotnet", "run"]
