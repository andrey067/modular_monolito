# Evently - C4Model Architecture

## Overview

This document describes the C4Model architecture for the Evently microservices project, created using the scryer MCP tool with Context7 documentation for best practices.

## Architecture Summary

```mermaid
flowchart TB
    subgraph Evently["Evently System"]
        direction TB
        KG["Kong Gateway 3.6\nProxy (5000) + Admin API (5001)\nJWT Plugin"]
        GW["Gateway API\n/api/auth + JWKS\nAuthDbContext (auth schema)\nMigrate + Seed on startup"]
        US["Users API\nMediatR CQRS\nMigrate on startup"]
        ES["Events API\nRabbitMQ\nMigrate on startup"]
        DB[(["SQL Server 2022\nEventlyDb (auth / users / events schemas)"])]
        MQ[("RabbitMQ\nMessage Broker")]
    end

    Client["Mobile/Web Clients"] -->|"HTTPS"| KG
    KG -->|"Route: /api/auth"| GW
    KG -->|"Route: /api/users"| US
    KG -->|"Route: /api/events /tickets /attendance"| ES
    GW -.->|"migrate + seed"| DB
    US -.->|"migrate"| DB
    ES -.->|"migrate"| DB
    ES --> MQ
```

---

## Level 1 - Context Diagram

**System**: Evently - Microservices-based event management platform

**External Systems**:
- **SQL Server**: Microsoft SQL Server 2022 — single database `EventlyDb` with three schemas: `auth`, `users`, `events`
- **RabbitMQ**: Message broker for asynchronous event processing

**People**: Client - Mobile and web application users accessing the platform

---

## Level 2 - Container Diagram

### Containers

| Container | Technology | Purpose | Port (host) |
|-----------|------------|---------|--------------|
| Kong Gateway | Kong 3.6 / PostgreSQL | Route-based proxy, JWT validation plugin, Admin API | 5000 (proxy) / 5001 (admin) |
| Gateway | ASP.NET Core 8 | `/api/auth/*` (JWT + JWKS), pure auth service (no proxy) | 5010 |
| Users API | ASP.NET Core 8 / MediatR | User profile management with CQRS pattern | 5002 |
| Events API | ASP.NET Core 8 / RabbitMQ | Event creation, ticket purchasing, attendance registration | 5003 |

### Infrastructure Containers

| Container | Technology | Purpose |
|-----------|------------|---------|
| SQL Server | SQL Server 2022 | Single database **EventlyDb** with schemas **auth**, **users**, **events** |
| RabbitMQ Broker | RabbitMQ | `ticket_purchased` and `attendance_registered` queues |

### Groups

- **Evently Services**: gateway, usersapi, eventsapi
- **Infrastructure**: sqlserver, rabbitmq

---

## Level 3 - Component Diagrams

### API Gateway Components

| Component | Location | Description |
|-----------|----------|--------------|
| AuthController | Gateway | `/api/auth/login`, `/api/auth/register`, `/api/auth/jwks` (`[AllowAnonymous]`) |
| JwtMiddleware | Gateway | Validates JWT Bearer token on every request, sets `ClaimsPrincipal` |
| AuthServiceImpl / AuthRepository | Gateway | Authentication, registration, JWKS; persists to `auth.Users` |
| JwtService | Shared.Common | Generates JWT (HMAC SHA-256, symmetric key) |
| JwksService | Shared.Common | Produces JWKS endpoint from symmetric key |
| AuthDbContext | Shared.Infrastructure | EF Core — schema `auth`, `auth.Users` entity |
| DbSeeder | Gateway | Seeds `auth.Users`, mirrors to `users.Users`, seeds sample `events.Events` |
| **Startup behavior** | Gateway | `MigrateAsync` all three contexts → then `DbSeeder.SeedAsync` (auth + users + events) |

### Kong Gateway Components

| Component | Location | Description |
|-----------|----------|--------------|
| kong.yml | docker/ | Declarative configuration for services, routes, JWT plugin |
| auth-route | Kong | Route: `/api/auth` → Gateway auth service |
| users-route | Kong | Route: `/api/users` → Users API |
| events-route | Kong | Route: `/api/events` → Events API |
| tickets-route | Kong | Route: `/api/tickets` → Events API |
| attendance-route | Kong | Route: `/api/attendance` → Events API |

### Users API Components

| Component | Location | Description |
|-----------|----------|--------------|
| UsersController | Users.API | REST endpoints for user profile management |
| CreateUserCommand | Users.API | MediatR command to create new user profile |
| CreateUserCommandHandler | Users.API | Handles CreateUserCommand, validates and persists |
| GetUsersQuery | Users.API | MediatR query to retrieve user profiles listing |
| GetUsersQueryHandler | Users.API | Handles GetUsersQuery, retrieves from database |
| UsersDbContext | Shared.Infrastructure | EF Core — schema `users`, `users.Users` entity |
| **Startup behavior** | Users.API | `MigrateAsync` (no seed) |

### Events API Components

| Component | Location | Description |
|-----------|----------|--------------|
| EventsController | Events.API | REST endpoints for event CRUD operations |
| TicketsController | Events.API | REST endpoints for ticket purchase operations |
| AttendanceController | Events.API | REST endpoints for attendance check-in operations |
| CreateEventCommand / Handler | Events.API | MediatR command/handler for event creation |
| GetEventsQuery / Handler | Events.API | MediatR query/handler for event listings |
| PurchaseTicketCommand / Handler | Events.API | Creates ticket, publishes to RabbitMQ |
| RegisterAttendanceCommand / Handler | Events.API | Records check-in, publishes to RabbitMQ |
| EventsDbContext | Shared.Infrastructure | EF Core — schema `events`: `Events`, `Tickets`, `Attendances` entities |
| RabbitMQPublisher | Events.API | Publishes `ticket_purchased` and `attendance_registered` messages |
| RabbitMQConsumer | Events.API | Subscribes to queues for async processing |
| **Startup behavior** | Events.API | `MigrateAsync` (no seed) |

---

## Shared Domain Entities (Shared.Domain)

| Entity | Schema | Description |
|---------|--------|-------------|
| User : EntityAudit | `auth` + `users` | Login/credential entity (email + password hash + role) |
| Event : EntityAudit | `events` | Event aggregate (title, description, date, max attendees) |
| Ticket : Entity | `events` | Links user to event with purchase timestamp and `IsUsed` flag |
| Attendance : Entity | `events` | Records user check-in at an event |

---

## Messaging Architecture (RabbitMQ)

```mermaid
flowchart LR
    subgraph Publishers
        PurchaseTicket["PurchaseTicketCommandHandler"]
        RegisterAttendance["RegisterAttendanceCommandHandler"]
    end

    subgraph Queues
        TicketQ["ticket_purchased"]
        AttendanceQ["attendance_registered"]
    end

    subgraph Consumers
        Consumer["RabbitMQConsumer"]
    end

    PurchaseTicket -->|"Publishes"| TicketQ
    RegisterAttendance -->|"Publishes"| AttendanceQ
    TicketQ -->|"Subscribes"| Consumer
    AttendanceQ -->|"Subscribes"| Consumer
    TicketQ -->|"Queues"| RabbitMQ
    AttendanceQ -->|"Queues"| RabbitMQ
```

---

## Technology Stack

| Component | Technology | Version | Notes |
|-----------|------------|---------|-------|
| Runtime | .NET | 8.0 | LTS |
| Framework | ASP.NET Core | 8.0 | Cross-platform |
| API Gateway | Kong | 3.6 | Declarative YAML config, JWT plugin |
| ORM | Entity Framework Core | 8.0 | Database access via Shared.Infrastructure |
| Database | SQL Server | 2022 | Single DB `EventlyDb`, 3 schemas |
| Kong DB | PostgreSQL | - | Kong configuration storage |
| Messaging | RabbitMQ | - | Async processing |
| CQRS | MediatR | 12.2.0 | Command/Query separation |
| Auth | JWT + JWKS | - | Token-based auth, symmetric key |
| Logging | Serilog | - | Structured logging |

---

## Best Practices Applied

### JWT + JWKS
- Symmetric key (HMAC SHA-256) configured in `Jwt:SecurityKey`
- `JwtService` generates tokens; `JwksService` exposes `/api/auth/jwks`
- `JwtMiddleware` validates token on every request before routing

### Kong Gateway Configuration
- Declarative `kong.yml` with services, routes, and JWT plugin
- Route-based path matching with service destinations
- JWT validation handled by Kong plugin (not custom middleware)

### EF Core — One DB, Three Schemas
- Each `DbContext` maps entities to its schema via `ToTable("TableName", "schema")`
- `MigrationsHistoryTable` per schema avoids collisions: `__EFMigrationsHistory` in `auth`/`users`/`events`
- Constraint/index names prefixed by schema (e.g. `PK_auth_Users`, `IX_users_Users_Email`)

### Startup Sequencing
- **Gateway**: runs `MigrateAsync` on all three contexts, then seeds auth users + mirrors to `users.Users` + sample event
- **Users/Events APIs**: run `MigrateAsync` only (no seed — Gateway owns seeding)

---

## Model Statistics

- **Nodes**: 38 total (1 person, 3 systems, 3 containers, 31 components)
- **Edges**: 55 total
- **Groups**: 2 (Evently Services, Infrastructure)

---

## Files Referenced

| Component | Source Files |
|-----------|-------------|
| Gateway (proxy + auth) | `src/Gateway/Program.cs`, `src/Gateway/Controllers/AuthController.cs`, `src/Gateway/Middleware/JwtMiddleware.cs`, `src/Gateway/Services/AuthServiceImpl.cs`, `src/Gateway/Services/AuthRepository.cs`, `src/Gateway/Data/DbSeeder.cs` |
| UsersAPI | `src/Services/Users.API/Controllers/UsersController.cs`, `src/Services/Users.API/Application/Commands/CreateUserCommand.cs`, `src/Services/Users.API/Application/Queries/GetUsersQuery.cs` |
| EventsAPI | `src/Services/Events.API/Controllers/EventsController.cs`, `src/Services/Events.API/Controllers/TicketsController.cs`, `src/Services/Events.API/Controllers/AttendanceController.cs`, `src/Services/Events.API/Application/`, `src/Services/Events.API/Messaging/` |
| Shared.Domain | `src/Shared/Shared.Domain/Entities/Entity.cs`, `src/Shared/Shared.Domain/Entities/User.cs`, `src/Shared/Shared.Domain/Entities/EventEntities.cs` |
| Shared.Infrastructure | `src/Shared/Shared.Infrastructure/Data/AuthDbContext.cs`, `src/Shared/Shared.Infrastructure/Data/UsersDbContext.cs`, `src/Shared/Shared.Infrastructure/Data/EventsDbContext.cs`, `src/Shared/Shared.Infrastructure/Data/Migrations/` |
