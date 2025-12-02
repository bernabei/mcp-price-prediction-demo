using WPC.PricePrediction.Core;
using WPC.PricePrediction.Core.Models;

namespace WPC.MCP.PricePrediction
{
    public class PricePredictionService : IPricePredictionService
    {
        // Coefficienti del modello (semplificato per demo)
        private static readonly Dictionary<string, double> CategoryMultipliers = new()
        {
            { "electronics", 1.2 },
            { "clothing", 0.6 },
            { "furniture", 0.8 },
            { "books", 0.4 },
            { "toys", 0.7 },
            { "sports", 0.9 }
        };

        private static readonly Dictionary<string, double> ConditionFactors = new()
        {
            { "new", 1.0 },
            { "like_new", 0.85 },
            { "good", 0.65 },
            { "fair", 0.45 },
            { "poor", 0.25 }
        };

        private static readonly Dictionary<string, double> BrandPremiums = new()
        {
            { "apple", 1.3 },
            { "samsung", 1.15 },
            { "sony", 1.2 },
            { "nike", 1.1 },
            { "generic", 0.9 }
        };

        public Task<PricePredictionResponse> PredictPrice(ProductFeatures features)
        {
            var factors = new List<string>();
            double basePrice = features.OriginalPrice.HasValue ? Convert.ToDouble(features.OriginalPrice.Value) : 100.0;

            // 1. Fattore categoria
            double categoryMult = CategoryMultipliers.GetValueOrDefault(
                features.Category?.ToLower() ?? "generic", 0.7);
            factors.Add($"Categoria '{features.Category}': {categoryMult:P0} del valore base");

            // 2. Fattore condizione
            double conditionFactor = ConditionFactors.GetValueOrDefault(
                features.Condition?.ToLower() ?? "good", 0.65);
            factors.Add($"Condizione '{features.Condition}': {conditionFactor:P0} del valore");

            // 3. Deprezzamento per età
            double ageDepreciation = CalculateAgeDepreciation(
                features.AgeInMonths, features.Category?.ToLower());
            factors.Add($"Età {features.AgeInMonths} mesi: -{(1 - ageDepreciation):P0} deprezzamento");

            // 4. Premium del brand
            double brandPremium = BrandPremiums.GetValueOrDefault(
                features.Brand?.ToLower() ?? "generic", 0.9);
            factors.Add($"Brand '{features.Brand}': {(brandPremium - 1):+#0.0%;-#0.0%;0%} premium");

            // 5. Domanda di mercato
            double demandMultiplier = 1.0;
            if (features.MarketDemand.HasValue)
            {
                demandMultiplier = 0.7 + (features.MarketDemand.Value / 10.0) * 0.6;
                factors.Add($"Domanda mercato ({features.MarketDemand}/10): {demandMultiplier:P0}");
            }

            // 6. Garanzia residua
            if (features.HasWarranty)
            {
                demandMultiplier *= 1.15;
                factors.Add("Garanzia attiva: +15% sul valore");
            }

            // 7. Features speciali
            if (features.Features?.Length > 0)
            {
                double featureBonus = 1.0 + (features.Features.Length * 0.03);
                demandMultiplier *= featureBonus;
                factors.Add($"Features extra ({features.Features.Length}): +{(featureBonus - 1):P0}");
            }

            // Calcolo finale
            double predictedPrice = basePrice
                * categoryMult
                * conditionFactor
                * ageDepreciation
                * brandPremium
                * demandMultiplier;

            // Confidence score basato sulla completezza dei dati
            double confidence = CalculateConfidence(features);

            // Range di prezzo (±15%)
            var range = new PriceRange
            {
                Min = predictedPrice * 0.85,
                Max = predictedPrice * 1.15
            };

            // Strategia consigliata
            string strategy = DetermineStrategy(predictedPrice, features);

            var pricePrediction = new PricePredictionResponse
            {
                PredictedPrice = Math.Round(predictedPrice, 2),
                ConfidenceScore = Math.Round(confidence, 2),
                Range = range,
                FactorsConsidered = factors,
                RecommendedStrategy = strategy
            };

            return Task.FromResult(pricePrediction);
        }

        private double CalculateAgeDepreciation(int ageMonths, string category)
        {
            // Deprezzamento diverso per categoria
            double monthlyDepreciation = category switch
            {
                "electronics" => 0.03,  // 3% al mese
                "clothing" => 0.05,     // 5% al mese
                "furniture" => 0.01,    // 1% al mese
                _ => 0.02               // 2% al mese default
            };

            double depreciation = 1.0 - (ageMonths * monthlyDepreciation);
            return Math.Max(depreciation, 0.1); // Minimo 10% del valore
        }

        private double CalculateConfidence(ProductFeatures features)
        {
            double confidence = 0.5; // Base confidence

            if (features.OriginalPrice.HasValue) confidence += 0.2;
            if (!string.IsNullOrEmpty(features.Category)) confidence += 0.1;
            if (!string.IsNullOrEmpty(features.Condition)) confidence += 0.1;
            if (features.MarketDemand.HasValue) confidence += 0.1;

            return Math.Min(confidence, 1.0);
        }

        private string DetermineStrategy(double predictedPrice, ProductFeatures features)
        {
            if (features.MarketDemand >= 8)
                return "Alta domanda: considera di listare al limite superiore del range";

            if (features.AgeInMonths > 24)
                return "Prodotto datato: prezzo competitivo consigliato per vendita rapida";

            if (features.Condition == "new" || features.Condition == "like_new")
                return "Ottima condizione: puoi puntare al limite superiore del range";

            return "Consigliato prezzo nella fascia media del range per bilanciare velocità e profitto";
        }
    }
}
