using System.ComponentModel.DataAnnotations;

namespace Logili.Contracts.Catalog;
public sealed class SearchRequest
{
    [StringLength(40)]
    public string? City { get; init; }

    [StringLength(60)]
    public string? Locality { get; init; }

    [StringLength(20)]
    public string? Kind { get; init; }

    [Range(1, 12)]
    public int? Beds { get; init; }

    [Range(typeof(long), "1", "100000000000")]
    public long? Max { get; init; }

    [Range(0, 100000)]
    public int Page { get; init; }
}
