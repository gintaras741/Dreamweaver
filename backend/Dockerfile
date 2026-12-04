# API image. Build from the repository root so the root .editorconfig and global.json apply:
#   docker build -f backend/Dockerfile -t dreamweaver-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY .editorconfig global.json ./
COPY backend/Directory.Build.props backend/Directory.Packages.props backend/
COPY backend/Dreamweaver.Api/Dreamweaver.Api.csproj backend/Dreamweaver.Api/
RUN dotnet restore backend/Dreamweaver.Api/Dreamweaver.Api.csproj
COPY backend/Dreamweaver.Api/ backend/Dreamweaver.Api/
RUN dotnet publish backend/Dreamweaver.Api/Dreamweaver.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080 ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER app
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 CMD curl -fsS http://localhost:8080/api/health || exit 1
ENTRYPOINT ["dotnet", "Dreamweaver.Api.dll"]
