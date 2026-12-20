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
├── SCM4052.Tests/
│   └── UnitTest1.cs
├── logs/
│   ├── deployment.log
│   ├── grpc-failure-recovery-test.json
│   ├── websocket-booking-test.json
│   └── websocket-resource-filtering-test.json
├── availability.wsdl
├── assignment-config.json
├── docker-compose.yml
├── k8s.yaml
├── deploy.ps1
├── SCM-4052.slnx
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
- `GET /api/Booking/{id}` — Retrieve a booking by ID.
- `PUT /api/Booking/{id}` — Update a booking (Admin only).
- `DELETE /api/Booking/{id}` — Cancel a booking (Admin only).
- `POST /api/Auth/login` — Authenticate and obtain a JWT.

Swagger UI:

[http://localhost:5145/swagger](http://localhost:5145/swagger)

### SOAP

SOAP 1.1 availability endpoint:

`http://localhost:5145/AvailabilityService`

WSDL:

[http://localhost:5145/AvailabilityService?wsdl](http://localhost:5145/AvailabilityService?wsdl)

The WSDL is also saved in `availability.wsdl`.

The SOAP service provides read-only resource availability through Service B's gRPC interface.

### WebSocket

Endpoint:

`ws://localhost:5145/ws`

Clients authenticate using a JWT during the WebSocket handshake.

Clients can subscribe to a resource by sending a JSON subscribe message containing the resource ID. The server responds with an acknowledgement or an error.

Successful booking operations generate WebSocket events. Events are sent only to clients subscribed to the matching resource ID.

Supported booking event types include:

- `BookingCreated`
- `BookingUpdated`
- `BookingCancelled`

Events contain the transaction ID, resource ID, event type, and remaining capacity.

### gRPC

Service B exposes the following operations:

- `GetAvailability`
- `Reserve`
- `Release`
- `Adjust`

Protocol definition:

`ServiceB/Protos/capacity.proto`

### Capacity Reset

Service B includes a reset operation that restores all resource capacities to their initial values and clears stored reservations.

The reset operation is currently implemented as an internal static method in `CapacityGrpcService`; it is not exposed as a public API endpoint.

## Authentication and Security

JWT authentication protects REST endpoints and WebSocket connections.

- Admin role: Can create, read, update, and delete bookings.
- User role: Can create and read bookings.
- Update and delete operations require the Admin role.
- JWT validation includes signature, expiry, issuer, and audience checks.
- JWT settings and credentials are supplied through environment variables and runtime secrets.
- The `.env` file is excluded from Git and must not be committed.

For local Docker Compose execution, configure the required variables in `.env`. Do not place real credentials or signing secrets in source control.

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

Docker images:

- `scm-4052-servicea:v1`
- `scm-4052-serviceb:v1`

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

[http://localhost:5146/swagger](http://localhost:5146/swagger)

## CI/CD Automation

The PowerShell script `deploy.ps1` automates:

1. Reading the current Git commit.
2. Building the .NET solution.
3. Running automated tests.
4. Building Docker images.
5. Loading images into the Kind cluster.
6. Applying Kubernetes manifests.
7. Restarting deployments and waiting for rollouts.
8. Checking the final pod status.

Run:

```powershell
.\deploy.ps1
```

Execution logs are saved in:

`logs/deployment.log`

## Testing

Run the automated test suite:

```powershell
dotnet test .\SCM-4052.slnx
```

The automated test suite contains **seven gRPC unit tests** covering:

- Successful reservation and capacity reduction.
- Rejection of insufficient capacity without changing state.
- Duplicate release prevention.
- Successful capacity adjustment.
- Rejection of adjustments exceeding available capacity without changing state.
- Reset restores all initial resource capacities.
- Reset clears previous reservations.

**Latest recorded automated test result: 7 passed, 0 failed.**

Additional manual integration checks performed:

- REST booking creation returned HTTP 201.
- Invalid booking seat count was rejected.
- SOAP WSDL retrieval returned HTTP 200.
- SOAP availability returned the expected capacity.
- An invalid SOAP resource produced a SOAP Fault.
- A REST request without a JWT was rejected with HTTP 401.
- Invalid JWT requests were rejected with HTTP 401.
- Non-admin attempts to perform admin-only operations were rejected with HTTP 403.
- WebSocket subscription returned an acknowledgement.
- Successful booking operations generated WebSocket notifications.
- Resource subscription filtering was verified: subscribers received events for their subscribed resource and did not receive events for another resource.
- gRPC service unavailability caused the REST booking operation to fail with HTTP 503; successful booking creation was verified after service recovery.

Manual checks are demonstration results and are not all automated integration tests in the test project.

Evidence files are saved in the `logs/` directory.

## Deployment Verification

The latest recorded CI/CD execution used commit `9f93229`.

- .NET solution build: Successful.
- Automated tests: 7 passed, 0 failed.
- Docker image builds: Successful.
- Kind image loading: Successful.
- Kubernetes manifests: Applied successfully.
- Service A rollout: Successful.
- Service B rollout: Successful.
- New Service A and Service B pods: Running and Ready.

The execution log is saved in `logs/deployment.log`.

## Repository

GitHub repository:

[https://github.com/RickGrimes563/SCM-4052](https://github.com/RickGrimes563/SCM-4052)
