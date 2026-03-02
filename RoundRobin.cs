
namespace VM
{
    public class RoundRobin(int timeQuantum) : ISchedulingAlgorithm
    {
        private readonly int timeQuantum = timeQuantum;

        public string Name { get; } = "Round Robin";
        public PCB Schedule(Func<PCB> getNextReady, PCB loadedPCB)
        {
            return getNextReady();
        }
    }
}