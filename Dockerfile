FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["PrinzipPriceWatcher/PrinzipPriceWatcher.csproj", "PrinzipPriceWatcher/"]
RUN dotnet restore "PrinzipPriceWatcher/PrinzipPriceWatcher.csproj"
COPY . .
WORKDIR "/src/PrinzipPriceWatcher"
RUN dotnet build "PrinzipPriceWatcher.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "PrinzipPriceWatcher.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
RUN mkdir -p /app/data
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "PrinzipPriceWatcher.dll"]
