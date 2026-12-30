# Giai đoạn 1: khôi phục thư viện và xuất bản bản Release.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Trip.Shared/Trip.Shared.csproj src/Trip.Shared/
COPY src/Trip.Api/Trip.Api.csproj src/Trip.Api/
RUN dotnet restore src/Trip.Api/Trip.Api.csproj
COPY src/Trip.Shared/ src/Trip.Shared/
COPY src/Trip.Api/ src/Trip.Api/
RUN dotnet publish src/Trip.Api/Trip.Api.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Giai đoạn 2: chỉ chứa runtime và chương trình đã xuất bản.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Trip.Api.dll"]
