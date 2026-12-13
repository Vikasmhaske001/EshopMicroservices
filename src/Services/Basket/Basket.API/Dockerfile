FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
ENV NUGET_SCRATCH=/root/.nuget/scratch
WORKDIR /src
COPY ["Services/Basket/Basket.API/Basket.API.csproj", "Services/Basket/Basket.API/"]
COPY ["BuildingBlocks/BuildingBlocks/BuildingBlocks.csproj", "BuildingBlocks/BuildingBlocks/"]
COPY ["BuildingBlocks/BuildingBlocks.Messaging/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj", "BuildingBlocks/BuildingBlocks.Messaging/BuildingBlocks.Messaging/"]
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet restore "./Services/Basket/Basket.API/Basket.API.csproj"
COPY ["Services/Basket/Basket.API/", "Services/Basket/Basket.API/"]
COPY ["BuildingBlocks/BuildingBlocks/", "BuildingBlocks/BuildingBlocks/"]
COPY ["BuildingBlocks/BuildingBlocks.Messaging/", "BuildingBlocks/BuildingBlocks.Messaging/"]
COPY ["Services/Discount.Grpc/Discount.Grpc/Protos/", "Services/Discount.Grpc/Discount.Grpc/Protos/"]

FROM build AS publish
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet publish "./Services/Basket/Basket.API/Basket.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Basket.API.dll"]
