using DataCast.Application.Common.Paging;
using DataCast.Application.Features.Datasets.Commands.DeleteDataset;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Application.Features.Datasets.Queries.GetDatasetFile;
using DataCast.Application.Features.Datasets.Queries.GetDatasetsPage;
using DataCast.Web.Common;
using DataCast.Web.Components.Shared;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Datasets;

public partial class DatasetList
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;

    private ServerGrid<DatasetListItemDto> _grid = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private async Task<PagedResult<DatasetListItemDto>?> LoadAsync(PageRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new GetDatasetsPageQuery(request), cancellationToken);
        return ResultHandler.Handle(result) ? result.Value : null;
    }

    private async Task DownloadAsync(DatasetListItemDto dataset)
    {
        var file = await Sender.Send(new GetDatasetFileQuery(dataset.Id));
        if (ResultHandler.Handle(file))
            await Downloader.DownloadAsync(file.Value);
    }

    private async Task DeleteAsync(DatasetListItemDto dataset)
    {
        if (!await DialogService.ConfirmDeleteAsync(L, "Profile_DeleteTitle", "Profile_DeleteMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new DeleteDatasetCommand(dataset.Id))))
            await _grid.RefreshAsync();
    }

    private void Open(DatasetListItemDto dataset) => Navigation.NavigateTo($"datasets/{dataset.Id}");
}
