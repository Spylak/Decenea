using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.WebApp.Helpers;
using Microsoft.AspNetCore.Components;

namespace Decenea.WebApp.Components.QuestionTypes;

public partial class LongAnswerQuestion
{
    [Parameter] public GenericQuestionModel? LongAnswerQuestionBaseModel { get; set; }
    [Parameter] public EventCallback<GenericQuestionModel> LongAnswerQuestionBaseModelChanged { get; set; }

    private GenericQuestionModel<LongAnswer> Model { get; set; } = Initialize();

    protected override void OnParametersSet()
    {
        Model = GenericQuestionModel.ConvertToGenericModel<LongAnswer>(LongAnswerQuestionBaseModel ?? Initialize());
    }

    private static GenericQuestionModel<LongAnswer> Initialize() =>
        new(new LongAnswer()) { QuestionType = QuestionType.LongAnswer };

    private void Change(Action<LongAnswer> change)
    {
        change(Model.QuestionContent);
        Notify();
    }

    private void Notify() =>
        LongAnswerQuestionBaseModelChanged.InvokeAsync(GenericQuestionModel.ConvertToNonGenericModel(Model));

    private void CreateSample()
    {
        Model = SampleHelper.GetLongAnswerQuestionSample();
        Notify();
    }
}
