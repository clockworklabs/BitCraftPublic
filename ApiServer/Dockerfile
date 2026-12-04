FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Assets/_Project/autogen-global Assets/_Project/autogen-global
COPY ApiServer ApiServer
WORKDIR ApiServer
RUN dotnet restore "ApiServer.csproj"
RUN dotnet build "ApiServer.csproj" -c Release -o /app/build
COPY ["ApiServer/Config", "../app"]

FROM build AS publish
RUN dotnet publish "ApiServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ApiServer.dll"]
