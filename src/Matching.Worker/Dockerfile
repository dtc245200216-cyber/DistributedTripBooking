# Giai đoạn 1: khôi phục thư viện và xuất bản bản Release.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Trip.Shared/Trip.Shared.csproj src/Trip.Shared/
COPY src/Matching.Worker/Matching.Worker.csproj src/Matching.Worker/
RUN dotnet restore src/Matching.Worker/Matching.Worker.csproj
COPY src/Trip.Shared/ src/Trip.Shared/
COPY src/Matching.Worker/ src/Matching.Worker/
RUN dotnet publish src/Matching.Worker/Matching.Worker.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Giai đoạn 2: chỉ chứa runtime và chương trình đã xuất bản.
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Matching.Worker.dll"]
