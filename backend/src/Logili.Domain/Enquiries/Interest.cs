namespace Logili.Domain.Enquiries;
public sealed record Interest(string Grade, string Reason)
{
    public static Interest Assess(int? views, int seconds) => views switch
    {
        null => new("Unknown", "No shared activity available"),
        >= 2 => new("High", $"{views} views of requested home"),
        _ when seconds >= 120 => new("High", $"{seconds} active seconds on requested home"),
        _ => new("Standard", $"{views} views · {seconds} active seconds")};
}
