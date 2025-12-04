using System.Text.Json;
using System.Text.Json.Serialization;
using WPC.PricePrediction.Core;
using WPC.PricePrediction.Core.Models;
using WPC.PricePrediction.Dataverse.Models;

namespace WPC.PricePrediction.Dataverse
{    public class PricePredictionService : IPricePredictionService
    {
        private MicrosoftServiceClient _msDataverseClient;

        public PricePredictionService(MicrosoftServiceClient msDataverseClient)
        {
            _msDataverseClient = msDataverseClient ?? throw new ArgumentNullException(nameof(msDataverseClient));
        }

        public async Task<PricePredictionResponse> PredictPrice(ProductFeatures features)
        {
            if (features == null)
                throw new ArgumentNullException(nameof(features));

            var newProduct = new DataverseProductNewDto
            {
                ProductName = $"Product '{features.Category}'"
            };

            // Cerca prodotti simili nel Dataverse per calcolare il prezzo
            var getResponse = await _msDataverseClient.GetAsync<DataverseProductsResponse>("/api/data/v9.2/nf_products");
            var similarProducts = getResponse?.Value;
            if (Enum.TryParse<ProductCategory>(features.Category, true, out var parsedCategory))
            {
                similarProducts = similarProducts?
                    .Where(prod => prod.Category == (int)parsedCategory)
                    .ToList();
                newProduct.Category = (int)parsedCategory;
            } 

            // Calcola il prezzo basandosi sui prodotti simili
            var prediction = CalculatePricePrediction(features, similarProducts);

            // inserisce il prodotto e l'offerta correlata
            newProduct.BasePrice = Convert.ToDecimal(prediction.PredictedPrice);
            var postProductResponse = await _msDataverseClient.PostAsync<DataverseProductNewDto, DataverseProductDto>(
                "/api/data/v9.2/nf_products", 
                newProduct);
            var newOffer = new DataverseOfferNewDto
            {
                Name = $"Offer for {postProductResponse.ProductName}",
                ProductId = $"/nf_products({postProductResponse.ProductId})",
                MinPrice = Convert.ToDecimal(prediction.Range.Min),
                MaxPrice = Convert.ToDecimal(prediction.Range.Max),
                EstimatedPrice = Convert.ToDecimal(prediction.PredictedPrice),
                StartDate = DateTimeOffset.UtcNow,
                EndDate = DateTimeOffset.UtcNow.AddDays(10)
            };
            var postResponse = await _msDataverseClient.PostAsync<DataverseOfferNewDto, DataverseOfferDto>(
                "/api/data/v9.2/nf_offers", 
                newOffer);

            // restiruisce la predizione calcolata
            return prediction;
        }

        private PricePredictionResponse CalculatePricePrediction(
            ProductFeatures features,
            List<DataverseProductDto> similarProducts)
        {
            // Se ci sono prodotti simili, usa i loro prezzi come riferimento
            if (similarProducts.Any() && similarProducts.Any(p => p.BasePrice.HasValue))
            {
                var prices = similarProducts
                    .Where(p => p.BasePrice.HasValue)
                    .Select(p => p.BasePrice!.Value)
                    .ToList();

                var avgPrice = prices.Average();
                var minPrice = prices.Min();
                var maxPrice = prices.Max();

                // Applica fattori di aggiustamento
                var adjustedPrice = ApplyAdjustmentFactors((double)avgPrice, features);

                return new PricePredictionResponse
                {
                    PredictedPrice = adjustedPrice,
                    ConfidenceScore = CalculateConfidence(similarProducts.Count, features),
                    Range = new PriceRange
                    {
                        Min = Math.Max(0, adjustedPrice * 0.85),
                        Max = adjustedPrice * 1.15
                    },
                    FactorsConsidered = BuildFactorsList(features, similarProducts.Count),
                    RecommendedStrategy = DetermineStrategy(features, adjustedPrice)
                };
            }
            else
            {
                // Fallback: usa il prezzo originale se disponibile
                var basePrice = features.OriginalPrice ?? 100;
                var adjustedPrice = ApplyAdjustmentFactors(basePrice, features);

                return new PricePredictionResponse
                {
                    PredictedPrice = adjustedPrice,
                    ConfidenceScore = 0.5, // Bassa confidenza senza dati storici
                    Range = new PriceRange
                    {
                        Min = Math.Max(0, adjustedPrice * 0.7),
                        Max = adjustedPrice * 1.3
                    },
                    FactorsConsidered = BuildFactorsList(features, 0),
                    RecommendedStrategy = "Prezzo basato su stima - raccogliere più dati simili"
                };
            }
        }

        private double ApplyAdjustmentFactors(double basePrice, ProductFeatures features)
        {
            var price = basePrice;

            // Aggiustamento per condizione
            price *= features.Condition?.ToLowerInvariant() switch
            {
                "new" => 1.0,
                "like_new" => 0.9,
                "good" => 0.75,
                "fair" => 0.6,
                "poor" => 0.4,
                _ => 0.75
            };

            // Aggiustamento per età
            if (features.AgeInMonths > 0)
            {
                var depreciationFactor = Math.Max(0.3, 1.0 - (features.AgeInMonths * 0.01));
                price *= depreciationFactor;
            }

            // Aggiustamento per domanda di mercato
            if (features.MarketDemand.HasValue)
            {
                var demandFactor = 0.8 + (features.MarketDemand.Value * 0.04); // Range: 0.84 - 1.2
                price *= demandFactor;
            }

            // Bonus per garanzia
            if (features.HasWarranty)
            {
                price *= 1.1;
            }

            return Math.Round(price, 2);
        }

        private double CalculateConfidence(int similarProductsCount, ProductFeatures features)
        {
            var confidence = 0.5; // Base confidence

            // Più prodotti simili = maggiore confidenza
            confidence += Math.Min(0.3, similarProductsCount * 0.05);

            // Prezzo originale noto aumenta la confidenza
            if (features.OriginalPrice.HasValue)
                confidence += 0.1;

            // Domanda di mercato nota aumenta la confidenza
            if (features.MarketDemand.HasValue)
                confidence += 0.1;

            return Math.Min(1.0, Math.Round(confidence, 2));
        }

        private List<string> BuildFactorsList(ProductFeatures features, int similarProductsCount)
        {
            var factors = new List<string>
            {
                $"Categoria: {features.Category}",
                $"Condizione: {features.Condition}",
                $"Età: {features.AgeInMonths} mesi"
            };

            if (!string.IsNullOrEmpty(features.Brand))
                factors.Add($"Brand: {features.Brand}");

            if (features.MarketDemand.HasValue)
                factors.Add($"Domanda di mercato: {features.MarketDemand}/10");

            if (features.HasWarranty)
                factors.Add("Garanzia attiva");

            if (similarProductsCount > 0)
                factors.Add($"Analizzati {similarProductsCount} prodotti simili");

            return factors;
        }

        private string DetermineStrategy(ProductFeatures features, double predictedPrice)
        {
            var strategies = new List<string>();

            // Strategia basata sulla condizione
            if (features.Condition?.ToLowerInvariant() == "new" || features.Condition?.ToLowerInvariant() == "like_new")
            {
                strategies.Add("Enfatizzare le condizioni eccellenti");
            }

            // Strategia basata sulla garanzia
            if (features.HasWarranty)
            {
                strategies.Add("Evidenziare la garanzia attiva");
            }

            // Strategia basata sulla domanda
            if (features.MarketDemand.HasValue)
            {
                if (features.MarketDemand.Value >= 8)
                    strategies.Add("Alta domanda - possibile pricing premium");
                else if (features.MarketDemand.Value <= 3)
                    strategies.Add("Bassa domanda - considerare prezzo competitivo");
            }

            // Strategia basata sull'età
            if (features.AgeInMonths < 6)
            {
                strategies.Add("Prodotto recente - valorizzare la novità");
            }

            return strategies.Any() 
                ? string.Join(". ", strategies) 
                : "Prezzo standard di mercato";
        }
    }
}
