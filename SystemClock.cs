namespace VM
{
    public class SystemClock : ISystemClock
    {
        private bool running = false;
        public int TickCount { get; set; } = 0;

        public event Action<int>? TickOccurred;

        public void Start(int tickIntervalMs = 3)
        {
            running = true;

            new Thread(() =>
            {
                while (running)
                {
                    if (tickIntervalMs > 0)
                        Thread.Sleep(tickIntervalMs);
                    TickOccurred?.Invoke(TickCount);
                    IncrementTick();
                }
            })
            { IsBackground = true }.Start();
        }

        public void IncrementTick()
        {
            TickCount++;
        }

        public void Stop()
        {
            running = false;
        }
    }
}