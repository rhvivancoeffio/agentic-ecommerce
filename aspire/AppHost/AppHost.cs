var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL (efímero)
var postgresPassword = builder.AddParameter("postgres-password", secret: true);
var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithPgAdmin();

var agenticecommerceDb = postgres.AddDatabase("agenticecommerce");

// RabbitMQ (efímero)
var rabbitMq = builder.AddRabbitMQ("rabbitmq");

// Server (MCP + API)
var server = builder.AddProject<Projects.Server>("server")
    .WithHttpEndpoint(port: 4444, name: "server")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(postgres)
    .WithReference(agenticecommerceDb, "DefaultConnection")
    .WithReference(rabbitMq)
    .WaitFor(postgres);

// Worker (Background Jobs)
var worker = builder.AddProject<Projects.Worker>("worker")
    .WithReference(postgres)
    .WithReference(agenticecommerceDb, "DefaultConnection")
    .WithReference(rabbitMq)
    .WaitFor(postgres)
    .WaitFor(rabbitMq);

builder.Build().Run();
