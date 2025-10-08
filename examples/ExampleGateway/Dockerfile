FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy all project files
COPY ["examples/ExampleGateway/ExampleGateway.csproj", "ExampleGateway/"]
COPY ["src/JobCentre.Shared/JobCentre.Shared.csproj", "JobCentre.Shared/"]

# Restore dependencies
RUN dotnet restore "ExampleGateway/ExampleGateway.csproj"

# Copy source code
COPY examples/ExampleGateway/ ExampleGateway/
COPY src/JobCentre.Shared/ JobCentre.Shared/

# Build
WORKDIR /src/ExampleGateway
RUN dotnet build "ExampleGateway.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ExampleGateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ExampleGateway.dll"]
