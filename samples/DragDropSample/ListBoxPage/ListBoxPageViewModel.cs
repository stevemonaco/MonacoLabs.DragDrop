using Bogus;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class ListBoxPageViewModel : PageViewModel
{
    [ObservableProperty]
    public partial ObservableCollection<WorkerViewModel> AvailableWorkers { get; set; } = [];
    public ObservableCollection<WorkerViewModel> MiningTeam { get; } = [];
    public ObservableCollection<WorkerViewModel> CraftingTeam { get; } = [];
    public ObservableCollection<WorkerViewModel> CombatTeam { get; } = [];

    [ObservableProperty]
    public partial int MiningBudgetRemaining { get; set; } = MaxBudget;

    [ObservableProperty]
    public partial int CraftingBudgetRemaining { get; set; } = MaxBudget;

    [ObservableProperty]
    public partial int CombatBudgetRemaining { get; set; } = MaxBudget;

    [ObservableProperty]
    public partial int MiningTeamProficiency { get; set; }

    [ObservableProperty]
    public partial int CraftingTeamProficiency { get; set; }

    [ObservableProperty]
    public partial int CombatTeamProficiency { get; set; }

    private const int MaxBudget = 20000;

    public ListBoxPageViewModel()
    {
        Title = "ListBox";
        Description = "Assign workers to teams. A team only accepts proficient workers within its budget, and rejected drops explain why.";
        InitializeNewWorkers(30);

        MiningTeam.CollectionChanged += (s, e) =>
        {
            MiningBudgetRemaining = MaxBudget - MiningTeam.Sum(x => x.Salary);
            MiningTeamProficiency = MiningTeam.Select(x => x.MiningProficiency).OfType<int>().Sum();
        };

        CraftingTeam.CollectionChanged += (s, e) =>
        {
            CraftingBudgetRemaining = MaxBudget - CraftingTeam.Sum(x => x.Salary);
            CraftingTeamProficiency = CraftingTeam.Select(x => x.CraftingProficiency).OfType<int>().Sum();
        };

        CombatTeam.CollectionChanged += (s, e) =>
        {
            CombatBudgetRemaining = MaxBudget - CombatTeam.Sum(x => x.Salary);
            CombatTeamProficiency = CombatTeam.Select(x => x.CombatProficiency).OfType<int>().Sum();
        };
    }

    private void InitializeNewWorkers(int workerCount)
    {
        // The plain Faker rather than Faker<T>, whose reflection-based rules NativeAOT can trim
        var f = new Faker();
        var workers = Enumerable.Range(1, workerCount).Select(id => new WorkerViewModel
        {
            PersonId = id,
            Name = f.Name.FullName(),
            Age = f.Random.Number(20, 60),
            Salary = f.Random.Number(100, 5000),
            MiningProficiency = f.Random.Number(1, 10),
            CraftingProficiency = f.Random.Number(1, 10).OrNull(f, 0.5f),
            CombatProficiency = f.Random.Number(1, 10).OrNull(f, 0.5f),
        }).ToList();
        var workerIndices = Enumerable.Range(0, workerCount).ToArray();

        foreach (var worker in workers)
        {
            var rand = Random.Shared.NextDouble();

            var dislikedCount = rand switch
            {
                < 0.02 => 3,
                < 0.05 => 2,
                < 0.10 => 1,
                _ => 0
            };

            if (dislikedCount == 0)
                continue;

            worker.DislikedWorkers = new(workerIndices.OrderBy(x => Random.Shared.Next()).Take(dislikedCount).Select(x => workers[x]));
        }

        AvailableWorkers = new(workers.OrderBy(x => x.Name));
    }
}
