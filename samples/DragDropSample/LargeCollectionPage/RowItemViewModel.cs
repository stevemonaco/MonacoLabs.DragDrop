namespace DragDropSample.ViewModels;

public sealed class RowItemViewModel(int id, string name, int score)
{
    public int Id { get; } = id;

    public string Name { get; } = name;

    public int Score { get; } = score;
}
