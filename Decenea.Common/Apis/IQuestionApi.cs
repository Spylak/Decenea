using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Requests.Question;
using Refit;

namespace Decenea.Common.Apis;

[Headers("Content-Type: application/json")]
public interface IQuestionApi
{
    [Post(RouteConstants.QuestionsCreate)]
    Task<ApiResponseResult<List<QuestionDto>>> Create([Body] CreateQuestionsRequest request);
    // [Put(RouteConstants.QuestionsUpdate)]
    // Task<ApiResponseResult<QuestionDto>> Update([Body] UpdateTestRequest request);
    [Delete(RouteConstants.QuestionsDelete)]
    Task<ApiResponseResult<object>> Delete([Body] DeleteQuestionsRequest request);
    [Get(RouteConstants.QuestionsGet)]
    Task<ApiResponseResult<QuestionDto>> Get(GetQuestionRequest request);
    [Multipart]
    [Post(RouteConstants.Media)]
    Task<ApiResponseResult<UploadedMediaDto>> UploadImage([AliasAs("file")] StreamPart file);
    [Post(RouteConstants.QuestionsImport)]
    Task<ApiResponseResult<ImportReportDto>> Import([Body] ImportQuestionsRequest request);
    /// <summary>The exported file's text.</summary>
    [Get(RouteConstants.QuestionsExport)]
    Task<string> Export(ExportQuestionsRequest request);
    [Get(RouteConstants.QuestionsBank)]
    Task<ApiResponseResult<QuestionBankDto>> Search(QuestionBankRequest request);
    [Put(RouteConstants.QuestionsTags)]
    Task<ApiResponseResult<QuestionDto>> SetTags([Body] SetQuestionTagsRequest request);
    [Get(RouteConstants.QuestionsVersions)]
    Task<ApiResponseResult<List<QuestionVersionDto>>> Versions(GetQuestionRequest request);
    [Get(RouteConstants.QuestionsGetMany)]
    Task<ApiResponseResult<List<QuestionDto>>> Get(GetManyQuestionsRequest request);
}