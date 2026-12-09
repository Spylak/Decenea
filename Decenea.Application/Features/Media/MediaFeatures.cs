using Decenea.Application.Abstractions.Media;
using FastEndpoints;

namespace Decenea.Application.Features.Media;

public sealed record UploadedMedia(string Id, string Url);

public record UploadImageCommand(string UserId, Stream Content, long Length) : ICommand<ErrorOr<UploadedMedia>>;

/// <summary>
/// Stores an image for use in question text. The type is taken from the file's own bytes, not the name or
/// declared type, and only common web image formats are accepted.
/// </summary>
public class UploadImageCommandHandler(IMediaStorage storage) : ICommandHandler<UploadImageCommand, ErrorOr<UploadedMedia>>
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<ErrorOr<UploadedMedia>> ExecuteAsync(UploadImageCommand command, CancellationToken ct)
    {
        if (!storage.IsConfigured)
            return Error.Failure("Media.NotConfigured", "Image uploads aren't configured on this server.");
        if (command.Length is 0 or > MaxBytes)
            return Error.Validation("Media.Size", "Images must be between 1 byte and 5 MB.");

        using var buffer = new MemoryStream();
        await command.Content.CopyToAsync(buffer, ct);
        var contentType = ImageSniffer.ContentType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (contentType is null)
            return Error.Validation("Media.Type", "Only PNG, JPEG, GIF and WebP images can be uploaded.");

        var id = Ulid.NewUlid().ToString().ToLowerInvariant();
        buffer.Position = 0;
        await storage.SaveAsync(id, buffer, contentType, ct);
        return new UploadedMedia(id, $"/api/media/{id}");
    }
}

public static class ImageSniffer
{
    /// <summary>The image type from its leading bytes, or null for anything else.</summary>
    public static string? ContentType(ReadOnlySpan<byte> header) => header switch
    {
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
        [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
        [0x47, 0x49, 0x46, 0x38, ..] => "image/gif",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
        _ => null
    };
}
