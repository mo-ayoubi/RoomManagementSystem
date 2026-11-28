# Room Management System

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![Docker](https://img.shields.io/badge/Docker-Enabled-2496ED)
![Kubernetes](https://img.shields.io/badge/Kubernetes-Ready-326CE5)

> **Academic Project:** Dieses Projekt wurde ausschließlich für den Kurs "Containerisierung und Orchestrierung von Microservices" entwickelt und demonstriert Cloud-Native Entwicklungspraktiken.

> **Status:** University project for the course "Containerisation and Orchestration of Microservices", 2024–2025. Focus was on container deployment (Docker/Kubernetes), one-database-per-service architecture, and observability with Prometheus/Grafana. Only RoomService follows a hexagonal layout — Booking- and UserService use a lighter Controllers/Services/Repositories layout. Unit test coverage is intentionally limited to the RoomService domain layer.

## Projektübersicht

Microservice-basierte Webanwendung zur Verwaltung von Räumen, Benutzern und Buchungen in Bildungseinrichtungen, mit Docker- und Kubernetes-Deployment sowie Prometheus-/Grafana-Monitoring.

### Kernfunktionalitäten

- Raumverwaltung mit Typisierung und Kapazität
- Verwaltung von Studenten und Professoren
- Zeitbasierte Buchungen mit Konfliktprüfung
- Dashboard mit Live-Statistiken
- Excel-Import und -Export

## Systemarchitektur

```mermaid
graph TB
    subgraph "Frontend Layer"
        FE[Blazor Server Frontend<br/>:80]
    end

    subgraph "API Gateway Layer"
        GW[API Gateway<br/>Load Balancer]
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

    FE --> GW
    GW --> RS
    GW --> US
    GW --> BS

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
├── RoomManagement.Tests/        # xUnit tests (Room domain)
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

dotnet run --project RoomManager.RoomService &
dotnet run --project RoomManager.UserService &
dotnet run --project RoomManager.BookingService &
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
kubectl port-forward svc/frontend 8080:80 -n room-management
```

## API

### Swagger

| Service         | Swagger UI                      | Base URL                      |
|-----------------|---------------------------------|-------------------------------|
| Room Service    | http://localhost:7001/swagger   | `/api/room`                   |
| User Service    | http://localhost:7002/swagger   | `/api/{students\|professors}` |
| Booking Service | http://localhost:7003/swagger   | `/api/booking`                |

### Beispiel-Endpunkte

```http
# Rooms
GET  /api/room
POST /api/room
     {
       "name": "Conference Room A",
       "type": "Conference",
       "capacity": 20,
       "location": "Building 1, Floor 2"
     }
GET  /api/room/capacity/15
GET  /api/room/{id}/availability?start=2024-01-15T09:00&end=2024-01-15T11:00

# Users
GET  /api/students
POST /api/professors
POST /api/import/students/excel     # multipart/form-data

# Bookings
POST /api/booking
     {
       "roomId":    "guid",
       "studentId": "guid",
       "startTime": "2024-01-15T09:00:00Z",
       "endTime":   "2024-01-15T11:00:00Z",
       "purpose":   "Study Group Meeting"
     }
GET  /api/booking/room/{roomId}
GET  /api/booking/conflicts?roomId={id}&start={dt}&end={dt}
```

## Monitoring

Beispiel-Queries für das Grafana-Dashboard:

```promql
# Request Rate
rate(room_requests_total[5m])

# Error Rate
rate(room_requests_total{status=~"5.."}[5m]) / rate(room_requests_total[5m])

# Response Time P95
histogram_quantile(0.95, rate(room_request_duration_seconds_bucket[5m]))

# Service Availability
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
