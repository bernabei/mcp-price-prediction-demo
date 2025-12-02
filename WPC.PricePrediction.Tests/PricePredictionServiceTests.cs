using FluentAssertions;
using WPC.MCP.PricePrediction;
using WPC.PricePrediction.Core.Models;
using Xunit;

namespace WPC.PricePrediction.Tests;

/// <summary>
/// Unit test per PricePredictionService del progetto Core
/// </summary>
public class PricePredictionServiceTests
{
    private readonly PricePredictionService _service;

    public PricePredictionServiceTests()
    {
        _service = new PricePredictionService();
    }

    #region Basic Functionality Tests

    [Fact]
    public async Task PredictPrice_ShouldReturnValidPrediction_WithMinimalData()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.Should().NotBeNull();
        result.PredictedPrice.Should().BeGreaterThan(0);
        result.ConfidenceScore.Should().BeInRange(0, 1);
        result.Range.Should().NotBeNull();
        result.Range.Min.Should().BeLessThan(result.PredictedPrice);
        result.Range.Max.Should().BeGreaterThan(result.PredictedPrice);
        result.FactorsConsidered.Should().NotBeEmpty();
        result.RecommendedStrategy.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PredictPrice_ShouldReturnPrediction_WithoutOriginalPrice()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = null,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.Should().NotBeNull();
        result.PredictedPrice.Should().BeGreaterThan(0, "dovrebbe usare un prezzo base di default");
        result.ConfidenceScore.Should().BeLessThan(1.0, "senza prezzo originale la confidenza dovrebbe essere minore");
    }

    #endregion

    #region Category Multiplier Tests

    [Theory]
    [InlineData("electronics", 100, 50)]  // Elettronica ha moltiplicatore alto
    [InlineData("books", 100, 20)]         // Libri hanno moltiplicatore basso
    [InlineData("furniture", 100, 40)]     // Mobili nel mezzo
    public async Task PredictPrice_ShouldApplyCategoryMultiplier(string category, int originalPrice, double minExpectedPrice)
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = category,
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = originalPrice,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.PredictedPrice.Should().BeGreaterThan(minExpectedPrice);
        result.FactorsConsidered.Should().Contain(f => f.Contains(category, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task PredictPrice_ElectronicsShouldCostMoreThanBooks_SameConditions()
    {
        // Arrange
        var electronicsFeatures = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var booksFeatures = new ProductFeatures
        {
            Category = "books",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var electronicsResult = await _service.PredictPrice(electronicsFeatures);
        var booksResult = await _service.PredictPrice(booksFeatures);

        // Assert
        electronicsResult.PredictedPrice.Should().BeGreaterThan(booksResult.PredictedPrice,
            "l'elettronica ha un moltiplicatore di categoria più alto");
    }

    #endregion

    #region Condition Factor Tests

    [Theory]
    [InlineData("new", 1.0)]
    [InlineData("like_new", 0.85)]
    [InlineData("good", 0.65)]
    [InlineData("fair", 0.45)]
    [InlineData("poor", 0.25)]
    public async Task PredictPrice_ShouldApplyConditionFactor(string condition, double expectedMinFactor)
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = condition,
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.FactorsConsidered.Should().Contain(f => f.Contains(condition, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task PredictPrice_NewConditionShouldCostMoreThanPoor()
    {
        // Arrange
        var newFeatures = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "new",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var poorFeatures = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "poor",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var newResult = await _service.PredictPrice(newFeatures);
        var poorResult = await _service.PredictPrice(poorFeatures);

        // Assert
        newResult.PredictedPrice.Should().BeGreaterThan(poorResult.PredictedPrice * 2,
            "un prodotto nuovo dovrebbe valere molto di più di uno in cattive condizioni");
    }

    #endregion

    #region Age Depreciation Tests

    [Fact]
    public async Task PredictPrice_ShouldApplyAgeDepreciation_ForElectronics()
    {
        // Arrange
        var newProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var oldProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 12,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var newResult = await _service.PredictPrice(newProduct);
        var oldResult = await _service.PredictPrice(oldProduct);

        // Assert
        oldResult.PredictedPrice.Should().BeLessThan(newResult.PredictedPrice,
            "l'elettronica perde valore con l'età");
        oldResult.FactorsConsidered.Should().Contain(f => f.Contains("12 mesi"));
    }

    [Fact]
    public async Task PredictPrice_ElectronicsDepreciatesFasterThanFurniture()
    {
        // Arrange
        var oldElectronics = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 12,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var oldFurniture = new ProductFeatures
        {
            Category = "furniture",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 12,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var newElectronics = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var newFurniture = new ProductFeatures
        {
            Category = "furniture",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var oldElecResult = await _service.PredictPrice(oldElectronics);
        var newElecResult = await _service.PredictPrice(newElectronics);
        var oldFurnResult = await _service.PredictPrice(oldFurniture);
        var newFurnResult = await _service.PredictPrice(newFurniture);

        var elecDepreciation = (newElecResult.PredictedPrice - oldElecResult.PredictedPrice) / newElecResult.PredictedPrice;
        var furnDepreciation = (newFurnResult.PredictedPrice - oldFurnResult.PredictedPrice) / newFurnResult.PredictedPrice;

        // Assert
        elecDepreciation.Should().BeGreaterThan(furnDepreciation,
            "l'elettronica si deprezza più velocemente dei mobili");
    }

    #endregion

    #region Brand Premium Tests

    [Theory]
    [InlineData("apple")]
    [InlineData("samsung")]
    [InlineData("sony")]
    public async Task PredictPrice_ShouldApplyBrandPremium_ForKnownBrands(string brand)
    {
        // Arrange
        var brandedProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = brand,
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var genericProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var brandedResult = await _service.PredictPrice(brandedProduct);
        var genericResult = await _service.PredictPrice(genericProduct);

        // Assert
        brandedResult.PredictedPrice.Should().BeGreaterThan(genericResult.PredictedPrice,
            $"il brand {brand} dovrebbe avere un premium");
        brandedResult.FactorsConsidered.Should().Contain(f => f.Contains(brand, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task PredictPrice_AppleShouldHaveHighestPremium()
    {
        // Arrange
        var appleProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = "apple",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var samsungProduct = new ProductFeatures
        {
            Category = "electronics",
            Brand = "samsung",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var appleResult = await _service.PredictPrice(appleProduct);
        var samsungResult = await _service.PredictPrice(samsungProduct);

        // Assert
        appleResult.PredictedPrice.Should().BeGreaterThan(samsungResult.PredictedPrice,
            "Apple dovrebbe avere un premium maggiore di Samsung");
    }

    #endregion

    #region Market Demand Tests

    [Theory]
    [InlineData(1)]   // Bassa domanda
    [InlineData(5)]   // Media domanda
    [InlineData(10)]  // Alta domanda
    public async Task PredictPrice_ShouldConsiderMarketDemand(int demand)
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = demand,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.FactorsConsidered.Should().Contain(f => f.Contains($"({demand}/10)"));
    }

    [Fact]
    public async Task PredictPrice_HighDemandShouldIncreasePrice()
    {
        // Arrange
        var lowDemand = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 1,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var highDemand = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 10,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var lowResult = await _service.PredictPrice(lowDemand);
        var highResult = await _service.PredictPrice(highDemand);

        // Assert
        highResult.PredictedPrice.Should().BeGreaterThan(lowResult.PredictedPrice,
            "alta domanda dovrebbe aumentare il prezzo");
    }

    [Fact]
    public async Task PredictPrice_ShouldRecommendPremiumPricing_ForHighDemand()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 100,
            MarketDemand = 9,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.RecommendedStrategy.ToLower().Should().Contain("alta domanda");
        result.RecommendedStrategy.ToLower().Should().Contain("superiore");
    }

    #endregion

    #region Warranty Tests

    [Fact]
    public async Task PredictPrice_WarrantyShouldIncreaseValue()
    {
        // Arrange
        var withWarranty = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = true,
            Features = Array.Empty<string>()
        };

        var withoutWarranty = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var withResult = await _service.PredictPrice(withWarranty);
        var withoutResult = await _service.PredictPrice(withoutWarranty);

        // Assert
        withResult.PredictedPrice.Should().BeGreaterThan(withoutResult.PredictedPrice,
            "la garanzia dovrebbe aumentare il valore");
        withResult.FactorsConsidered.Should().Contain(f => f.Contains("Garanzia"));
    }

    #endregion

    #region Features Tests

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public async Task PredictPrice_MoreFeaturesShouldIncreaseValue(int featureCount)
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Enumerable.Range(1, featureCount).Select(i => $"Feature{i}").ToArray()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        if (featureCount > 0)
        {
            result.FactorsConsidered.Should().Contain(f => f.Contains("Features extra"));
            result.FactorsConsidered.Should().Contain(f => f.Contains($"({featureCount})"));
        }
    }

    [Fact]
    public async Task PredictPrice_ProductWithFeaturesMoreExpensiveThanWithout()
    {
        // Arrange
        var withFeatures = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = new[] { "4K", "HDR", "SmartTV", "WiFi" }
        };

        var withoutFeatures = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var withResult = await _service.PredictPrice(withFeatures);
        var withoutResult = await _service.PredictPrice(withoutFeatures);

        // Assert
        withResult.PredictedPrice.Should().BeGreaterThan(withoutResult.PredictedPrice,
            "più features dovrebbero aumentare il prezzo");
    }

    #endregion

    #region Confidence Score Tests

    [Fact]
    public async Task PredictPrice_ConfidenceShouldIncreaseWithMoreData()
    {
        // Arrange
        var minimalData = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = null,  // Senza prezzo
            MarketDemand = null,   // Senza domanda
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        var completeData = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var minimalResult = await _service.PredictPrice(minimalData);
        var completeResult = await _service.PredictPrice(completeData);

        // Assert
        completeResult.ConfidenceScore.Should().BeGreaterThan(minimalResult.ConfidenceScore,
            "più dati disponibili dovrebbero aumentare la confidenza");
    }

    [Fact]
    public async Task PredictPrice_ConfidenceShouldNeverExceedOne()
    {
        // Arrange - Tutti i dati possibili
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "apple",
            Condition = "new",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 10,
            HasWarranty = true,
            Features = new[] { "Feature1", "Feature2", "Feature3" }
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.ConfidenceScore.Should().BeLessThanOrEqualTo(1.0);
        result.ConfidenceScore.Should().BeGreaterThan(0.5);
    }

    #endregion

    #region Strategy Recommendations Tests

    [Fact]
    public async Task PredictPrice_ShouldRecommendCompetitivePricing_ForOldProducts()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 30,  // Più di 24 mesi
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.RecommendedStrategy.ToLower().Should().Contain("datato");
        result.RecommendedStrategy.ToLower().Should().Contain("competitivo");
    }

    [Fact]
    public async Task PredictPrice_ShouldRecommendPremiumPricing_ForNewCondition()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "new",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.RecommendedStrategy.ToLower().Should().Contain("condizione");
        result.RecommendedStrategy.ToLower().Should().Contain("superiore");
    }

    #endregion

    #region Price Range Tests

    [Fact]
    public async Task PredictPrice_RangeShouldBe15PercentMargin()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        var expectedMin = result.PredictedPrice * 0.85;
        var expectedMax = result.PredictedPrice * 1.15;

        result.Range.Min.Should().BeApproximately(expectedMin, 0.01);
        result.Range.Max.Should().BeApproximately(expectedMax, 0.01);
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public async Task PredictPrice_ShouldHandleNullFeatures()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = null!,
            Brand = null!,
            Condition = null!,
            AgeInMonths = 0,
            OriginalPrice = null,
            MarketDemand = null,
            HasWarranty = false,
            Features = null!
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.Should().NotBeNull();
        result.PredictedPrice.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task PredictPrice_ShouldHandleCaseInsensitiveInputs()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "ELECTRONICS",
            Brand = "APPLE",
            Condition = "GOOD",
            AgeInMonths = 0,
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.Should().NotBeNull();
        result.PredictedPrice.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task PredictPrice_ShouldHandleVeryHighAge()
    {
        // Arrange
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 120,  // 10 anni
            OriginalPrice = 1000,
            MarketDemand = 5,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.PredictedPrice.Should().BeGreaterThan(0, "anche prodotti molto vecchi dovrebbero avere un valore minimo");
        result.PredictedPrice.Should().BeLessThan(1000, "dovrebbe essere deprezzato");
    }

    #endregion

    #region Integration Tests

    [Fact]
    public async Task PredictPrice_CompleteScenario_PremiumProduct()
    {
        // Arrange - iPhone 14 Pro usato poco, in ottime condizioni
        var features = new ProductFeatures
        {
            Category = "electronics",
            Brand = "apple",
            Condition = "like_new",
            AgeInMonths = 6,
            OriginalPrice = 1200,
            MarketDemand = 9,
            HasWarranty = true,
            Features = new[] { "128GB", "5G", "ProCamera", "A16Chip" }
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.PredictedPrice.Should().BeGreaterThan(800, "un iPhone recente in ottime condizioni dovrebbe mantenere buon valore");
        result.ConfidenceScore.Should().BeGreaterThan(0.8, "con tutti i dati la confidenza dovrebbe essere alta");
        result.FactorsConsidered.Should().HaveCountGreaterThan(5);
        result.RecommendedStrategy.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PredictPrice_CompleteScenario_BudgetProduct()
    {
        // Arrange - Libro usato
        var features = new ProductFeatures
        {
            Category = "books",
            Brand = "generic",
            Condition = "good",
            AgeInMonths = 12,
            OriginalPrice = 20,
            MarketDemand = 3,
            HasWarranty = false,
            Features = Array.Empty<string>()
        };

        // Act
        var result = await _service.PredictPrice(features);

        // Assert
        result.PredictedPrice.Should().BeLessThan(15, "i libri usati perdono molto valore");
        result.PredictedPrice.Should().BeGreaterThan(2, "dovrebbe comunque avere un valore minimo");
        result.ConfidenceScore.Should().BeGreaterThan(0.7);
    }

    #endregion
}
