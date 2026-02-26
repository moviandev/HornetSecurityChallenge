using Hornet.Infrastructure;
using Hornet.Infrastructure.Data;
using Hornet.Api.Application.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();

// Native .NET OpenAPI support (Stable on .NET 10)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Servers = new List<Microsoft.OpenApi.Models.OpenApiServer>
        {
            new() { Url = "http://localhost:5001" }
        };
        return Task.CompletedTask;
    });
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IHashService, HashService>();

var app = builder.Build();

app.UseCors("AllowAll");

await app.ApplyMigrationsAsync();

if (app.Environment.IsDevelopment())
{
    // Generates the /openapi/v1.json
    app.MapOpenApi();
    
    // Replaces SwaggerUI with Scalar (Modern, Fast, and Stable)
    app.MapScalarApiReference(options =>
        options.WithTitle("Hornet Hash API")
            .WithTheme(ScalarTheme.Moon)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient));
}

app.MapControllers();

app.MapGet("/", () => Results.Redirect("/scalar/v1"));

app.Run();