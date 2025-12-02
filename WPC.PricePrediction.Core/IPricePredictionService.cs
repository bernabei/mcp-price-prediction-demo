using WPC.PricePrediction.Core.Models;

namespace WPC.PricePrediction.Core
{
    public interface IPricePredictionService
    {
        Task<PricePredictionResponse> PredictPrice(ProductFeatures features);
    }
}
