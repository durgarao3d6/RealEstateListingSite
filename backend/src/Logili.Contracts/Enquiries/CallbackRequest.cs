using System.ComponentModel.DataAnnotations;

namespace Logili.Contracts.Enquiries;
public sealed record CallbackRequest([Required, StringLength(2048)] string Scope, Guid Key, [Range(1, int.MaxValue)] int HomeId, [Required, StringLength(80, MinimumLength = 2)] string Buyer, [Required, StringLength(150), RegularExpression(@"^(?:\+?[0-9]{9,15}|[^\s@]+@[^\s@]+\.[^\s@]+)$")] string Contact, bool Permission, [RegularExpression("^[A-F0-9]{64}$")] string? ShareRef);
