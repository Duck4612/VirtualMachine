namespace VM
{
    public class SystemClock
    {
        private bool running = false;
        public int TickCount { get; set; } = 0;

        public event Action<int>? TickOccurred;

        public void Start(int tickIntervalMs = 100)
        {
            running = true;

            new Thread(() =>
            {
                while (running)
                {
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