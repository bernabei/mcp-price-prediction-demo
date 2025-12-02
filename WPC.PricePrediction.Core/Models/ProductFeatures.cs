namespace WPC.PricePrediction.Core.Models
{
    public class ProductFeatures
    {
        public string Category { get; set; }
        public string Brand { get; set; }
        public string Condition { get; set; }
        public int AgeInMonths { get; set; }
        public int? OriginalPrice { get; set; }
        public int? MarketDemand { get; set; } // 1-10 scala
        public bool HasWarranty { get; set; }
        public string[] Features { get; set; }
    }
}
