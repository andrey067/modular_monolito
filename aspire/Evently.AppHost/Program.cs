using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

// Password: omitted => Aspire generates a strong sa password (see dashboard / user secrets).
var sqlServer = builder.AddSqlServer("sqlserver");
var sqlEvently = sqlServer.AddDatabase("EventlyDb");

var rabbitMQ = builder.AddRabbitMQ("rabbitmq");

var usersApi = builder.AddProject("usersapi", "../../src/Services/Users.API/Users.API.csproj")
    .WithReference(sqlEvently);

var eventsApi = builder.AddProject("eventsapi", "../../src/Services/Events.API/Events.API.csproj")
    .WithReference(sqlEvently)
    .WithReference(rabbitMQ);

var gateway = builder.AddProject("gateway", "../../src/Gateway/Gateway.API.csproj")
    .WithReference(sqlEvently);

builder.Build().Run();
