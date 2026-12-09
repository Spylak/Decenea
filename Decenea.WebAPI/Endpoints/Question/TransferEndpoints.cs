using Decenea.Application.Features.Question.Transfer;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Question;

namespace Decenea.WebAPI.Endpoints.Question;

public class ImportQuestionsEndpoint : Endpoint<ImportQuestionsRequest, ApiResponseResult<ImportReportDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.QuestionsImport);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
    }

    public override async Task<ApiResponseResult<ImportReportDto>> ExecuteAsync(ImportQuestionsRequest req, CancellationToken ct)
    {
        var tags = (req.Tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var result = await new ImportQuestionsCommand(HttpContext.User.FindFirst("userId")!.Value, req.Format, req.Content, tags, req.DryRun)
            .ExecuteAsync(ct);
        // A report with errors is still a successful request; the report says what to fix.
        return new ApiResponseResult<ImportReportDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}

/// <summary>Downloads the bank as CSV or GIFT. X-Skipped-Questions says how many couldn't be expressed.</summary>
public class ExportQuestionsEndpoint : Endpoint<ExportQuestionsRequest>
{
    public override void Configure()
    {
        Get(RouteConstants.QuestionsExport);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
    }

    public override async Task HandleAsync(ExportQuestionsRequest req, CancellationToken ct)
    {
        var tags = (req.Tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var result = await new ExportQuestionsQuery(HttpContext.User.FindFirst("userId")!.Value, req.Format, tags).ExecuteAsync(ct);
        if (result.IsError)
        {
            await Send.StringAsync(result.FirstError.Description, StatusCodes.Status400BadRequest, cancellation: ct);
            return;
        }

        HttpContext.Response.Headers["X-Skipped-Questions"] = result.Value.Skipped.Count.ToString();
        HttpContext.Response.Headers.ContentDisposition = $"attachment; filename=\"questions.{result.Value.FileExtension}\"";
        await Send.StringAsync(result.Value.Content, contentType: result.Value.ContentType, cancellation: ct);
    }
}
