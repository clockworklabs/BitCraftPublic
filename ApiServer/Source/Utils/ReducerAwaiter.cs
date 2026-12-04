using System.Collections.Concurrent;

namespace ApiServer;

public class ReducerAwaiter<TKey>(ILogger logger) where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, TaskCompletionSource<bool>> _pendingReducers = new();

    public void OnEvent(TKey key, bool success)
    {
        if (_pendingReducers.TryRemove(key, out var taskCompletionSource))
        {
            taskCompletionSource.TrySetResult(success);
            return;
        }

        logger.LogWarning("Received reducer result for unexpected key {Key}", key);
    }

    public async Task<bool> AwaitAsync(TKey key, TimeSpan? timeout = null)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        if (!_pendingReducers.TryAdd(key, taskCompletionSource))
        {
            logger.LogWarning("A reducer is already pending for key {Key}", key);
            return false;
        }

        timeout ??= TimeSpan.FromSeconds(10);

        if (timeout == TimeSpan.Zero)
        {
            return await taskCompletionSource.Task;
        }

        var timeoutTask = Task.Delay(timeout.Value);
        var completed = await Task.WhenAny(taskCompletionSource.Task, timeoutTask);

        if (completed != timeoutTask)
        {
            return await taskCompletionSource.Task;
        }

        _pendingReducers.TryRemove(key, out _);
        logger.LogWarning("Reducer await timed out for key {Key}", key);
        return false;
    }
}