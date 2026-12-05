namespace ServiceLib.Common;

public sealed class SubscriptionImportQueue
{
    private readonly Queue<SubscriptionImportUri> _pending = new();
    private readonly HashSet<string> _urls = new(StringComparer.Ordinal);

    public bool TryEnqueue(SubscriptionImportUri request)
    {
        lock (_pending)
        {
            if (_urls.Contains(request.Url))
            {
                return true;
            }
            if (_urls.Count >= 16)
            {
                return false;
            }
            _urls.Add(request.Url);
            _pending.Enqueue(request);
            return true;
        }
    }

    public bool TryDequeue(out SubscriptionImportUri? request)
    {
        lock (_pending)
        {
            return _pending.TryDequeue(out request);
        }
    }

    public void Complete(SubscriptionImportUri request)
    {
        lock (_pending)
        {
            _urls.Remove(request.Url);
        }
    }
}
