using Microsoft.Extensions.Configuration;
using WPC.PricePrediction.Core;
using WPC.PricePrediction.Core.Models;

namespace WPC.PricePrediction.Tests
{
    public class DataversePricePredictionServiceTests
    {
        private readonly IConfiguration _configuration;
        private readonly string? _clientId;
        private readonly string? _clientSecret;
        private readonly string? _tenantId;
        private readonly string? _scope;
        private readonly MicrosoftServiceClient _msClient;

        public DataversePricePredictionServiceTests()
        {
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", false, false)
                .AddJsonFile("appsettings.local.json", true, false)
                .Build();

            _clientId = _configuration["clientId"];
            _clientSecret = _configuration["clientSecret"];
            _tenantId = _configuration["tenantId"];
            _scope = _configuration["scope"];

            _msClient = new MicrosoftServiceClient(_clientId, _clientSecret, _tenantId, _scope);
        }

        [Fact]
        public async Task PricePrediction()
        {
            // Arrange
            IPricePredictionService ppService = new Dataverse.PricePredictionService(_msClient);

            // Act
            var response = await ppService.PredictPrice(new ProductFeatures
            {
                Category = "Electronics",
                Brand = "BrandX",
                Condition = "new",
                AgeInMonths = 0,
                MarketDemand = 8,
                HasWarranty = true
            });

            // Assert
            Assert.NotNull(response);
        }
    }
}
