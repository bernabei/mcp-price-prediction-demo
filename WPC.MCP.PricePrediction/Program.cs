using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WPC.PricePrediction.Core;

var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appSettings.json", false, false)
                .AddJsonFile("appSettings.local.json", true, false)
                .Build();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();


// ESEMPIO: Per utilizzare Dataverse come backend per la previsione dei prezzi:
builder.Services.AddSingleton(sp =>
{
    return new MicrosoftServiceClient(
        configuration["clientId"],
        configuration["clientSecret"],
        configuration["tenantId"],
        configuration["scope"]);
});
builder.Services.AddSingleton<IPricePredictionService, WPC.PricePrediction.Dataverse.PricePredictionService>();

var app = builder.Build();

// Register MCP server 
app.MapMcp();

await app.RunAsync();