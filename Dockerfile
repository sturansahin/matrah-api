FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/Matrah.Domain/Matrah.Domain.csproj src/Matrah.Domain/
COPY src/Matrah.Application/Matrah.Application.csproj src/Matrah.Application/
COPY src/Matrah.Infrastructure/Matrah.Infrastructure.csproj src/Matrah.Infrastructure/
COPY src/Matrah.Api/Matrah.Api.csproj src/Matrah.Api/
RUN dotnet restore src/Matrah.Api/Matrah.Api.csproj

COPY src/ src/
RUN dotnet publish src/Matrah.Api/Matrah.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
USER $APP_UID
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Matrah.Api.dll"]
