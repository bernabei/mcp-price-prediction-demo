using System.Text.Json.Serialization;

namespace WPC.PricePrediction.Dataverse.Models;

/// <summary>
/// DTO per l'offerta Dynamics 365 (nf_offer)
/// </summary>
public class DataverseOfferDto
{
    [JsonPropertyName("nf_offerid")]
    public Guid? OfferId { get; set; }

    [JsonPropertyName("nf_offername")]
    public string? Name { get; set; }

    [JsonPropertyName("nf_productid")]
    public Guid? ProductId { get; set; }

    [JsonPropertyName("nf_estimatedprice")]
    public decimal? EstimatedPrice { get; set; }

    [JsonPropertyName("nf_minprice")]
    public decimal? MinPrice { get; set; }

    [JsonPropertyName("nf_maxprice")]
    public decimal? MaxPrice { get; set; }

    [JsonPropertyName("nf_startdate")]
    public DateTimeOffset? StartDate{ get; set; }

    [JsonPropertyName("nf_enddate")]
    public DateTimeOffset? EndDate { get; set; }
}

public class DataverseOfferNewDto
{

    [JsonPropertyName("nf_offername")]
    public string? Name { get; set; }

    [JsonPropertyName("nf_ProductID@odata.bind")]
    public string ProductId { get; set; }

    [JsonPropertyName("nf_estimatedprice")]
    public decimal? EstimatedPrice { get; set; }

    [JsonPropertyName("nf_minprice")]
    public decimal? MinPrice { get; set; }

    [JsonPropertyName("nf_maxprice")]
    public decimal? MaxPrice { get; set; }

    [JsonPropertyName("nf_startdate")]
    public DateTimeOffset? StartDate { get; set; }

    [JsonPropertyName("nf_enddate")]
    public DateTimeOffset? EndDate { get; set; }
}

/// <summary>
/// Risposta OData contenente una collezione di offerte Dynamics
/// </summary>
public class DataverseOffersResponse
{
    [JsonPropertyName("@odata.context")]
    public string? ODataContext { get; set; }

    [JsonPropertyName("value")]
    public List<DataverseOfferDto> Value { get; set; } = new();

    [JsonPropertyName("@odata.nextLink")]
    public string? NextLink { get; set; }
}
