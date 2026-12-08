using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Refit;

namespace Decenea.WebApp.Helpers;

public static class RefitHelper
{
    public static RefitSettings GetSettings()
    {
        var settings = new RefitSettings()
        {
            ContentSerializer = new SystemTextJsonContentSerializer(new JsonSerializerOptions()
            {
                // Refit 18 no longer falls back to reflection-based metadata on its own.
                TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            })
        };

        // Server errors and throttling (429) come back as ProblemDetails that also carry isError/messages,
        // so let them deserialize into ApiResponseResult instead of throwing and crashing the page.
        var defaultFactory = settings.ExceptionFactory;
        settings.ExceptionFactory = async response =>
        {
            var status = (int)response.StatusCode;
            if ((status >= 500 || status == 429) &&
                response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                return null;
            }

            return await defaultFactory(response);
        };

        return settings;
    }
}