# Relation Client-Serveur

```mermaid
sequenceDiagram
    participant Serveur as ManufacturingServer
    participant Client as MonitoringClient

    Note over Serveur: Démarrage serveur TCP (port 5000)

    Client->>Serveur: TCP Connect
    Serveur-->>Client: STATUS|CONNECTED|timestamp

    Note over Serveur,Client: Boucle de production

    loop Chaque intervalle (2s par défaut)
        Serveur->>Serveur: Incrémente progression
        Serveur->>Serveur: Sauvegarde dans fichier
        Serveur-->>Client: PROGRESS|current|total|timestamp|message
        Client->>Client: Affiche barre de progression
    end

    loop Toutes les 30 secondes
        Serveur-->>Client: HEARTBEAT|timestamp
        Client->>Client: Affiche "."
    end

    Note over Client,Client: Si déconnexion

    Client->>Client: Attend 5 secondes
    Client->>Serveur: Reconnexion automatique
```
