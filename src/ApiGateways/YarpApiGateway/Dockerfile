FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
ENV NUGET_SCRATCH=/root/.nuget/scratch
WORKDIR /src
COPY ["ApiGateways/YarpApiGateway/YarpApiGateway.csproj", "ApiGateways/YarpApiGateway/"]
COPY ["BuildingBlocks/BuildingBlocks/BuildingBlocks.csproj", "BuildingBlocks/BuildingBlocks/"]
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet restore "./ApiGateways/YarpApiGateway/YarpApiGateway.csproj"
COPY ["ApiGateways/YarpApiGateway/", "ApiGateways/YarpApiGateway/"]
COPY ["BuildingBlocks/BuildingBlocks/", "BuildingBlocks/BuildingBlocks/"]

FROM build AS publish
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet publish "./ApiGateways/YarpApiGateway/YarpApiGateway.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "YarpApiGateway.dll"]
