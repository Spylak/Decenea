using Decenea.Common.Apis;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Test;
using Decenea.WebApp.Constants;
using Decenea.WebApp.Database;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Decenea.WebApp.Pages.Authorized;

public partial class AssignedTestsPage
{
    [Inject] private ITestApi TestApi { get; set; } = null!;
    [Inject] private IndexedDb IndexedDb { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private List<AssignedTestDto>? _tests;

    private static readonly (TestAvailability, string)[] Sections =
    [
        (TestAvailability.Open, "Open"),
        (TestAvailability.Upcoming, "Upcoming"),
        (TestAvailability.Closed, "Closed")
    ];

    protected override async Task OnInitializedAsync()
    {
        var result = await TestApi.GetAssigned();
        if (result.IsError)
            Snackbar.Add(result.Messages.Values.FirstOrDefault() ?? "Couldn't load your tests.", Severity.Error);
        _tests = result.Data ?? [];
    }

    private static string Window(AssignedTestDto test) => test.Availability switch
    {
        TestAvailability.Upcoming => $"Opens {test.OpensAt?.ToLocalTime():g}",
        TestAvailability.Closed => $"Closed {test.ClosesAt?.ToLocalTime():g}",
        _ => test.ClosesAt is { } closes ? $"Open until {closes.ToLocalTime():g}" : "Open"
    };

    private void Open(string testId) => NavigationManager.NavigateTo($"{Routes.OnGoingTest}/{testId}");

    private async Task Start(AssignedTestDto test)
    {
        if (test.AttemptsUsed > 0)
        {
            var started = await TestApi.StartAttempt(new StartAttemptRequest { TestId = test.TestId });
            if (started.IsError)
            {
                Snackbar.Add(started.Messages.Values.FirstOrDefault() ?? "Couldn't start a new attempt.", Severity.Error);
                return;
            }

            // Don't resume the previous attempt's locally saved answers.
            await IndexedDb.OngoingTest.DropTableAsync();
        }

        Open(test.TestId);
    }
}
