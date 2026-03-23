namespace VM
{
    public interface ISystemClock
    {
        int TickCount { get; }

        event Action<int>? TickOccurred;

        void Start(int tickIntervalMs = 100);
        void Stop();
    }
}