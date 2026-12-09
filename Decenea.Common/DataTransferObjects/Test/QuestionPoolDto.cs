namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>Draw <see cref="DrawCount"/> random questions tagged <see cref="Tag"/> from the author's bank into each attempt.</summary>
public class QuestionPoolDto
{
    public required string Tag { get; set; }
    public int DrawCount { get; set; } = 1;
    public double? Weight { get; set; }
}
