using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using WPC.MCP.PricePrediction;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer()
//    .WithStdioServerTransport()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Register the application level dependencies
builder.Services.AddSingleton<IPricePredictionEngine, PricePredictionEngine>();

var app = builder.Build();

// Register MCP server and utility endpoints (HTTP mode)
app.MapGet("/api/healthz", () => Results.Ok("Healthy"));
app.MapMcp();

await app.RunAsync();