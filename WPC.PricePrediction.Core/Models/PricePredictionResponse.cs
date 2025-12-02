namespace WPC.PricePrediction.Core.Models
{
    public class PricePredictionResponse
    {
        public double PredictedPrice { get; set; }
        public double ConfidenceScore { get; set; }
        public PriceRange Range { get; set; }
        public List<string> FactorsConsidered { get; set; }
        public string RecommendedStrategy { get; set; }
    }

    public class PriceRange
    {
        public double Min { get; set; }
        public double Max { get; set; }
    }
}
