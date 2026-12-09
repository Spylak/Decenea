using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Decenea.Application.Abstractions.Media;

namespace Decenea.Infrastructure.Media;

/// <summary>Images in a private blob container; the API streams them to clients.</summary>
internal sealed class BlobMediaStorage(BlobServiceClient service) : IMediaStorage
{
    public const string ContainerName = "media";
    private BlobContainerClient? _container;

    public bool IsConfigured => true;

    private async Task<BlobContainerClient> ContainerAsync(CancellationToken ct)
    {
        if (_container is not null)
            return _container;

        var container = service.GetBlobContainerClient(ContainerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);
        return _container = container;
    }

    public async Task SaveAsync(string id, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var container = await ContainerAsync(cancellationToken);
        await container.GetBlobClient(id).UploadAsync(content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } }, cancellationToken);
    }

    public async Task<StoredMedia?> OpenAsync(string id, CancellationToken cancellationToken)
    {
        var container = await ContainerAsync(cancellationToken);
        try
        {
            var download = await container.GetBlobClient(id).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return new StoredMedia(download.Value.Content, download.Value.Details.ContentType);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}

/// <summary>Used when no blob storage is configured: uploads are refused, nothing is found.</summary>
internal sealed class UnconfiguredMediaStorage : IMediaStorage
{
    public bool IsConfigured => false;
    public Task SaveAsync(string id, Stream content, string contentType, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Media storage isn't configured.");
    public Task<StoredMedia?> OpenAsync(string id, CancellationToken cancellationToken) => Task.FromResult<StoredMedia?>(null);
}
