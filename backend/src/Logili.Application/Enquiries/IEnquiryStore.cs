namespace Logili.Application.Enquiries;
public interface IEnquiryStore
{
    Task<Guid?> Save(Enquiry command, string digest, CancellationToken ct);
}
