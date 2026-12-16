
# SCM-4052 — Booking and Ticket Capacity Management

## Project Overview
A microservices-based booking management system built with .NET 10.

The system contains two independently runnable services:

- **Service A:** Owns booking transactions and exposes REST API, SOAP 1.1, and WebSocket endpoints.
- **Service B:** Owns resource capacity and exposes gRPC operations.

Service A communicates with Service B through gRPC for capacity availability, reservation, adjustment, and release.

## Student Information
- Student ID: 2124051
- Project Code: SCM-4052
- Event Type: Booking / Ticket Capacity
- Maximum Seats per Booking: 3

## Initial Resource Capacities

| Resource ID | Initial Capacity |
|---|---:|
| 4052-R1 | 4072 |
| 4052-R2 | 4077 |
| 4052-R3 | 4082 |

## Technologies
- .NET 10 / ASP.NET Core
- REST API
- gRPC / Protocol Buffers
- SOAP 1.1 / CoreWCF
- WebSocket
- JWT Authentication and Role-Based Authorization
- Docker and Docker Compose
- Kubernetes with Kind
- PowerShell CI/CD automation
- Git

## Project Structure

```text
SCM-4052/
├── ServiceA/
│   ├── Authentication/
│   ├── Controllers/
│   ├── Data/
│   ├── Models/
│   ├── Services/
│   ├── Soap/
│   └── Dockerfile
├── ServiceB/
│   ├── Protos/
│   ├── Services/
│   └── Dockerfile
├── logs/
│   └── deployment.log
├── docker-compose.yml
├── k8s.yaml
├── deploy.ps1
└── README.md
```

## Local Development

Build the solution:

```powershell
dotnet build .\SCM-4052.slnx
```

Run Service B:

```powershell
dotnet run --project ServiceB --no-launch-profile
```

Run Service A:

```powershell
dotnet run --project ServiceA
```

## API Endpoints

### REST API

Base URL: `http://localhost:5145`

- `POST /api/Booking` — Create a booking.
- `GET /api/Booking` — Retrieve all bookings.
- `GET /api/Booking/{id}` — Retrieve a booking.
- `PUT /api/Booking/{id}` — Update a booking (Admin only).
- `DELETE /api/Booking/{id}` — Cancel a booking (Admin only).
- `POST /api/Auth/login` — Authenticate and obtain a JWT.

Swagger UI:

`http://localhost:5145/swagger`

### SOAP

SOAP 1.1 availability endpoint:

`http://localhost:5145/AvailabilityService`

WSDL:

`http://localhost:5145/AvailabilityService?wsdl`

### WebSocket

Endpoint:

`ws://localhost:5145/ws`

Clients authenticate using a JWT during the WebSocket handshake and can subscribe to booking events.

### gRPC

Service B exposes the following operations:

- `GetAvailability`
- `Reserve`
- `Release`
- `Adjust`

Protocol definition:

`ServiceB/Protos/capacity.proto`

## Authentication and Security

JWT authentication protects REST endpoints and WebSocket connections.

- Admin role: Can create, read, update, and delete bookings.
- User role: Can create and read bookings.
- Update and delete operations require the Admin role.
- JWT settings and credentials are supplied through environment variables and runtime secrets.
- The `.env` file is excluded from Git.

For local Docker Compose execution, configure the required variables in `.env`.

## Docker

Build and start both services:

```powershell
docker compose build
docker compose up -d
```

Check running containers:

```powershell
docker compose ps
```

Stop containers:

```powershell
docker compose down
```

## Kubernetes

The project uses Kind with the namespace:

`scm-4052`

Apply Kubernetes manifests:

```powershell
kubectl apply -f k8s.yaml
```

Check pods:

```powershell
kubectl get pods -n scm-4052
```

Check deployments:

```powershell
kubectl get deployments -n scm-4052
```

Access Service A through port forwarding:

```powershell
kubectl port-forward service/servicea 5146:8080 -n scm-4052
```

Swagger:

`http://localhost:5146/swagger`

## CI/CD Automation

The PowerShell script `deploy.ps1` automates:

1. Reading the current Git commit.
2. Building the .NET solution.
3. Building Docker images.
4. Loading images into the Kind cluster.
5. Applying Kubernetes manifests.
6. Waiting for deployment rollouts.
7. Checking the final pod status.

Run:

```powershell
.\deploy.ps1
```

Execution logs are saved in:

`logs/deployment.log`

## Docker Images

- `scm-4052-servicea:v1`
- `scm-4052-serviceb:v1`

## Deployment Verification

The deployment script completed successfully.

- .NET solution build: Successful.
- Docker image builds: Successful.
- Kind image loading: Successful.
- Kubernetes manifests: Applied successfully.
- Service A rollout: Successful.
- Service B rollout: Successful.
- Both pods: Running and Ready.

## Repository

GitHub repository:

`https://github.com/RickGrimes563/SCM-4052`

## Testing

### Automated Tests
- Build completed successfully.
- All 5 gRPC unit tests passed.
- Tests cover reservation, insufficient capacity, duplicate release, and capacity adjustment.

### REST API Tests
- Admin login successful.
- Booking creation returned HTTP 201.
- Invalid booking with more than 3 seats returned HTTP 400.
- Missing JWT token returned HTTP 401.
- Non-admin DELETE request returned HTTP 403.

### SOAP Tests
- WSDL endpoint returned HTTP 200.
- Valid resource availability request returned the correct capacity.
- Invalid resource request returned a SOAP Fault.

### WebSocket Tests
- Authenticated WebSocket connection established successfully.
- Subscription received an ACK response.
- Successful booking creation triggered a BookingCreated event with the remaining capacity.

### Deployment Tests
- Docker images built and loaded successfully.
- Kubernetes deployments completed successfully.
- Both service pods reached Running and Ready status.
- CI/CD deployment script completed successfully.
