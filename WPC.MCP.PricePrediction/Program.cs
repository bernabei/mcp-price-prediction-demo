using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using WPC.MCP.PricePrediction;
using WPC.PricePrediction.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer()
//    .WithStdioServerTransport()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Register the application level dependencies
builder.Services.AddSingleton<IPricePredictionService, PricePredictionService>();

var app = builder.Build();

// Register MCP server 
app.MapMcp();

await app.RunAsync();