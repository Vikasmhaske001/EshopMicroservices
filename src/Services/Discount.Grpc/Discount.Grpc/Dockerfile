FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
RUN mkdir -p /data && chown $APP_UID /data
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
ENV NUGET_SCRATCH=/root/.nuget/scratch
WORKDIR /src
COPY ["Services/Discount.Grpc/Discount.Grpc/Discount.Grpc.csproj", "Services/Discount.Grpc/Discount.Grpc/"]
COPY ["BuildingBlocks/BuildingBlocks/BuildingBlocks.csproj", "BuildingBlocks/BuildingBlocks/"]
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet restore "./Services/Discount.Grpc/Discount.Grpc/Discount.Grpc.csproj"
COPY ["Services/Discount.Grpc/Discount.Grpc/", "Services/Discount.Grpc/Discount.Grpc/"]
COPY ["BuildingBlocks/BuildingBlocks/", "BuildingBlocks/BuildingBlocks/"]

FROM build AS publish
RUN --mount=type=cache,id=nuget,target=/root/.nuget \
    dotnet publish "./Services/Discount.Grpc/Discount.Grpc/Discount.Grpc.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Discount.Grpc.dll"]
