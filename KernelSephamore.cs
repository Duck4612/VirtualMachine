namespace VM
{
    public class KernelSemaphore : IWaitable
    {
        private int count;
        private readonly Queue<PCB> waiting = new();
        private readonly List<PCB> ready = new();

        public KernelSemaphore(int initialCount)
        {
            count = initialCount;
        }

        public bool TryAcquire()
        {   
            if (count > 0)
            {
                count--;
                return true;
            }
            return false;
        }

        public void Add(PCB pcb)
        {
            waiting.Enqueue(pcb);
        }

        public bool Release()
        {
            if (waiting.Count > 0)
            {
                ready.Add(waiting.Dequeue());
                return true;
            }
            else
            {
                count++;
                return false;
            }
        }

        public List<PCB> Poll(int tickCount)
        {
            var result = new List<PCB>(ready);
            ready.Clear();
            return result;
        }
    }
}