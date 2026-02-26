using Hornet.Infrastructure;
using Hornet.Infrastructure.Data;
using Hornet.Processor;
using Hornet.Processor.Application.Handlers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IHashMessageHandler, HashMessageHandler>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

await host.ApplyMigrationsAsync();

host.Run();