using Decenea.Common.Apis;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Requests.Test;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Decenea.WebApp.Pages.Authorized;

public partial class ResultsPage
{
    [Inject] private ITestApi TestApi { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Parameter] public string TestId { get; set; } = string.Empty;
    [SupplyParameterFromQuery] public int? Attempt { get; set; }

    private AttemptResultDto? _result;

    protected override async Task OnParametersSetAsync()
    {
        var response = await TestApi.GetResults(new GetResultsRequest { Id = TestId, Attempt = Attempt });
        if (response.IsError)
            Snackbar.Add(response.Messages.Values.FirstOrDefault() ?? "Couldn't load results.", Severity.Error);
        _result = response.Data;
    }
}
