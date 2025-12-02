using ModelContextProtocol.Server;
using System.ComponentModel;
using WPC.PricePrediction.Core;
using WPC.PricePrediction.Core.Models;

namespace WPC.MCP.PricePrediction
{
    [McpServerToolType]
    public static class PricePredictionTool
    {
        [McpServerTool, Description("Predice il prezzo di vendita ottimale per un prodotto basandosi su caratteristiche come categoria, condizione, età, brand e domanda di mercato. Fornisce una stima con range di confidenza e strategia consigliata.")]
        public static async Task<PricePredictionResponse> GetPricePrediction(
            IPricePredictionService pricePredictionEngine,
            [Description("Categoria del prodotto (electronics, clothing, furniture, books, toys, sports)")]
            string category, //@enum = new[] { "electronics", "clothing", "furniture", "books", "toys", "sports" }
            [Description("Prezzo originale di acquisto (opzionale)")]
            int? original_price = null,
            [Description("Brand/marca del prodotto")]
            string brand = "generic",
            [Description("Condizione del prodotto (new, like_new, good, fair, poor)")]
            string condition = "good", //@enum = new[] { "new", "like_new", "good", "fair", "poor" }
            [Description("Età del prodotto in mesi")]
            int age_in_months = 0,
            [Description("Livello di domanda di mercato da 1 (basso) a 10 (alto)")]
            int market_demand = 5,
            [Description("Se il prodotto ha ancora garanzia attiva")]
            bool has_warranty = false,
            [Description("Lista di features/caratteristiche speciali")]
            List<string>? features = null)
        {
            var productFeatures = new ProductFeatures
            {
                Category = category,
                Brand = brand,
                Condition = condition,
                AgeInMonths = age_in_months,
                OriginalPrice = original_price,
                MarketDemand = market_demand,
                HasWarranty = has_warranty,
                Features = features != null ? features.ToArray() : Array.Empty<string>()
            };

            var prediction = await pricePredictionEngine.PredictPrice(productFeatures);
            
            return prediction;
        }
    }
}
