FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5000

# UI build stage
FROM node:22-alpine AS ui-build
WORKDIR /build

# Copy UI package files
COPY src/JobCentre.UI/package*.json ./JobCentre.UI/
WORKDIR /build/JobCentre.UI
RUN npm ci

# Copy UI source
COPY src/JobCentre.UI/ ./

# Create Hub wwwroot directory structure so build can output there
RUN mkdir -p ../JobCentre.Hub/wwwroot

# Build UI (outputs to ../JobCentre.Hub/wwwroot)
RUN npm run build:dev

# .NET build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy all project files
COPY ["src/JobCentre.Hub/JobCentre.Hub.csproj", "JobCentre.Hub/"]
COPY ["src/JobCentre.Client/JobCentre.Client.csproj", "JobCentre.Client/"]
COPY ["src/JobCentre.Shared/JobCentre.Shared.csproj", "JobCentre.Shared/"]

# Restore dependencies
RUN dotnet restore "JobCentre.Hub/JobCentre.Hub.csproj"

# Copy source code
COPY src/JobCentre.Hub/ JobCentre.Hub/
COPY src/JobCentre.Client/ JobCentre.Client/
COPY src/JobCentre.Shared/ JobCentre.Shared/

# Copy built UI from ui-build stage
COPY --from=ui-build /build/JobCentre.Hub/wwwroot/ JobCentre.Hub/wwwroot/

# Build
WORKDIR /src/JobCentre.Hub
RUN dotnet build "JobCentre.Hub.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "JobCentre.Hub.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JobCentre.Hub.dll"]
