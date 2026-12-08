using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #20: content is validated against its type and stored as jsonb.</summary>
[Collection(ApiCollection.Name)]
public sealed class ContentValidationTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Creating_a_test_with_malformed_content_is_a_validation_error()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var created = await author.Tests.Create(new CreateTestRequest
        {
            Title = "Broken",
            Description = "d",
            MinutesToComplete = 10,
            Questions = [new QuestionDto { Title = "Q", Description = "Q", QuestionType = QuestionType.Ordering, SerializedQuestionContent = "not json" }]
        });

        created.IsError.ShouldBeTrue();
        created.Messages.Keys.ShouldContain("Questions[0].Content");
    }

    [Fact]
    public async Task An_answer_with_the_wrong_shape_is_a_validation_error()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        var questionId = active.Data!.Questions.First().Id!;

        var submitted = await scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = questionId, SerializedQuestionContent = "[1, 2, 3]" }]
        });

        submitted.IsError.ShouldBeTrue();
        submitted.Messages.Keys.ShouldContain($"Answers[{questionId}].Content");
    }

    [Theory]
    [InlineData("Questions", "SerializedUnAnsweredContent")]
    [InlineData("QuestionAnswers", "SerializedAnsweredContent")]
    [InlineData("TestAnswers", "SerializedQuestionContent")]
    public async Task Content_columns_are_jsonb(string table, string column)
    {
        var type = await factory.QueryAsync(db => db.Database
            .SqlQuery<string>($"SELECT data_type AS \"Value\" FROM information_schema.columns WHERE table_name = {table} AND column_name = {column}")
            .SingleAsync());

        type.ShouldBe("jsonb");
    }
}
