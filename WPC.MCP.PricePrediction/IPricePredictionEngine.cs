namespace WPC.MCP.PricePrediction
{
    public interface IPricePredictionEngine
    {
        Task<PricePrediction> PredictPrice(ProductFeatures features);
    }
}