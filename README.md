# Modular Monolito - Evently

Sistema de gestao de eventos baseado em microsservicos .NET 8 com arquitetura moderna.

## Indice

- [Visao Geral](#visao-geral)
- [Arquitetura](#arquitetura)
- [Tecnologias](#tecnologias)
- [Estrutura do Projeto](#estrutura-do-projeto)
- [Como Rodar](#como-rodar)
- [Docker](#docker)
- [.NET Aspire](#net-aspire)
- [Fluxo de Autenticacao JWT + JWKS](#fluxo-de-autenticacao-jwt--jks)
- [Exemplos de Chamadas](#exemplos-de-chamadas)
- [Testes](#testes)
- [Postman](#postman)

---

## Visao Geral

Evently e um template de microsservicos .NET 8 que implementa:

- **Gestao de Usuarios**: Cadastro e autenticacao
- **Gestao de Eventos**: Criacao de eventos e compra de ingressos
- **Registro de Presenca**: Check-in em eventos
- **API Gateway**: Centralizacao de requisicoes com Kong Gateway

---

## Arquitetura

```
                                    ┌─────────────────┐
                                    │     Clients      │
                                    └────────┬────────┘
                                             │
                                    ┌────────▼────────┐
                                    │   Kong Gateway  │
                                    │   localhost:5000 │
                                    │  JWT Plugin     │
                                    └────────┬────────┘
                                             │
                                    ┌────────▼────────┐
                                    │   Gateway API   │
                                    │ /api/auth + JWKS│
                                    │   localhost:5010│
                                    └────────┬────────┘
                                             │
                    ┌────────────────────────┼────────────────────────┐
                    │                        │                        │
             ┌──────▼──────┐          ┌──────▼──────┐
             │  Users API  │          │ Events API │
             │  :5002      │          │  :5003     │
             └──────┬──────┘          └──────┬──────┘
                    │                        │
                    └────────────┬────────────┘
                                 │
                          ┌──────▼──────┐
                          │  SQL Server │
                          └─────────────┘
                                 │
                          ┌──────▼──────┐
                          │  RabbitMQ   │
                          └─────────────┘
```

### Servicos

| Servico | Descricao | Porta |
|---------|-----------|-------|
| Kong Gateway | Kong API Gateway + JWT Plugin | 5000 |
| Gateway | /api/auth (autenticacao) + JWKS | 5010 |
| UsersAPI | Gestao de usuarios | 5002 |
| EventsAPI | Gestao de eventos, ingressos e presenca | 5003 |

---

## Tecnologias

| Componente | Tecnologia |
|-----------|------------|
| Runtime | .NET 8.0 |
| Framework | ASP.NET Core |
| API Gateway | Kong Gateway 3.6 |
| ORM | Entity Framework Core 8.0 |
| Database | SQL Server 2022 |
| Messaging | RabbitMQ |
| CQRS | MediatR 12.2.0 |
| Authentication | JWT + JWKS |
| Logging | Serilog |
| API Documentation | Swagger |
| Orchestration | .NET Aspire 8.0 |
| Containers | Docker |
| Tests | xUnit, Moq, FluentAssertions |

---

## Estrutura do Projeto

```
Evently/
├── src/
│   ├── Gateway/                    # /api/auth (Controllers, Entities, EF Auth)
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   ├── appsettings.json
│   │   └── Program.cs
│   ├── Services/
│   │   ├── Users.API/              # Users domain
│   │   │   ├── Application/
│   │   │   ├── Controllers/
│   │   │   ├── Data/
│   │   │   ├── DTOs/
│   │   │   ├── Entities/
│   │   │   ├── appsettings.json
│   │   │   └── Program.cs
│   │   └── Events.API/             # Events domain
│   │       ├── Application/
│   │       ├── Controllers/
│   │       ├── Data/
│   │       ├── DTOs/
│   │       ├── Entities/
│   │       ├── Messaging/
│   │       ├── appsettings.json
│   │       └── Program.cs
│   └── Shared/
│       ├── Shared.Domain/          # Entidades base
│       ├── Shared.Infrastructure/   # EF Core, RabbitMQ
│       └── Shared.Common/          # JWT, Extensions
├── tests/
│   ├── Unit/
│   └── Integration/
├── docker/
│   ├── docker-compose.yml
│   ├── docker-compose.prod.yml
│   ├── Users.Dockerfile
│   ├── Events.Dockerfile
│   └── Gateway.Dockerfile
├── aspire/
│   ├── Evently.AppHost/            # Orquestrador Aspire
│   └── Evently.ServiceDefaults/    # Configuracoes padrao
├── postman/
│   ├── Evently.postman_collection.json
│   └── Evently.postman_environment.json
└── README.md
```

---

## Como Rodar

### Pré-requisitos

- .NET 8.0 SDK
- SQL Server 2022 (ou Docker)
- RabbitMQ (ou Docker)

### Localmente (sem Docker)

1. **Configure os bancos de dados** nos arquivos `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=EventlyDb;User Id=sa;Password=Evently2024!;TrustServerCertificate=True"
  }
}
```

2. **Rode os servicos na seguinte ordem**:

```bash
# Terminal 1 - UsersAPI
cd src/Services/Users.API
dotnet run

# Terminal 2 - EventsAPI
cd src/Services/Events.API
dotnet run

# Terminal 3 - Gateway (/api/auth aqui + proxy para Users/Events)
cd src/Gateway
dotnet run
```

3. **Acesse o Gateway**: http://localhost:5000

---

## Docker

### Subir todos os servicos

```bash
cd docker
docker-compose up -d
```

### Kong Gateway

O Kong Gateway substitui o YARP como API Gateway. Acesse:
- **Proxy**: http://localhost:5000
- **Admin API**: http://localhost:5001

### Servicos Disponiveis

| Servico | URL |
|---------|-----|
| Kong Gateway | http://localhost:5000 (Docker homelab: ex. `5010`) |
| Kong Admin API | http://localhost:5001 |
| Gateway (Auth) | http://localhost:5010 |
| UsersAPI | Via Kong em producao; direto `http://localhost:5002` em dev |
| EventsAPI | Via Kong em producao; direto `http://localhost:5003` em dev |
| RabbitMQ | http://localhost:15672 (guest/guest) |
| SQL Server | localhost:14330 (mapeado no `docker/docker-compose.yml`; evita conflito com instancia local) |

### Parar todos os servicos

```bash
docker-compose down
```

### Rebuild

```bash
docker-compose up -d --build
```

---

## .NET Aspire

### Rodar com Aspire

```bash
cd aspire/Evently.AppHost
dotnet run
```

O Aspire abre um dashboard visual com:
- Status dos servicos
- Logs centralizados
- Links para cada servico
- Health checks

### Configuracao

O arquivo `Program.cs` define a orquestracao:

```csharp
var usersApi = builder.AddProject("usersapi", "...")
    .WithReference(sqlUsers)
    .WaitFor(sqlUsers)
    .WithHttpEndpoint(port: 5002);

var eventsApi = builder.AddProject("eventsapi", "...")
    .WithReference(sqlEvents)
    .WaitFor(sqlEvents)
    .WithReference(rabbitMQ)
    .WaitFor(rabbitMQ)
    .WithHttpEndpoint(port: 5003);

var gateway = builder.AddProject("gateway", "...")
    .WithReference(sqlAuth)
    .WaitFor(sqlAuth)
    .WithHttpEndpoint(port: 5000)
    .WaitFor(usersApi)
    .WaitFor(eventsApi);
```

---

## Fluxo de Autenticacao JWT + JWKS

### 1. Registro/Login

```
Cliente                              Gateway
  │                                       │
  │──── POST /api/auth/login ────────────▶│
  │     { email, password }               │
  │◀─── { token, user } ──────────────────│
  │                                       │
```

### 2. JWKS (Validacao de Token)

```
Microservico                          Gateway (/api/auth/jwks)
     │                                    │
     │──── GET /api/auth/jwks ───────────▶│
     │◀─── { keys: [...] } ───────────────│
     │                                    │
     │  (Valida token localmente)          │
```

### 3. Acesso aos Microservicos

```
Cliente                              Gateway                          UsersAPI
  │                                       │                               │
  │──── GET /api/users (Bearer token) ───▶│                               │
  │     Authorization: Bearer {token}      │──── Forward Request ──────────▶│
  │                                       │     (com token nos headers)    │
  │◀─── Response ─────────────────────────│◀─── Response ──────────────────│
  │                                       │                               │
```

### Codigo de Validacao (JwtMiddleware)

```csharp
var handler = new JwtSecurityTokenHandler();
var key = Encoding.UTF8.GetBytes(securityKey);

handler.ValidateToken(token, new TokenValidationParameters
{
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(key),
    ValidateIssuer = true,
    ValidIssuer = "Gateway",           // igual a Jwt__Issuer no Gateway/Users/Events
    ValidateAudience = true,
    ValidAudience = "Evently",
    ValidateLifetime = true
}, out _);
```

---

## Exemplos de Chamadas

### 1. Login

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email": "admin@test.com", "password": "123456"}'
```

**Resposta:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresIn": 3600,
    "user": {
      "id": "11111111-1111-1111-1111-111111111111",
      "email": "admin@test.com",
      "name": "Admin User",
      "role": "Admin"
    }
  }
}
```

### 2. Criar Evento

```bash
curl -X POST http://localhost:5003/api/events \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {token}" \
  -d '{
    "title": "Tech Conference 2026",
    "description": "Annual tech conference",
    "date": "2026-06-15T09:00:00Z",
    "maxAttendees": 500
  }'
```

### 3. Comprar Ingresso

```bash
curl -X POST http://localhost:5003/api/tickets \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {token}" \
  -d '{"eventId": "event-uuid-here"}'
```

### 4. Registrar Presenca

```bash
curl -X POST http://localhost:5003/api/attendance \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {token}" \
  -d '{"eventId": "event-uuid-here"}'
```

---

## Testes

### Rodar Testes Unitarios

```bash
cd tests/Unit
dotnet test
```

### Rodar Testes de Integracao

```bash
cd tests/Integration
dotnet test
```

### Cobertura

Os testes cobrem:
- Entidades de dominio
- Servicos JWT/JWKS
- Commands e Queries (MediatR)
- APIs (com WebApplicationFactory)

---

## Postman

### Importar Collection

1. Abra o Postman
2. Clique em **Import**
3. Selecione o arquivo `postman/Evently.postman_collection.json`

### Configurar Environment

1. Importe `postman/Evently.postman_environment.json` para desenvolvimento local **ou** `postman/Evently_Homelab.postman_environment.json` para o stack Docker/homelab.
2. Ajuste as variáveis conforme o host/porta do Gateway:
   - `baseUrl`: única porta de entrada (`http://localhost:5000` local; homelab exemplo `http://192.168.68.53:5010`).
   - `authUrl`: opcional — mantenha igual a `baseUrl` (retrocompatível com scripts antigos).

### Ordem de Chamadas

1. **Auth > Login** - Obter token
2. **Users > List Users** - Listar usuarios
3. **Events > Create Event** - Criar evento
4. **Events > Purchase Ticket** - Comprar ingresso
5. **Events > Register Attendance** - Registrar presenca

---

## Dados Iniciais (Seed)

O Gateway (`EventlyDb`, schemas `auth` / `users` / `events`) cria automaticamente no seed:

| Email | Senha | Role |
|-------|-------|------|
| admin@test.com | 123456 | Admin |
| user@test.com | 123456 | User |

---

## Configuracao de Ambiente

### Variaveis de Ambiente

| Variavel | Descricao | Valor Padrao |
|----------|-----------|--------------|
| ASPNETCORE_ENVIRONMENT | Development/Production | Development |
| ConnectionStrings__DefaultConnection | String de conexao SQL | - |
| Jwt__SecurityKey | Chave secreta JWT | - |
| Jwt__Issuer | Emissor do token | Gateway (mesmo valor em Gateway, Users e Events) |
| Jwt__Audience | Audiencia do token | Evently |
| RabbitMQ__HostName | Host do RabbitMQ | localhost |

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=EventlyDb;User Id=sa;Password=Evently2024!;TrustServerCertificate=True"
  },
  "Jwt": {
    "SecurityKey": "EventlySecretKey2024!@#$%^&*()_+VeryLongSecureKey123456",
    "Issuer": "Gateway",
    "Audience": "Evently",
    "ExpirationMinutes": 60
  },
  "RabbitMQ": {
    "HostName": "localhost",
    "UserName": "guest",
    "Password": "guest"
  }
}
```

---

## Boas Praticas Implementadas

- **Clean Architecture**: Separacao clara de responsabilidades
- **CQRS com MediatR**: Commands e Queries separados
- **Repository Pattern**: Abstração de acesso a dados
- **Domain Events**: Eventos de dominio para comunicacao
- **JWT + JWKS**: Autenticacao descentralizada
- **Serilog**: Logging estruturado
- **Health Checks**: Monitoramento de servicos
- **Swagger**: Documentacao automatica da API

---

## Licenca

MIT License

---

## Suporte

Para duvidas ou problemas, abra uma issue no repositorio.