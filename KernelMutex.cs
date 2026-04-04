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

        public void Unlock(PCB pcb)
        {
            if (owner != pcb)
                return; // or log error

            if (waiting.Count > 0)
            {
                var next = waiting.Dequeue();
                owner = next;
                ready.Add(next);
            }
            else
            {
                owner = PCB.Null;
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