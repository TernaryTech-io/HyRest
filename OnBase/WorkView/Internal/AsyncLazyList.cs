namespace HyRest.OnBase.WorkView;

/// <summary>A list fetched once, on first use, by one caller at a time.</summary>
internal sealed class AsyncLazyList<T>
{
    private readonly Func<CancellationToken, Task<IReadOnlyList<T>>> _load;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile IReadOnlyList<T>? _value;

    public AsyncLazyList(Func<CancellationToken, Task<IReadOnlyList<T>>> load) => _load = load;

    public async Task<IReadOnlyList<T>> GetAsync(CancellationToken token)
    {
        if (_value is { } value)
            return value;
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return _value ??= await _load(token).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Reset() => _value = null;
}
