# Room Management System

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![Docker](https://img.shields.io/badge/Docker-Enabled-2496ED)
![Kubernetes](https://img.shields.io/badge/Kubernetes-Ready-326CE5)

> **Status:** Hochschulprojekt im Modul „Containerisierung und Orchestrierung von Microservices", THWS 2024/25. Schwerpunkt: Container-Deployment (Docker, Kubernetes), Database-per-Service und Monitoring mit Prometheus/Grafana. Nur der RoomService folgt einer hexagonalen Struktur. Booking- und UserService nutzen eine einfachere Controller/Service/Repository-Struktur. Unit Tests decken die Room-Domain, den RoomService und die Buchungslogik ab.

## Projektübersicht

Microservice-basierte Webanwendung zur Verwaltung von Räumen, Benutzern und Buchungen in Bildungseinrichtungen, mit Docker- und Kubernetes-Deployment sowie Prometheus-/Grafana-Monitoring.

### Kernfunktionalitäten

- Raumverwaltung mit Typisierung und Kapazität
- Verwaltung von Studenten und Professoren
- Zeitbasierte Buchungen mit Konfliktprüfung
- Dashboard mit Live-Statistiken
- Excel-Import von Studenten und Professoren im Frontend (EPPlus)

## Systemarchitektur

```mermaid
graph TB
    subgraph "Frontend Layer"
        FE[Blazor Server Frontend<br/>:80]
    end

    subgraph "Microservices Layer"
        RS[Room Service<br/>:7001]
        US[User Service<br/>:7002]
        BS[Booking Service<br/>:7003]
    end

    subgraph "Data Layer"
        RDB[(Room DB<br/>MySQL :3306)]
        UDB[(User DB<br/>MySQL :3307)]
        BDB[(Booking DB<br/>MySQL :3308)]
    end

    subgraph "Shared Components"
        SH[Shared Library<br/>DTOs & Contracts]
    end

    FE --> RS
    FE --> US
    FE --> BS
    BS --> RS
    BS --> US

    RS --> RDB
    US --> UDB
    BS --> BDB

    RS -.-> SH
    US -.-> SH
    BS -.-> SH
    FE -.-> SH
```

### Projektstruktur

```
RoomManagementSystem/
├── RoomManagement.Frontend/     # Blazor Server UI
├── RoomManager.RoomService/     # Room Management API (hexagonal)
├── RoomManager.UserService/     # User Management API
├── RoomManager.BookingService/  # Booking Management API
├── RoomManager.Shared/          # Shared DTOs and contracts
├── RoomManagement.Tests/        # xUnit tests (Room domain, RoomService, booking logic)
├── docker-compose.yml           # Local multi-container setup
├── Dockerfile.*                 # Per-service container images
├── 1-namespace.yaml ... 6-servicemonitor.yaml   # Kubernetes manifests
├── grafana-config.yaml
├── prometheus-config.yaml
└── monitoring-stack.yaml
```

## Technologie-Stack

- **Framework:** ASP.NET Core 9.0, Blazor Server
- **UI:** Radzen Blazor Components, Bootstrap 5
- **Persistence:** Entity Framework Core 8.0, MySQL 8.0 (Pomelo-Provider)
- **Containerization:** Docker, Docker Compose
- **Orchestration:** Kubernetes, Helm
- **Observability:** OpenTelemetry, Prometheus, Grafana
- **API-Dokumentation:** OpenAPI / Swagger

## Schnellstart

### Voraussetzungen

- .NET 9.0 SDK
- Docker Desktop (mit Kubernetes aktiviert)
- Visual Studio 2022 oder VS Code

### Docker

```bash
git clone https://github.com/mo-ayoubi/RoomManagementSystem
cd RoomManagementSystem
cp .env.example .env   # Passwörter eintragen
docker-compose up -d
# Frontend: http://localhost:80
```

### Lokale Entwicklung

```bash
dotnet restore
dotnet ef database update --project RoomManager.RoomService
dotnet ef database update --project RoomManager.UserService
dotnet ef database update --project RoomManager.BookingService

dotnet run --project RoomManager.RoomService --launch-profile https &
dotnet run --project RoomManager.UserService --launch-profile https &
dotnet run --project RoomManager.BookingService --launch-profile https &
dotnet run --project RoomManagement.Frontend

# Swagger:
# - RoomService:    https://localhost:7001/swagger
# - UserService:    https://localhost:7002/swagger
# - BookingService: https://localhost:7003/swagger
```

### Kubernetes

```bash
kubectl apply -f 1-namespace.yaml

# Secrets lokal erzeugen, nicht committen (Vorlage: 3-secrets.yaml.example)
kubectl create secret generic mysql-secrets -n room-management \
  --from-literal=roomservice-connection="server=mysql-room;database=RoomServiceDB;user=appuser;password=$DB_PASSWORD" \
  --from-literal=userservice-connection="server=mysql-room;database=UserServiceDB;user=appuser;password=$DB_PASSWORD" \
  --from-literal=bookingservice-connection="server=mysql-room;database=BookingServiceDB;user=appuser;password=$DB_PASSWORD"
kubectl create secret generic grafana-admin -n room-management --from-literal=password="$GRAFANA_PASSWORD"

helm repo add bitnami https://charts.bitnami.com/bitnami
helm install mysql-room bitnami/mysql \
  --namespace room-management \
  --set auth.rootPassword="$MYSQL_ROOT_PASSWORD"

kubectl apply -f .

kubectl get pods -n room-management
kubectl port-forward svc/frontend-lb 8080:80 -n room-management
```

## API

### Swagger

Swagger UI ist nur in der Development-Umgebung aktiv (siehe [Lokale Entwicklung](#lokale-entwicklung)). In Docker und Kubernetes laufen die Services mit `ASPNETCORE_ENVIRONMENT=Production` ohne Swagger. Jeder Service stellt dort `/health` (Kubernetes-Probes) und `/metrics` (Prometheus) bereit.

### Endpunkte

Alle Controller nutzen die Route `api/[controller]`.

```http
# Room Service
GET    /api/room
GET    /api/room/{id}
GET    /api/room/type/{type}
GET    /api/room/capacity/{minCapacity}
POST   /api/room
       {
         "name": "Konferenzraum A",
         "capacity": 20,
         "type": "Conference",
         "location": "Gebäude 1, 2. OG",
         "description": "Beamer und Whiteboard"
       }
PUT    /api/room/{id}
DELETE /api/room/{id}

# User Service
GET    /api/student
GET    /api/student/{id}
GET    /api/student/matri/{matriNumber}
POST   /api/student
PUT    /api/student/{id}
DELETE /api/student/{id}

GET    /api/professor
GET    /api/professor/{id}
GET    /api/professor/department/{department}
POST   /api/professor
PUT    /api/professor/{id}
DELETE /api/professor/{id}

# Booking Service
GET    /api/booking
GET    /api/booking/{id}
GET    /api/booking/room/{roomId}
GET    /api/booking/student/{studentId}
GET    /api/booking/professor/{professorId}
GET    /api/booking/date-range?startDate={dt}&endDate={dt}
GET    /api/booking/room/{roomId}/availability?startTime={dt}&endTime={dt}
POST   /api/booking
       {
         "roomId": "guid",
         "studentId": "guid",
         "professorId": null,
         "startTime": "2025-01-15T09:00:00Z",
         "endTime": "2025-01-15T11:00:00Z",
         "purpose": "Lerngruppe"
       }
PUT    /api/booking/{id}
DELETE /api/booking/{id}
```

## Monitoring

Alle drei Services stellen Metriken bereit (OpenTelemetry mit ASP.NET-Core-Instrumentierung, Prometheus-Exporter unter `/metrics`). Prometheus scrapt sie laut `prometheus-config.yaml` als Jobs `roomservice`, `userservice` und `bookingservice`.

Beispiel-Queries für Grafana:

```promql
# Requests pro Sekunde (RoomService)
sum(rate(http_server_request_duration_seconds_count{job="roomservice"}[5m]))

# P95-Antwortzeit
histogram_quantile(0.95, sum by (le) (rate(http_server_request_duration_seconds_bucket{job="roomservice"}[5m])))

# Erreichbarkeit
up{job="roomservice"}
```

## Troubleshooting

### MySQL-Verbindung

```bash
kubectl exec -it mysql-room-0 -n room-management -- mysql -u root -p
kubectl get secret mysql-secrets -n room-management -o yaml
```

### Container

```bash
kubectl describe pod roomservice-xxx -n room-management
kubectl logs roomservice-xxx -n room-management --previous
```

### Service Communication

```bash
kubectl get endpoints -n room-management
kubectl exec -it frontend-xxx -n room-management -- \
  nslookup roomservice.room-management.svc.cluster.local
```

### Ressourcen

```bash
kubectl top pods -n room-management
kubectl get all -n room-management
```

## Lizenz

Hochschulprojekt, THWS 2024/2025. Für Lehr- und Lernzwecke.
