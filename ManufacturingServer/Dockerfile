# Multi-stage build pour ManufacturingServer
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copier le fichier projet et restaurer les dépendances
COPY ManufacturingServer.csproj .
RUN dotnet restore

# Copier les fichiers sources
COPY . .
RUN dotnet publish -c Release -o /app/publish

# Image runtime finale
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app

# Créer le répertoire pour les données
RUN mkdir -p /app/data

# Copier les fichiers publiés
COPY --from=build /app/publish .

# Exposer le port TCP
EXPOSE 5000

# Point d'entrée
ENTRYPOINT ["dotnet", "ManufacturingServer.dll"]
