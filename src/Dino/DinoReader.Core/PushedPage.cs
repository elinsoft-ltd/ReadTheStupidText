namespace DinoReader.Core;

/// <summary>
/// Slice 826: a page that may close itself while it is still being pushed (an instant face match on the lock). A pop that runs during the push finds nothing of the page on the screen yet,
/// and the page then stays there. So the pop waits until the push has ended.
/// </summary>
public sealed class PushedPage
{
    private readonly TaskCompletionSource _pushed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Runs the push. A push that fails has ended too, so a waiting pop never hangs.</summary>
    public async Task PushAsync(Func<Task> push)
    {
        try
        {
            await push();
        }
        finally
        {
            _pushed.TrySetResult();
        }
    }

    /// <summary>Runs the pop, after the push has ended.</summary>
    public async Task PopAsync(Func<Task> pop)
    {
        await _pushed.Task;
        await pop();
    }
}
