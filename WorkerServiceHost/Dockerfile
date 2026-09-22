FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ApplicationCore/ApplicationCore.csproj", "ApplicationCore/"]
COPY ["Infrastructure/Infrastructure.csproj", "Infrastructure/"]
COPY ["HangfireJobs/HangfireJobs.csproj", "HangfireJobs/"]
COPY ["WorkerServiceHost/WorkerServiceHost.csproj", "WorkerServiceHost/"]
RUN dotnet restore "WorkerServiceHost/WorkerServiceHost.csproj"

COPY . .
RUN dotnet publish "WorkerServiceHost/WorkerServiceHost.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "WorkerServiceHost.dll"]
