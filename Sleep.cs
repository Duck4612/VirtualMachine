namespace VM
{
    public class Sleep : IWaitable
    {
        private readonly SortedList<int, List<PCB>> wakeups = [];

        public void Add(PCB PCB)
        {
            if (!wakeups.ContainsKey(PCB.WakeupTime))
            {
                wakeups[PCB.WakeupTime] = [];
            }
            wakeups[PCB.WakeupTime].Add(PCB);
        }

        public List<PCB> Poll(int tickCount)
        {
            var wakingUp = new List<PCB>();

            while (wakeups.Count > 0 && wakeups.Keys[0] <= tickCount)
            {
                var key = wakeups.Keys[0];
                wakingUp.AddRange(wakeups[key]);
                wakeups.Remove(key);
            }

            return wakingUp;
        }
    }
}