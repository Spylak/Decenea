namespace Decenea.Common.Requests.Test;

public class GetResultsRequest
{
    public required string Id { get; set; }

    /// <summary>Which attempt; the latest when omitted.</summary>
    public int? Attempt { get; set; }
}
