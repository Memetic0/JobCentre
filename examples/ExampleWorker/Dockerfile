FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy all project files
COPY ["examples/ExampleWorker/ExampleWorker.csproj", "ExampleWorker/"]
COPY ["src/JobCentre.Client/JobCentre.Client.csproj", "JobCentre.Client/"]
COPY ["src/JobCentre.Shared/JobCentre.Shared.csproj", "JobCentre.Shared/"]

# Restore dependencies
RUN dotnet restore "ExampleWorker/ExampleWorker.csproj"

# Copy source code
COPY examples/ExampleWorker/ ExampleWorker/
COPY src/JobCentre.Client/ JobCentre.Client/
COPY src/JobCentre.Shared/ JobCentre.Shared/

# Build
WORKDIR /src/ExampleWorker
RUN dotnet build "ExampleWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ExampleWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ExampleWorker.dll"]
