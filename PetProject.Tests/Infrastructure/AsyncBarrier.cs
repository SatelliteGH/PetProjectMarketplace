namespace PetProject.Tests.Infrastructure;

public sealed class AsyncBarrier(int participantCount)
{
    private readonly TaskCompletionSource _allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;


    public async Task SignalAndWaitAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _arrived) == participantCount)
            _allArrived.TrySetResult();

        await _allArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }
}
