using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.UnitTests;

public sealed class QuestionContentTests
{
    public static TheoryData<QuestionType> AllTypes => new(Enum.GetValues<QuestionType>());

    private static QuestionBase Sample(QuestionType type) => type switch
    {
        QuestionType.DragAndDrop => new DragAndDrop
        {
            Choices = [new DragAndDrop.DropItem { Name = "Cat", Selector = "1" }],
            DropZones = new Dictionary<int, string> { [0] = "Choices", [1] = "Mammals" }
        },
        QuestionType.Dropdown => new Dropdown
        {
            SubQuestions = [new Dropdown.SubQuestion { Text = "Q", Choices = [new Dropdown.Choice { Text = "A", Checked = true }] }]
        },
        QuestionType.FillBlank => new FillBlank { Options = [new FillBlank.SpaceOption { SpaceNo = 0, Text = "2026" }] },
        QuestionType.FillBlankDropdown => new FillBlankDropdown
        {
            Options = [new FillBlankDropdown.SpaceOption { SpaceNo = 0, Choices = [new FillBlankDropdown.Choice { Text = "Year", Checked = true }] }]
        },
        QuestionType.MultipleChoice => new MultipleChoice
        {
            SubQuestions = [new MultipleChoice.SubQuestion { Text = "Q", Choices = [new MultipleChoice.Choice { Text = "A", Checked = true }] }]
        },
        QuestionType.MultipleChoiceSingle => new MultipleChoiceSingle
        {
            SubQuestions = [new MultipleChoiceSingle.SubQuestion { Text = "Q", Choices = ["A", "B"], Picked = "A" }]
        },
        QuestionType.MultipleYesOrNo => new MultipleYesOrNo { SubQuestions = [new MultipleYesOrNo.SubQuestion { Text = "Q", Checked = true }] },
        QuestionType.OrderingDragAndDrop => new OrderingDragAndDrop
        {
            Choices = [new OrderingDragAndDrop.DropItem(1) { Name = "First", Selector = "1" }]
        },
        QuestionType.Ordering => new Ordering { Choices = [new Ordering.Choice { Text = "First", Order = 0 }] },
        QuestionType.ShortAnswer => new ShortAnswer { AcceptedAnswers = ["Paris"], Rubric = "City" },
        QuestionType.LongAnswer => new LongAnswer { Rubric = "Structure", MaxWords = 200 },
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    [Theory]
    [MemberData(nameof(AllTypes))]
    public void Every_type_round_trips(QuestionType type)
    {
        var json = QuestionContent.Serialize(Sample(type));

        var parsed = QuestionContent.Parse(type, json);

        parsed.IsError.ShouldBeFalse();
        parsed.Value.ShouldBeOfType(QuestionContent.ModelType(type));
        parsed.Value.QuestionType.ShouldBe(type);
        QuestionContent.Serialize(parsed.Value).ShouldBe(json);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    [InlineData("{\"SubQuestions\": 5}")]
    public void Malformed_content_is_a_validation_error(string json)
    {
        var parsed = QuestionContent.Parse(QuestionType.MultipleChoiceSingle, json);

        parsed.IsError.ShouldBeTrue();
        parsed.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
        parsed.FirstError.Code.ShouldBe("Question.InvalidContent");
    }

    [Fact]
    public void Unknown_types_are_rejected()
    {
        QuestionContent.Parse((QuestionType)999, "{}").FirstError.Code.ShouldBe("Question.UnknownType");
    }

    [Fact]
    public void Typed_parse_returns_the_model()
    {
        var json = QuestionContent.Serialize(Sample(QuestionType.Ordering));

        QuestionContent.Parse<Ordering>(json).Value.Choices.ShouldHaveSingleItem().Text.ShouldBe("First");
    }
}
