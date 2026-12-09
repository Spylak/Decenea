using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.WebApp.Helpers;
using Microsoft.AspNetCore.Components;

namespace Decenea.WebApp.Components.QuestionTypes;

public partial class ShortAnswerQuestion
{
    [Parameter] public GenericQuestionModel? ShortAnswerQuestionBaseModel { get; set; }
    [Parameter] public EventCallback<GenericQuestionModel> ShortAnswerQuestionBaseModelChanged { get; set; }

    private GenericQuestionModel<ShortAnswer> Model { get; set; } = Initialize();

    protected override void OnParametersSet()
    {
        Model = GenericQuestionModel.ConvertToGenericModel<ShortAnswer>(ShortAnswerQuestionBaseModel ?? Initialize());
    }

    private static GenericQuestionModel<ShortAnswer> Initialize() =>
        new(new ShortAnswer()) { QuestionType = QuestionType.ShortAnswer };

    private void Change(Action<ShortAnswer> change)
    {
        change(Model.QuestionContent);
        Notify();
    }

    private void Notify() =>
        ShortAnswerQuestionBaseModelChanged.InvokeAsync(GenericQuestionModel.ConvertToNonGenericModel(Model));

    private void CreateSample()
    {
        Model = SampleHelper.GetShortAnswerQuestionSample();
        Notify();
    }
}
