using Decenea.Common.Enums;
using Decenea.Common.Apis;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.WebApp.Abstractions;
using Decenea.WebApp.Constants;
using Decenea.WebApp.Database;
using Decenea.WebApp.Mappers;
using Decenea.WebApp.State;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Decenea.WebApp.Pages.Authorized;

public partial class OnGoingTestPage
{
    [Inject] private TestContainer TestContainer { get; set; }
    [Inject] private IndexedDb IndexedDb { get; set; }
    [Inject] private IGlobalFunctionService GlobalFunctionService { get; set; }
    [Inject] private ITestApi TestApi { get; set; }
    [Inject] private ISnackbar Snackbar { get; set; }
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Parameter] public string? TestId { get; set; }
    private MudDialog MudDialog { get; set; }
    private int ActiveQuestionIndex = 0;
    private bool IsServerConnected = true;
    private bool SubmittedTest = false;
    private readonly Dictionary<int, GenericQuestionModel> _genericQuestionModels = new();
    private bool TimeIsUp => TestContainer.OngoingTest?.SecondsRemaining == 0 && !SubmittedTest;

    private async Task StartTest()
    {
        if (TestContainer.OngoingTest is not null)
        {
            TestContainer.OngoingTest.StartingTime = DateTime.UtcNow;
        }

        await IndexedDb.OngoingTest.AddAsync(TestContainer.OngoingTest);
        StateHasChanged();
    }

    private async Task UpdateTestToIdb()
    {
        TestContainer.OngoingTest!.GenericQuestionModels = TestContainer.OngoingTest.GenericQuestionModels.OrderBy(i => i.Order).ToList();
        await IndexedDb.OngoingTest.UpdateAsync(TestContainer.OngoingTest);
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);

        if (TestId is not null)
        {
            var testApiResponseResult =
                await TestApi.Get(new GetActiveTestRequest() { Id = TestId });

            TestContainer.OngoingTest = testApiResponseResult.Data?.ToTestModel();
        }

        // The server owns the clock: keep its times even when resuming from the local copy.
        var serverTimes = TestContainer.OngoingTest is { } loaded
            ? (loaded.StartingTime, loaded.EndTime, loaded.SecondsRemaining, loaded.AttemptStatus, loaded.AttemptNumber, loaded.CanStartNewAttempt)
            : default;

        var keys = await IndexedDb.GetKeysAsync();
        if (keys.IsSuccess)
        {
            var onGoingTests = await IndexedDb
                .OngoingTest
                .GetAllAsync();

            if (onGoingTests.Data is not null)
            {
                var onGoingTest = onGoingTests.Data.FirstOrDefault();
                if (onGoingTest is not null)
                {
                    // Resume local progress only for the same attempt.
                    if (onGoingTest.Id == TestContainer.OngoingTest?.Id &&
                        onGoingTest.AttemptNumber == TestContainer.OngoingTest.AttemptNumber)
                    {
                        TestContainer.OngoingTest = onGoingTest;
                    }
                }
            }
            else
            {
                await IndexedDb.OngoingTest.AddAsync(TestContainer.OngoingTest);
            }

            if (TestContainer.OngoingTest is null)
                return;
        }

        if (TestContainer.OngoingTest is not null)
        {
            (TestContainer.OngoingTest.StartingTime, TestContainer.OngoingTest.EndTime, TestContainer.OngoingTest.SecondsRemaining,
                TestContainer.OngoingTest.AttemptStatus, TestContainer.OngoingTest.AttemptNumber, TestContainer.OngoingTest.CanStartNewAttempt) = serverTimes;
            SubmittedTest = TestContainer.OngoingTest.AttemptStatus is AttemptStatus.Submitted or AttemptStatus.Expired;
        }

        for (int i = 0; i < TestContainer.OngoingTest?.GenericQuestionModels.Count; i++)
        {
            TestContainer.OngoingTest.GenericQuestionModels[i].Order = i;
            _genericQuestionModels[i] = TestContainer.OngoingTest.GenericQuestionModels[i];
        }

        StateHasChanged();
    }

    private void NextQuestion()
    {
        if (ActiveQuestionIndex + 1 < TestContainer.OngoingTest?.GenericQuestionModels.Count)
        {
            ActiveQuestionIndex++;
        }
    }

    private async Task OnTimeUp()
    {
        await InvokeAsync(async () =>
        {
            if (SubmittedTest || TestContainer.OngoingTest is null)
                return;

            Snackbar.Add(Messages.TimeIsUp, Severity.Warning);
            await Submit();
        });
    }

    private async Task Submit()
    {
        Common.Common.ApiResponseResult result = await TestApi.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = TestContainer.OngoingTest!.Id,
            Answers = TestContainer
                .OngoingTest
                .GenericQuestionModels
                .Select(i => i.ToAnswerDto())
                .ToList()
        });

        if (!result.IsError)
        {
            // Saving answers keeps the attempt open; submitting locks it.
            result = await SubmitAttempt();
        }

        if (!result.IsError)
        {
            await IndexedDb.OngoingTest.DropTableAsync();
            await MudDialog.CloseAsync(DialogResult.Ok(result));
            Snackbar.Add(Messages.AnswerSaved, Severity.Success);
            SubmittedTest = true;
            StateHasChanged();
        }
    }

    private async Task StartNewAttempt()
    {
        var started = await TestApi.StartAttempt(new StartAttemptRequest { TestId = TestContainer.OngoingTest!.Id });
        if (started.IsError)
        {
            Snackbar.Add(started.Messages.Values.FirstOrDefault() ?? "Couldn't start a new attempt.", MudBlazor.Severity.Error);
            return;
        }

        await IndexedDb.OngoingTest.DropTableAsync();
        NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);
    }

    private async Task<Common.Common.ApiResponseResult> SubmitAttempt()
    {
        var submitted = await TestApi.Submit(new SubmitTestRequest { TestId = TestContainer.OngoingTest!.Id });
        if (submitted.IsError)
            Snackbar.Add(submitted.Messages.Values.FirstOrDefault() ?? "Couldn't submit the test.", MudBlazor.Severity.Error);
        return submitted;
    }

    private void PreviousQuestion()
    {
        if (ActiveQuestionIndex - 1 >= 0)
        {
            ActiveQuestionIndex--;
        }
    }
}