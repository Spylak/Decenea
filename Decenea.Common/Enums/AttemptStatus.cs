namespace Decenea.Common.Enums;

public enum AttemptStatus
{
    /// <summary>The test was assigned but never opened (no attempt exists).</summary>
    NotStarted = 0,
    InProgress = 1,
    Submitted = 2,
    /// <summary>The time limit passed before the taker submitted; answers saved in time still count.</summary>
    Expired = 3
}
