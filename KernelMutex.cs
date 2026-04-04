namespace VM
{
    public class KernelMutex : IWaitable
    {
        private PCB owner = PCB.Null;
        private readonly Queue<PCB> waiting = new();
        private readonly List<PCB> ready = new();

        public bool TryLock(PCB pcb)
        {
            if (owner == PCB.Null)
            {
                owner = pcb;
                return true;
            }

            return false;
        }

        public bool Unlock(PCB pcb)
        {
            if (owner != pcb)
                return false; // or log error

            if (waiting.Count > 0)
            {
                var next = waiting.Dequeue();
                owner = next;
                ready.Add(next);
                return true;
            }
            else
            {
                owner = PCB.Null;
                return false;
            }
        }

        public void Add(PCB pcb)
        {
            waiting.Enqueue(pcb);
        }

        public List<PCB> Poll(int tickCount)
        {
            var result = new List<PCB>(ready);
            ready.Clear();
            return result;
        }
    }
}