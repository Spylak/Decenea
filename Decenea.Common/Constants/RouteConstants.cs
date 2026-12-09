namespace Decenea.Common.Constants;

public static class RouteConstants
{
    public const string TestsCreate = "/tests/create";
    public const string TestsUpdate = "/tests/update";
    public const string TestsDelete = "/tests/delete";
    public const string TestsGet = "/tests/get";
    public const string TestsGetActive = "/tests/get-active";
    public const string TestsSubmit = "/tests/submit";
    public const string TestsReviewQueue = "/tests/review-queue";
    public const string TestsReview = "/tests/review";
    public const string TestsDuplicate = "/tests/duplicate";
    public const string TestsPreview = "/tests/preview";
    public const string TestsPreviewCheck = "/tests/preview/check";
    public const string TestsStartAttempt = "/tests/start-attempt";
    public const string TestsAssigned = "/tests/assigned";
    public const string TestsResults = "/tests/results";
    public const string TestsGradebook = "/tests/gradebook";
    public const string TestsGradebookExport = "/tests/gradebook/export";
    public const string TestsGetMany = "/tests/get-many";
    public const string TestsAddQuestions = "/tests/add-questions";
    public const string TestsRemoveQuestions = "/tests/remove-questions";

    public const string UsersLogin = "/auth/login";
    public const string UsersLogout = "/auth/logout";
    public const string UsersRegenerateAuthTokens = "/auth/regenerate-auth-tokens";

    public const string UsersGet = "/users/get";
    public const string UsersGetMany = "/users/get-many";
    public const string UsersRegister = "/users/register";
    public const string UsersMe = "/users/me";
    public const string UsersChangePassword = "/users/change-password";
    public const string UsersChangeRole = "/users/change-role";
    public const string UsersVerifyEmail = "/auth/verify-email";
    public const string UsersResendVerification = "/auth/resend-verification";
    public const string UsersForgotPassword = "/auth/forgot-password";
    public const string UsersResetPassword = "/auth/reset-password";

    public const string GroupsCreate = "/groups/create";
    public const string GroupsGet = "/groups/get";
    public const string GroupsDelete = "/groups/delete";
    public const string GroupsUpdate = "/groups/update";
    public const string GroupsGetMany = "/groups/get-many";
    public const string GroupsAddGroupMembers = "/groups/add-group-members";
    public const string GroupsUpdateGroupMember = "/groups/update-group-member";
    public const string GroupsRemoveGroupMembers = "/groups/remove-group-members";
    public const string GroupsSyncTests = "/groups/sync-tests";
    public const string GroupsUpdateTestAssignment = "/groups/update-test-assignment";

    public const string AnswersUpsert = "/answers/upsert";

    public const string QuestionsCreate = "/questions/create";
    public const string QuestionsUpdate = "/questions/update";
    public const string QuestionsDelete = "/questions/delete";
    public const string QuestionsGet = "/questions/get";
    public const string QuestionsGetMany = "/questions/get-many";
    public const string QuestionsBank = "/questions/bank";
    public const string Media = "/media";
    public const string QuestionsImport = "/questions/import";
    public const string QuestionsExport = "/questions/export";
    public const string QuestionsTags = "/questions/tags";
    public const string QuestionsVersions = "/questions/versions";
}