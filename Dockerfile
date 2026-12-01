# Imagen de la API (src/api). Build: docker build -t agora-api .
# La configuración (MYSQL_*, JWT_*, ADMIN_*) se pasa en tiempo de ejecución, p. ej. --env-file .env;
# el .env nunca entra en la imagen (ver .dockerignore).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaurar primero solo con los .csproj para aprovechar la caché de capas.
COPY src/api/api.csproj src/api/
COPY src/application/application.csproj src/application/
COPY src/domain/domain.csproj src/domain/
COPY src/infrastructure/infrastructure.csproj src/infrastructure/
RUN dotnet restore src/api/api.csproj

COPY src/ src/
RUN dotnet publish src/api/api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# La imagen aspnet escucha en 8080 por defecto; se ejecuta con el usuario sin privilegios de la imagen.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "api.dll"]
