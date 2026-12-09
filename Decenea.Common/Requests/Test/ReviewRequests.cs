namespace Decenea.Common.Requests.Test;

public class ReviewQueueRequest
{
    /// <summary>Only this test; all of the author's tests when omitted.</summary>
    public string? TestId { get; set; }
}

public class ReviewAnswerRequest
{
    public required string AnswerId { get; set; }
    public double Score { get; set; }
    public string? Comment { get; set; }
}
