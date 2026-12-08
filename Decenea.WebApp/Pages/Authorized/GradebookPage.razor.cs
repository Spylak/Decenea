using Decenea.Common.Apis;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Requests.Test;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Decenea.WebApp.Pages.Authorized;

public partial class GradebookPage
{
    [Inject] private ITestApi TestApi { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Parameter] public string TestId { get; set; } = string.Empty;

    private GradebookDto? _gradebook;

    private static string Points(double? value) => value?.ToString("0.##") ?? "-";

    protected override async Task OnParametersSetAsync()
    {
        var response = await TestApi.GetGradebook(new GetTestRequest { Id = TestId });
        if (response.IsError)
            Snackbar.Add(response.Messages.Values.FirstOrDefault() ?? "Couldn't load the gradebook.", Severity.Error);
        _gradebook = response.Data;
    }

    private async Task Export()
    {
        try
        {
            var csv = await TestApi.ExportGradebook(new GetTestRequest { Id = TestId });
            await Js.InvokeVoidAsync("decenea.downloadText", $"gradebook-{_gradebook?.Title ?? TestId}.csv", "text/csv", csv);
        }
        catch (Exception)
        {
            Snackbar.Add("Couldn't export the gradebook.", Severity.Error);
        }
    }
}
