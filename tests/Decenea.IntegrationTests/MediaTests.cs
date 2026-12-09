using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Decenea.Common.Common;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #34: images for question text, stored in blob storage (Azurite).</summary>
[Collection(ApiCollection.Name)]
public sealed class MediaTests(DeceneaApiFactory factory)
{
    // A 1x1 transparent PNG.
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private static async Task<HttpResponseMessage> UploadAsync(ApiSession session, byte[] bytes, string fileName, string contentType)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await session.Http.PostAsync("api/media", form, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Uploaded_images_are_served_to_anyone_with_the_link()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var response = await UploadAsync(author, Png, "dot.png", "image/png");
        var uploaded = (await response.Content.ReadFromJsonAsync<ApiResponseResult<UploadedMediaDto>>(ApiSession.JsonOptions, TestContext.Current.CancellationToken))!;

        uploaded.IsError.ShouldBeFalse(string.Join(", ", uploaded.Messages.Values));
        uploaded.Data!.Url.ShouldBe($"/api/media/{uploaded.Data.Id}");

        var anonymous = factory.CreateClient();
        var image = await anonymous.GetAsync(uploaded.Data.Url, TestContext.Current.CancellationToken);
        image.StatusCode.ShouldBe(HttpStatusCode.OK);
        image.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        (await image.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)).ShouldBe(Png);
        image.Headers.CacheControl!.Public.ShouldBeTrue();
    }

    [Fact]
    public async Task Files_that_are_not_images_are_refused_whatever_they_claim()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var response = await UploadAsync(author, "<script>alert(1)</script>"u8.ToArray(), "evil.png", "image/png");
        var result = (await response.Content.ReadFromJsonAsync<ApiResponseResult<UploadedMediaDto>>(ApiSession.JsonOptions, TestContext.Current.CancellationToken))!;

        result.IsError.ShouldBeTrue();
        result.Messages.Keys.ShouldContain("Media.Type");
    }

    [Fact]
    public async Task Unknown_images_are_not_found_and_guests_cannot_upload()
    {
        var guest = await ApiSession.CreateAsync(factory);

        (await factory.CreateClient().GetAsync($"/api/media/{Ulid.NewUlid().ToString().ToLowerInvariant()}", TestContext.Current.CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await UploadAsync(guest, Png, "dot.png", "image/png")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
