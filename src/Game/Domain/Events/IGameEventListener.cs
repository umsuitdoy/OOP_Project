namespace Game.Domain.Events;

public interface IGameEventListener
{
    void OnEvent(IGameEvent gameEvent);
}
