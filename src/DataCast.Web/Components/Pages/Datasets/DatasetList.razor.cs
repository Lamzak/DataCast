using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Application.Features.Datasets.Queries.GetDatasets;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Datasets;

public partial class DatasetList
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private List<DatasetListItemDto>? _datasets;

    protected override async Task OnInitializedAsync()
    {
        var result = await Sender.Send(new GetDatasetsQuery());
        _datasets = ResultHandler.Handle(result) ? result.Value : [];
    }

    private void Open(DatasetListItemDto? dataset)
    {
        if (dataset is not null)
            Navigation.NavigateTo($"datasets/{dataset.Id}");
    }
}
