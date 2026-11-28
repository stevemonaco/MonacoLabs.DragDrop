namespace DragDropSample.ViewModels;

public sealed class MessageViewModel(string sender, string subject)
{
    public string Sender { get; } = sender;

    public string Subject { get; } = subject;
}
