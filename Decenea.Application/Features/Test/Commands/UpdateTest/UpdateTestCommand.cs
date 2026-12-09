using Decenea.Common.Enums;
using Decenea.Application.Abstractions.Messaging;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Commands.UpdateTest;

public class UpdateTestCommand : UpdateCommand, ICommand<ErrorOr<TestDto>>
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public int? MinutesToComplete { get; set; }
    public ResultsVisibility ResultsVisibility { get; set; }
    public DateTime? ResultsReleaseAt { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public List<Decenea.Common.DataTransferObjects.Test.QuestionPoolDto> Pools { get; set; } = [];
    public required string UserId { get; set; }
    public required string UserEmail { get; set; }
    public List<QuestionDto>? Questions { get; set; }
}