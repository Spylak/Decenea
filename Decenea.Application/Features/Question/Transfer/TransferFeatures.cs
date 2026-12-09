using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Domain.Aggregates.QuestionAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Question.Transfer;

public record ImportQuestionsCommand(string UserId, string Format, string Content, IReadOnlyCollection<string> Tags, bool DryRun)
    : ICommand<ErrorOr<ImportReportDto>>;

/// <summary>Imports questions into the author's bank, all or nothing.</summary>
public class ImportQuestionsCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<ImportQuestionsCommand, ErrorOr<ImportReportDto>>
{
    public const int MaxContentLength = 2_000_000;
    public const int MaxQuestions = 1000;

    public async Task<ErrorOr<ImportReportDto>> ExecuteAsync(ImportQuestionsCommand command, CancellationToken ct)
    {
        if (command.Content.Length > MaxContentLength)
            return Error.Validation("Import.TooLarge", "The file is larger than 2 MB.");

        var (questions, errors) = command.Format.Trim().ToLowerInvariant() switch
        {
            "csv" => QuestionTransfer.ReadCsv(command.Content),
            "gift" => QuestionTransfer.ReadGift(command.Content, []),
            _ => ([], [new TransferError(0, "Format must be 'csv' or 'gift'.")])
        };
        if (questions.Count > MaxQuestions)
            errors.Add(new TransferError(0, $"At most {MaxQuestions} questions can be imported at once."));

        var report = new ImportReportDto
        {
            DryRun = command.DryRun,
            Valid = questions.Count,
            Errors = errors.Select(e => new ImportErrorDto { Line = e.Line, Message = e.Message }).ToList()
        };
        if (errors.Count > 0 || command.DryRun || questions.Count == 0)
            return report;

        var created = questions.Select(q =>
        {
            var question = Domain.Aggregates.QuestionAggregate.Question.Create(q.Text, q.Title, command.UserId, q.Type,
                QuestionContent.Serialize(q.Content));
            question.SetTags(q.Tags.Concat(command.Tags));
            return question;
        }).ToList();

        await dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>().AddRangeAsync(created, ct);
        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        if (saved.IsError)
            return saved.Errors;

        report.Imported = created.Count;
        report.QuestionIds = created.Select(q => q.Id).ToList();
        return report;
    }
}

public sealed record ExportedQuestions(string Content, string ContentType, string FileExtension, IReadOnlyList<string> Skipped);

public record ExportQuestionsQuery(string UserId, string Format, IReadOnlyCollection<string> Tags) : ICommand<ErrorOr<ExportedQuestions>>;

/// <summary>Exports the author's current questions; ones the format can't express are listed as skipped.</summary>
public class ExportQuestionsQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<ExportQuestionsQuery, ErrorOr<ExportedQuestions>>
{
    public async Task<ErrorOr<ExportedQuestions>> ExecuteAsync(ExportQuestionsQuery query, CancellationToken ct)
    {
        var format = query.Format.Trim().ToLowerInvariant();
        if (format is not ("csv" or "gift"))
            return Error.Validation("Export.Format", "Format must be 'csv' or 'gift'.");

        var tags = Domain.Aggregates.QuestionAggregate.Question.NormalizeTags(query.Tags);
        var questions = dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>()
            .AsNoTracking()
            .Include(q => q.Versions.OrderByDescending(v => v.Number).Take(1))
            .Where(q => q.UserId == query.UserId && q.ArchivedAt == null);
        foreach (var tag in tags)
            questions = questions.Where(q => q.Tags.Contains(tag));

        var list = await questions.OrderBy(q => q.Title).AsSplitQuery().ToListAsync(ct);
        var skipped = new List<string>();
        return format == "csv"
            ? new ExportedQuestions(QuestionTransfer.WriteCsv(list, skipped), "text/csv; charset=utf-8", "csv", skipped)
            : new ExportedQuestions(QuestionTransfer.WriteGift(list, skipped), "text/plain; charset=utf-8", "gift.txt", skipped);
    }
}
