namespace Logili.Application.Staff;
public sealed record InboxRow(Guid Id, string Buyer, string Contact, bool Permission, int HomeId, string Title, string City, string Locality, DateTime Created, string Stage, string Note, string? ShareRef);
