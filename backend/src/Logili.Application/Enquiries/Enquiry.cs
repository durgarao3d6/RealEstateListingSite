namespace Logili.Application.Enquiries;
public sealed record Enquiry(Guid Scope, Guid Key, int HomeId, string Buyer, string Contact, string? ShareRef);
