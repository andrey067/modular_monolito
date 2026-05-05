# Stage 1: Restore dependencies
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src

# Shared first (order matters for layer caching)
COPY ["src/Shared/Shared.Domain/Shared.Domain.csproj", "src/Shared/Shared.Domain/"]
COPY ["src/Shared/Shared.Common/Shared.Common.csproj", "src/Shared/Shared.Common/"]
COPY ["src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "src/Shared/Shared.Infrastructure/"]

# Services
COPY ["src/Services/Users.API/Users.API.csproj", "src/Services/Users.API/"]
COPY ["src/Services/Events.API/Events.API.csproj", "src/Services/Events.API/"]

# Gateway
COPY ["src/Gateway/Gateway.API.csproj", "src/Gateway/"]

RUN dotnet restore "src/Gateway/Gateway.API.csproj"

# Stage 2: Build
FROM restore AS build
COPY . .
WORKDIR "/src/src/Gateway"
# ocelot.json is in src/Gateway/ but publish runs from src/Gateway/; copy to make it available
COPY src/Gateway/ocelot.json ./
RUN dotnet build "Gateway.API.csproj" -c Release -o /app/build

# Stage 3: Publish
FROM build AS publish
RUN dotnet publish "Gateway.API.csproj" -c Release -o /app/publish

# Stage 4: Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 5000
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Gateway.API.dll"]