namespace OTMS.Blazor.Services;

public enum ToastLevel { Success, Error, Info, Warning }

public sealed record ToastMessage(Guid Id, string Message, ToastLevel Level, DateTime CreatedAt);

public sealed class ToastService
{
    private readonly List<ToastMessage> _messages = new();
    public event Action? OnChange;
    public IReadOnlyList<ToastMessage> Messages => _messages;

    public void ShowSuccess(string message) => Show(message, ToastLevel.Success);
    public void ShowError(string message) => Show(message, ToastLevel.Error);
    public void ShowInfo(string message) => Show(message, ToastLevel.Info);
    public void ShowWarning(string message) => Show(message, ToastLevel.Warning);

    public void Show(string message, ToastLevel Level)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var msg = new ToastMessage(Guid.NewGuid(), message, Level, DateTime.Now);
        _messages.Add(msg);
        OnChange?.Invoke();
        _ = AutoDismissAsync(msg.Id);
    }

    public void Remove(Guid id)
    {
        var removed = _messages.RemoveAll(x => x.Id == id);
        if (removed > 0) OnChange?.Invoke();
    }

    private async Task AutoDismissAsync(Guid id)
    {
        await Task.Delay(4000);
        Remove(id);
    }
}
