# --- Etapa 1: compilar y publicar con el SDK de .NET ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo el .csproj: la restauración de paquetes queda en caché
# mientras no cambien las dependencias.
COPY CeresAiManager.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore

# --- Etapa 2: imagen final, solo con el runtime de ASP.NET ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# La API escucha en el puerto 8080 dentro del contenedor
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Usuario sin privilegios que ya trae la imagen oficial
USER app

ENTRYPOINT ["dotnet", "CeresAiManager.dll"]
