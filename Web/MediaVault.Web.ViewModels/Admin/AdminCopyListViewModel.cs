namespace MediaVault.Web.ViewModels.Admin;

public class AdminCopyListViewModel
{
    public Guid? SelectedMediaItemId { get; set; }

    public bool IncludeDeleted { get; set; }

    public IEnumerable<MediaSelectOptionViewModel> MediaOptions { get; set; } = [];

    public IEnumerable<AdminCopyListItemViewModel> Copies { get; set; } = [];
}
