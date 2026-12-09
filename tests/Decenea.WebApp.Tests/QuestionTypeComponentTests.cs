using System.Linq.Expressions;
using AngleSharp.Dom;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.WebApp.Abstractions;
using Decenea.WebApp.Components.QuestionTypes;
using Decenea.WebApp.Helpers;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Decenea.WebApp.Tests;

public sealed class QuestionTypeComponentTests : BunitContext
{
    public QuestionTypeComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<IGlobalFunctionService, NoopGlobalFunctionService>();
        Services.AddSingleton(new ApiEndpoint(new Uri("http://api.test/api")));
        Services.AddSingleton<Decenea.Common.Apis.IQuestionApi>(Refit.RestService.ForGenerated<Decenea.Common.Apis.IQuestionApi>(new HttpClient { BaseAddress = new Uri("http://api.test/api") }, RefitHelper.GetSettings()));
        Render<MudPopoverProvider>();
    }

    public static TheoryData<string> Components => new(Cases.Keys);

    private static readonly Dictionary<string, Case> Cases = new[]
    {
        Case.For<DragAndDropQuestion>(c => c.DragAndDropQuestionBaseModel, Model(SampleHelper.GetDragAndDropQuestionSample()), QuestionType.DragAndDrop),
        Case.For<DropdownQuestion>(c => c.DropdownQuestionBaseModel, Model(SampleHelper.GetDropdownQuestionSample()), QuestionType.Dropdown),
        Case.For<FillBlankQuestion>(c => c.FillBlankQuestionBaseModel, Model(SampleHelper.GetFillBlankQuestionSample()), QuestionType.FillBlank),
        Case.For<FillBlankDropdownQuestion>(c => c.FillBlankDropdownQuestionBaseModel, Model(SampleHelper.GetFillBlankDropdownQuestionSample()), QuestionType.FillBlankDropdown),
        Case.For<MultipleChoiceQuestion>(c => c.MultipleChoiceQuestionBaseModel, Model(SampleHelper.GetMultipleChoiceQuestionSample()), QuestionType.MultipleChoice),
        Case.For<MultipleChoiceSingleQuestion>(c => c.MultipleChoiceSingleQuestionBaseModel, Model(SampleHelper.GetMultipleChoiceSingleQuestionSample()), QuestionType.MultipleChoiceSingle),
        Case.For<MultipleYesOrNoQuestion>(c => c.MultipleYesOrNoQuestionBaseModel, Model(SampleHelper.GetMultipleYesOrNoQuestionSample()), QuestionType.MultipleYesOrNo),
        Case.For<OrderingQuestion>(c => c.OrderingQuestionBaseModel, Model(SampleHelper.GetOrderingQuestionSample()), QuestionType.Ordering),
        Case.For<OrderingDnDQuestion>(c => c.OrderingDnDQuestionBaseModel, Model(SampleHelper.GetOrderingDnDQuestionSample()), QuestionType.OrderingDragAndDrop),
        Case.For<ShortAnswerQuestion>(c => c.ShortAnswerQuestionBaseModel, Model(SampleHelper.GetShortAnswerQuestionSample()), QuestionType.ShortAnswer),
        Case.For<LongAnswerQuestion>(c => c.LongAnswerQuestionBaseModel, Model(SampleHelper.GetLongAnswerQuestionSample()), QuestionType.LongAnswer),
    }.ToDictionary(c => c.Name);

    [Theory]
    [MemberData(nameof(Components))]
    public void Renders_the_sample_question_for_takers(string component)
    {
        var cut = Cases[component].Render(this, editMode: false, onSave: _ => { });

        // Fill-in-the-blank types render the text around each "_____" with an input in the gap.
        var visibleText = Cases[component].Model.Description.Split("_____")[0].Trim();
        cut.Markup().ShouldContain(visibleText);
        cut.FindAll("button").Select(b => b.TextContent.Trim()).ShouldNotContain("Save");
    }

    [Theory]
    [MemberData(nameof(Components))]
    public void Save_in_edit_mode_returns_the_question_with_its_type(string component)
    {
        GenericQuestionModel? saved = null;
        var cut = Cases[component].Render(this, editMode: true, onSave: q => saved = q);

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Save").Click();

        saved.ShouldNotBeNull();
        saved.QuestionType.ShouldBe(Cases[component].Type);
        saved.SerializedQuestionContent.ShouldNotBeNullOrWhiteSpace();
    }

    private static GenericQuestionModel Model<TContent>(GenericQuestionModel<TContent> sample) where TContent : QuestionBase =>
        GenericQuestionModel.ConvertToNonGenericModel(sample);

    private sealed record Rendered(Func<string> Markup, Func<string, IReadOnlyList<IElement>> FindAll);

    private sealed record Case(
        string Name,
        GenericQuestionModel Model,
        QuestionType Type,
        Func<BunitContext, bool, Action<GenericQuestionModel>, Rendered> Renderer)
    {
        public Rendered Render(BunitContext ctx, bool editMode, Action<GenericQuestionModel> onSave) =>
            Renderer(ctx, editMode, onSave);

        public static Case For<TComponent>(
            Expression<Func<TComponent, GenericQuestionModel?>> modelParameter,
            GenericQuestionModel model,
            QuestionType type)
            where TComponent : QuestionBaseComponent
        {
            return new Case(typeof(TComponent).Name, model, type, (ctx, editMode, onSave) =>
            {
                var cut = ctx.Render<TComponent>(p => p
                    .Add(modelParameter, model)
                    .Add(c => c.EditMode, editMode)
                    .Add(c => c.SaveCallback, onSave));
                return new Rendered(() => cut.Markup, selector => cut.FindAll(selector));
            });
        }
    }

    private sealed class NoopGlobalFunctionService : IGlobalFunctionService
    {
        public Task ConsoleLogAsync(object obj) => Task.CompletedTask;
        public Task ReloadAsync() => Task.CompletedTask;
        public void Reload() { }
        public HttpClient CreateClient(string subDomain = "") => new();
    }
}
