using Bogus;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonacoLabs.DragDrop;
using System.Collections.ObjectModel;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class DropOntoPageViewModel : PageViewModel
{
    public const int RankCount = 5;

    private static readonly string[] Fruits = ["Apple", "Banana", "Cherry", "Fig", "Grape", "Kiwi", "Lemon", "Lime", "Mango", "Peach", "Pear", "Plum"];
    private static readonly string[] Gear = ["Sword", "Bow", "Axe", "Potion", "Torch", "Rope", "Shield", "Map", "Lantern", "Pick"];

    public ObservableCollection<MessageViewModel> Inbox { get; }
    public ObservableCollection<FolderViewModel> Folders { get; } = [new("Work"), new("Personal"), new("Receipts"), new("Travel"), new("Sent", isSent: true)];
    public ObservableCollection<RankedItemViewModel> TopFive { get; }
    public ObservableCollection<RankedItemViewModel> Candidates { get; }
    public SlotCollection<GearViewModel> Hotbar { get; }
    public ObservableCollection<GearViewModel> Inventory { get; }

    [ObservableProperty]
    public partial GearViewModel? Equipped { get; set; }

    [ObservableProperty]
    public partial FolderViewModel? SelectedFolder { get; set; }

    public DropOntoPageViewModel()
    {
        Title = "Drop onto";
        Description = "File messages by dropping them onto a folder; Sent rejects them. Rank fruits: drop onto a rank to replace it (the replaced one takes the dragged one's place), between ranks to insert while there's room, or a rank onto a rank to swap them. Pack gear: the hotbar's 8 slots are a fixed-size list, so dropping onto a slot swaps with whatever it holds, and moving out leaves it empty; the inventory and the equipped slot swap with it too.";

        var faker = new Faker { Random = new Randomizer(7) };
        Inbox = new(Enumerable.Range(0, 20).Select(_ => new MessageViewModel(faker.Name.FullName(), faker.Company.CatchPhrase())));
        SelectedFolder = Folders[0];

        var fruits = Fruits.Select((x, i) => new RankedItemViewModel(x, i * 30)).ToList();
        TopFive = new(fruits.Take(RankCount));
        Candidates = new(fruits.Skip(RankCount));
        var gear = Gear.Select((x, i) => new GearViewModel(x, i * 36)).ToList();
        Hotbar = new([gear[0], gear[1], null, gear[2], null, null, null, null]);
        Inventory = new(gear.Skip(4));
        Equipped = gear[3];

        TopFive.CollectionChanged += (_, _) => Renumber();
        Candidates.CollectionChanged += (_, _) => Renumber();
        Renumber();
    }

    [RelayCommand(CanExecute = nameof(CanFile))]
    private static void File(DropEventArgs args)
    {
        var folder = (FolderViewModel)args.Location!.Item!;
        foreach (var message in args.Items.OfType<MessageViewModel>())
            folder.Messages.Add(message);
    }

    private static bool CanFile(DropEventArgs? args) => args?.Location?.Item is FolderViewModel;

    private void Renumber()
    {
        foreach (var candidate in Candidates)
            candidate.Rank = null;

        for (var i = 0; i < TopFive.Count; i++)
            TopFive[i].Rank = i + 1;
    }
}
