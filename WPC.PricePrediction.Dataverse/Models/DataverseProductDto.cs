using System.Text.Json.Serialization;

namespace WPC.PricePrediction.Dataverse.Models;

/// <summary>
/// DTO per il prodotto Dynamics 365 (nf_product)
/// </summary>
public class DataverseProductDto
{

    [JsonPropertyName("nf_productid")]
    public Guid? ProductId { get; set; }

    [JsonPropertyName("nf_productname")]
    public string? ProductName { get; set; }

    [JsonPropertyName("nf_baseprice")]
    public decimal? BasePrice { get; set; }

    [JsonPropertyName("nf_baseprice_base")]
    public decimal? BasePriceBase { get; set; }

    [JsonPropertyName("nf_category")]
    public int? Category { get; set; }

    [JsonPropertyName("nf_launchdate")]
    public DateTimeOffset? LaunchDate { get; set; }

    [JsonPropertyName("createdon")]
    public DateTimeOffset? CreatedOn { get; set; }

    [JsonPropertyName("modifiedon")]
    public DateTimeOffset? ModifiedOn { get; set; }

    [JsonPropertyName("statecode")]
    public int? StateCode { get; set; }

    [JsonPropertyName("statuscode")]
    public int? StatusCode { get; set; }

    [JsonPropertyName("versionnumber")]
    public long? VersionNumber { get; set; }

    [JsonPropertyName("exchangerate")]
    public decimal? ExchangeRate { get; set; }

    [JsonPropertyName("_ownerid_value")]
    public Guid? OwnerId { get; set; }

    [JsonPropertyName("_owninguser_value")]
    public Guid? OwningUserId { get; set; }

    [JsonPropertyName("_owningbusinessunit_value")]
    public Guid? OwningBusinessUnitId { get; set; }

    [JsonPropertyName("_owningteam_value")]
    public Guid? OwningTeamId { get; set; }

    [JsonPropertyName("_createdby_value")]
    public Guid? CreatedById { get; set; }

    [JsonPropertyName("_createdonbehalfby_value")]
    public Guid? CreatedOnBehalfById { get; set; }

    [JsonPropertyName("_modifiedby_value")]
    public Guid? ModifiedById { get; set; }

    [JsonPropertyName("_modifiedonbehalfby_value")]
    public Guid? ModifiedOnBehalfById { get; set; }

    [JsonPropertyName("_transactioncurrencyid_value")]
    public Guid? TransactionCurrencyId { get; set; }

    [JsonPropertyName("overriddencreatedon")]
    public DateTimeOffset? OverriddenCreatedOn { get; set; }

    [JsonPropertyName("importsequencenumber")]
    public int? ImportSequenceNumber { get; set; }

    [JsonPropertyName("timezoneruleversionnumber")]
    public int? TimeZoneRuleVersionNumber { get; set; }

    [JsonPropertyName("utcconversiontimezonecode")]
    public int? UtcConversionTimeZoneCode { get; set; }
}

/// <summary>
/// Risposta OData contenente una collezione di prodotti Dynamics
/// </summary>
public class DataverseProductsResponse
{
    [JsonPropertyName("@odata.context")]
    public string? ODataContext { get; set; }

    [JsonPropertyName("value")]
    public List<DataverseProductDto> Value { get; set; } = new();

    [JsonPropertyName("@odata.nextLink")]
    public string? NextLink { get; set; }
}

public class DataverseProductNewDto
{
    [JsonPropertyName("nf_productname")]
    public string? ProductName { get; set; }

    [JsonPropertyName("nf_baseprice")]
    public decimal? BasePrice { get; set; }

    [JsonPropertyName("nf_category")]
    public int? Category { get; set; }
}

/// <summary>
/// Enum per le categorie di prodotto
/// </summary>
public enum ProductCategory
{
    Electronics = 124880000,
    Clothing = 124880001,
    Food = 124880002,
    Furniture = 124880003
}

/// <summary>
/// Enum per gli stati del record
/// </summary>
public enum RecordState
{
    Active = 0,
    Inactive = 1
}

/// <summary>
/// Enum per gli status code
/// </summary>
public enum RecordStatus
{
    Active = 1,
    Inactive = 2
}
