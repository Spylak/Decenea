using Decenea.Common.Enums;
using Decenea.Common.Requests.Question;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #33: importing and exporting questions.</summary>
[Collection(ApiCollection.Name)]
public sealed class QuestionTransferTests(DeceneaApiFactory factory)
{
    private const string Csv = "Type,Title,Question,Choices,Correct,Tags\nsingle,Planets,Largest planet?,Earth|Jupiter,Jupiter,space\nshort,,Capital of France?,,Paris,\n";

    [Fact]
    public async Task Csv_import_adds_questions_to_the_bank()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var dryRun = (await author.Questions.Import(new ImportQuestionsRequest { Format = "csv", Content = Csv, DryRun = true })).Data!;
        (dryRun.Valid, dryRun.Imported).ShouldBe((2, 0));
        (await author.Questions.Search(new QuestionBankRequest())).Data!.Total.ShouldBe(0);

        var report = (await author.Questions.Import(new ImportQuestionsRequest { Format = "csv", Content = Csv, Tags = "imported" })).Data!;

        report.Imported.ShouldBe(2);
        var bank = (await author.Questions.Search(new QuestionBankRequest { Tags = "imported" })).Data!;
        bank.Items.Select(q => q.Title).ShouldBe(["Capital of France?", "Planets"], ignoreOrder: true);
        bank.Items.Single(q => q.Title == "Planets").Tags.ShouldBe(["space", "imported"]);
    }

    [Fact]
    public async Task Any_invalid_row_means_nothing_is_imported()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var report = (await author.Questions.Import(new ImportQuestionsRequest { Format = "csv", Content = Csv + "single,,Bad,A|B,C,\n" })).Data!;

        report.Imported.ShouldBe(0);
        report.Errors.ShouldHaveSingleItem().Line.ShouldBe(4);
        (await author.Questions.Search(new QuestionBankRequest())).Data!.Total.ShouldBe(0);
    }

    [Theory]
    [InlineData("csv", "text/csv")]
    [InlineData("gift", "text/plain")]
    public async Task Exports_can_be_imported_by_another_author(string format, string mediaType)
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);
        var colleague = await ApiSession.CreateAsync(factory, UserRole.Member);
        await author.Questions.Import(new ImportQuestionsRequest { Format = "csv", Content = Csv });

        var response = await author.Http.GetAsync($"api/questions/export?Format={format}", TestContext.Current.CancellationToken);
        var exported = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.Content.Headers.ContentType!.MediaType.ShouldBe(mediaType);
        response.Headers.GetValues("X-Skipped-Questions").ShouldBe(["0"]);
        var imported = (await colleague.Questions.Import(new ImportQuestionsRequest { Format = format, Content = exported })).Data!;
        imported.Errors.ShouldBeEmpty();
        imported.Imported.ShouldBe(2);
    }
}
