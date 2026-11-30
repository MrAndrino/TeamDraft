# Contexto de compilación: raíz del repositorio TeamDraft.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY backend/TeamDraft.Api/TeamDraft.Api.csproj backend/TeamDraft.Api/
RUN dotnet restore backend/TeamDraft.Api/TeamDraft.Api.csproj
COPY backend/TeamDraft.Api/ backend/TeamDraft.Api/
RUN dotnet publish backend/TeamDraft.Api/TeamDraft.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "TeamDraft.Api.dll"]
