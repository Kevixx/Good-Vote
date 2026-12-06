FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY IngestionWorker/IngestionWorker.csproj IngestionWorker/
RUN dotnet restore IngestionWorker/IngestionWorker.csproj
COPY IngestionWorker/ IngestionWorker/
RUN dotnet publish IngestionWorker/IngestionWorker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "IngestionWorker.dll"]
