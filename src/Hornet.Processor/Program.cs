using Hornet.Infrastructure;
using Hornet.Infrastructure.Data;
using Hornet.Processor;
using Hornet.Processor.Application.Handler;

var builder = Host.CreateApplicationBuilder(args);

// Registers all infrastructure (DbContext, RabbitMQ, and Repositories)
builder.Services.AddInfrastructure(builder.Configuration);

// Register the Handler as Scoped
// This allows it to be resolved inside the Worker's message loop
builder.Services.AddScoped<IHashMessageHandler, HashMessageHandler>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

await host.ApplyMigrationsAsync();

host.Run();
