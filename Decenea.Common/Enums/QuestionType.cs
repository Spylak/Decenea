namespace Decenea.Common.Enums;

public enum QuestionType
{
    DragAndDrop,
    Dropdown,
    FillBlank,
    FillBlankDropdown,
    MultipleChoice,
    MultipleChoiceSingle,
    MultipleYesOrNo,
    OrderingDragAndDrop,
    Ordering,

    /// <summary>A typed answer; auto-graded when it matches an accepted answer, otherwise reviewed.</summary>
    ShortAnswer,

    /// <summary>An essay; always reviewed by the author.</summary>
    LongAnswer
}