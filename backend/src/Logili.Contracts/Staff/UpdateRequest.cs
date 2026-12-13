using System.ComponentModel.DataAnnotations;

namespace Logili.Contracts.Staff;
public sealed record UpdateRequest(string Stage, [StringLength(1000)] string? Note);
