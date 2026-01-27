namespace VM
{
    public class SystemClock
    {
        private readonly Scheduler scheduler;
        private bool running = false;
        private int tickCount = 0;

        public SystemClock(Scheduler scheduler)
        {
            this.scheduler = scheduler;
        }

        public void Start(int maxTicks = -1)
        {
            running = true;

            while (running)
            {
                Tick();
                tickCount++;

                if (maxTicks > 0 && tickCount >= maxTicks)
                    running = false;
            }
        }

        private void Tick()
        {
            scheduler.Tick();
        }

        public void Stop()
        {
            running = false;
        }
    }
}
