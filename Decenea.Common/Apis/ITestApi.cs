using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Refit;

namespace Decenea.Common.Apis;

[Headers("Content-Type: application/json")]
public interface ITestApi
{
    [Post(RouteConstants.TestsCreate)]
    Task<ApiResponseResult<TestDto>> Create([Body] CreateTestRequest request);
    [Put(RouteConstants.TestsUpdate)]
    Task<ApiResponseResult<TestDto>> Update([Body] UpdateTestRequest request);
    [Delete(RouteConstants.TestsDelete)]
    Task<ApiResponseResult<object>> Delete([Body] DeleteTestsRequest request);
    [Get(RouteConstants.TestsGet)]
    Task<ApiResponseResult<TestDto>> Get(GetTestRequest request);
    [Get(RouteConstants.TestsGetActive)]
    Task<ApiResponseResult<ActiveTestDto>> Get(GetActiveTestRequest request);
    [Get(RouteConstants.TestsGetMany)]
    Task<ApiResponseResult<List<TestDto>>> Get(GetManyTestsRequest request);
    [Put(RouteConstants.TestsAddQuestions)]
    Task<ApiResponseResult<object>> AddQuestions([Body] AddTestQuestionsRequest request);
    [Put(RouteConstants.TestsRemoveQuestions)]
    Task<ApiResponseResult<object>> RemoveQuestions([Body] RemoveTestQuestionsRequest request);
    [Post(RouteConstants.TestsStartAttempt)]
    Task<ApiResponseResult<ActiveTestDto>> StartAttempt([Body] StartAttemptRequest request);
    [Get(RouteConstants.TestsAssigned)]
    Task<ApiResponseResult<List<AssignedTestDto>>> GetAssigned();
    [Get(RouteConstants.TestsResults)]
    Task<ApiResponseResult<AttemptResultDto>> GetResults(GetResultsRequest request);
    [Get(RouteConstants.TestsGradebook)]
    Task<ApiResponseResult<GradebookDto>> GetGradebook(GetTestRequest request);
    /// <summary>CSV text of the gradebook.</summary>
    [Get(RouteConstants.TestsGradebookExport)]
    Task<string> ExportGradebook(GetTestRequest request);
    [Post(RouteConstants.TestsDuplicate)]
    Task<ApiResponseResult<TestDto>> Duplicate([Body] DuplicateTestRequest request);
    [Get(RouteConstants.TestsPreview)]
    Task<ApiResponseResult<ActiveTestDto>> Preview(GetTestRequest request);
    [Post(RouteConstants.TestsPreviewCheck)]
    Task<ApiResponseResult<PreviewCheckDto>> CheckPreview([Body] CheckPreviewAnswersRequest request);
    [Get(RouteConstants.TestsReviewQueue)]
    Task<ApiResponseResult<List<ReviewItemDto>>> GetReviewQueue(ReviewQueueRequest request);
    [Post(RouteConstants.TestsReview)]
    Task<ApiResponseResult<ReviewItemDto>> Review([Body] ReviewAnswerRequest request);
    [Post(RouteConstants.TestsSubmit)]
    Task<ApiResponseResult<TestAttemptDto>> Submit([Body] SubmitTestRequest request);
    [Post(RouteConstants.AnswersUpsert)]
    Task<ApiResponseResult<List<TestAnswerDto>>> UpsertTestAnswers([Body] UpsertAnswersRequest request);
}