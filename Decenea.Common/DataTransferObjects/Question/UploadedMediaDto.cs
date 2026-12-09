namespace Decenea.Common.DataTransferObjects.Question;

/// <summary>An uploaded image; reference it in Markdown as ![description](Url).</summary>
public class UploadedMediaDto
{
    public required string Id { get; set; }
    public required string Url { get; set; }
}
