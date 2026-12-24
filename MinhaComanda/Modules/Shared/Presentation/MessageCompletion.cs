namespace MinhaComanda;

internal sealed class MessageCompletion
{
    private readonly TaskCompletionSource<bool> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _closing;

    public Task<bool> Result => _result.Task;

    public bool TryBeginClose() => Interlocked.CompareExchange(ref _closing, 1, 0) == 0;

    public void Complete(bool confirmed) => _result.TrySetResult(confirmed);

    public void ResetClose() => Interlocked.Exchange(ref _closing, 0);
}
