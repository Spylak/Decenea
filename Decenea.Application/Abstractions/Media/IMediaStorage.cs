namespace Decenea.Application.Abstractions.Media;

public sealed record StoredMedia(Stream Content, string ContentType);

/// <summary>Stores uploaded images (Azure Blob Storage; Azurite locally).</summary>
public interface IMediaStorage
{
    bool IsConfigured { get; }
    Task SaveAsync(string id, Stream content, string contentType, CancellationToken cancellationToken);
    Task<StoredMedia?> OpenAsync(string id, CancellationToken cancellationToken);
}
