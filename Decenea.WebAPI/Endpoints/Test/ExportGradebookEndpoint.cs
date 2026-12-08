using Decenea.Application.Features.Test.Results;
using Decenea.Common.Constants;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

/// <summary>Downloads the gradebook as CSV.</summary>
public class ExportGradebookEndpoint : Endpoint<GetTestRequest>
{
    public override void Configure()
    {
        Get(RouteConstants.TestsGradebookExport);
        Roles(nameof(UserRole.SuperAdmin), nameof(UserRole.Admin), nameof(UserRole.Member));
    }

    public override async Task HandleAsync(GetTestRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        var result = userId is null ? default : await new GetGradebookQuery { TestId = req.Id, UserId = userId }.ExecuteAsync(ct);
        if (userId is null || result.IsError)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var fileName = $"gradebook-{req.Id}.csv";
        HttpContext.Response.Headers.ContentDisposition = $"attachment; filename=\"{fileName}\"";
        await Send.StringAsync(GradebookCsv.Write(result.Value), contentType: "text/csv; charset=utf-8", cancellation: ct);
    }
}
