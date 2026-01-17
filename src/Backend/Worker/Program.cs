using Application;
using Infrastructure;
using Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<ProductRequestConsumerService>();

var host = builder.Build();
host.Run();
