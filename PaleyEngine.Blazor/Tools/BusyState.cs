namespace PaleyEngine.Blazor.Tools;

public sealed class BusyState
{
    public bool IsBusy { get; private set; }

    public string OperationName { get; private set; }
        = "";

    public event Action? Changed;

    public IDisposable Begin(string operationName)
    {
        if (IsBusy)
        {
            throw new InvalidOperationException(
                "An operation is already in progress.");
        }

        IsBusy = true;
        OperationName = operationName;

        Changed?.Invoke();

        return new BusyScope(this);
    }

    private void End()
    {
        IsBusy = false;
        OperationName = "";

        Changed?.Invoke();
    }

    private sealed class BusyScope(BusyState state) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            state.End();
        }
    }
}