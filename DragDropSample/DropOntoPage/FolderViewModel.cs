using System.Collections.ObjectModel;

namespace DragDropSample.ViewModels;

public sealed class FolderViewModel(string name, bool isSent = false)
{
    public string Name { get; } = name;

    public bool IsSent { get; } = isSent;

    public ObservableCollection<MessageViewModel> Messages { get; } = [];
}
