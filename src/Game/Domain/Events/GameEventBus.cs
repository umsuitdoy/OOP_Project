namespace Game.Domain.Events;

public class GameEventBus
{
    private readonly List<IGameEventListener> _listeners = new();

    public bool IsMuted { get; set; }

    public void Subscribe(IGameEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        if (!_listeners.Contains(listener))
            _listeners.Add(listener);
    }

    public void Unsubscribe(IGameEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _listeners.Remove(listener);
    }

    public void Publish(IGameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);

        if (IsMuted)
            return;

        foreach (var listener in _listeners.ToList())
        {
            listener.OnEvent(gameEvent);
        }
    }
}
