using Decenea.Application.Abstractions.Media;
using Decenea.Application.Features.Media;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;

namespace Decenea.WebAPI.Endpoints.Media;

public class UploadImageRequest
{
    public IFormFile? File { get; set; }
}

/// <summary>Uploads an image for question text (multipart field "file").</summary>
public class UploadImageEndpoint : Endpoint<UploadImageRequest, ApiResponseResult<UploadedMediaDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.Media);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
        AllowFileUploads();
    }

    public override async Task<ApiResponseResult<UploadedMediaDto>> ExecuteAsync(UploadImageRequest req, CancellationToken ct)
    {
        if (req.File is null)
            return new ApiResponseResult<UploadedMediaDto>(null, true, "Choose an image to upload.");

        await using var stream = req.File.OpenReadStream();
        var result = await new UploadImageCommand(HttpContext.User.FindFirst("userId")!.Value, stream, req.File.Length).ExecuteAsync(ct);
        return new ApiResponseResult<UploadedMediaDto>(
            result.IsError ? null : new UploadedMediaDto { Id = result.Value.Id, Url = result.Value.Url },
            result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}

/// <summary>
/// Serves an image. Anonymous, because &lt;img&gt; tags can't send a bearer token; ids are unguessable ULIDs.
/// </summary>
public class GetImageEndpoint(IMediaStorage storage) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get(RouteConstants.Media + "/{id}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<string>("id") ?? string.Empty;
        var media = id.Length == 26 && id.All(char.IsLetterOrDigit) ? await storage.OpenAsync(id, ct) : null;
        if (media is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        HttpContext.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        HttpContext.Response.Headers.XContentTypeOptions = "nosniff";
        await Send.StreamAsync(media.Content, contentType: media.ContentType, cancellation: ct);
    }
}
