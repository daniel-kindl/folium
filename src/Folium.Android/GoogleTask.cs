namespace Folium.Android;

/// <summary>Waits for a task of Google Play services.</summary>
internal static class GoogleTask
{
    /// <summary>Gives the result of the task.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="task">The task of Google Play services.</param>
    /// <exception cref="System.OperationCanceledException">The task was canceled.</exception>
    /// <exception cref="Java.Lang.Exception">The task failed.</exception>
    public static async Task<T?> WaitAsync<T>(global::Android.Gms.Tasks.Task task) where T : Java.Lang.Object
    {
        TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using Listener listener = new(completion);
        _ = task.AddOnCompleteListener(listener);
        await completion.Task.ConfigureAwait(false);
        return task switch
        {
            { IsCanceled: true } => throw new System.OperationCanceledException(),
            { Exception: Java.Lang.Exception exception } => throw exception,
            _ => task.Result as T,
        };
    }

    private sealed class Listener(TaskCompletionSource completion) : Java.Lang.Object, global::Android.Gms.Tasks.IOnCompleteListener
    {
        public void OnComplete(global::Android.Gms.Tasks.Task task)
        {
            _ = completion.TrySetResult();
        }
    }
}
