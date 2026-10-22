using Pos.Core.Data;
using Pos.Core.Inventory;
using Pos.Wpf.Mvvm;
using Pos.Wpf.Services;

namespace Pos.Wpf.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public MainViewModel(JournalStore store, IDialogService dialogs)
    {
        DataFolder = store.Folder;
        var inventory = new InventoryService(store, store);
        Products = new ProductsViewModel(store, inventory, dialogs);
    }

    public string DataFolder { get; }
    public ProductsViewModel Products { get; }
}
