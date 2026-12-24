namespace Gate.IO.Api.StockOptions;

/// <summary>Gate business envelope. Success requires an empty label and usable data.</summary>
public record GateStockOptionResponse<T> where T : class
{
    /// <summary>Empty on success.</summary>
    [JsonProperty("label", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Label { get; set; }

    /// <summary>Gate business error message.</summary>
    [JsonProperty("message", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Message { get; set; }

    /// <summary>Operation-specific payload.</summary>
    [JsonProperty("data", Required = Required.AllowNull)]
    public T Data { get; set; }

    /// <summary>Server timestamp in Unix milliseconds.</summary>
    [JsonProperty("timestamp", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long Timestamp { get; set; }
}

/// <summary>Unpaginated option results.</summary>
public record GateStockOptionList<T>
{
    /// <summary>Returned items. Empty means no matching entries.</summary>
    [JsonProperty("list", Required = Required.Always)]
    public List<T> List { get; set; }
}

/// <summary>Option contracts or order history page. Gate does not return the page index.</summary>
public record GateStockOptionPage<T> : GateStockOptionList<T>
{
    /// <summary>Number of matching records.</summary>
    [JsonProperty("total", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public long? Total { get; set; }

    /// <summary>Number of matching pages.</summary>
    [JsonProperty("total_page", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public int? TotalPages { get; set; }
}
