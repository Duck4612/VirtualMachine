
namespace VM
{
    public class RoundRobin(int timeQuantum) : ISchedulingAlgorithm
    {
        private readonly int timeQuantum = timeQuantum;

        public string Name { get; } = "Round Robin";

        public override string ToString()
        {
            return $"{Name} (Time Quantum: {timeQuantum})";
        }

        public string Details()
        {
            return $"Algorithm: {Name} | Quantum: {timeQuantum}";
        }

        public SchedulingDecision Schedule(Func<int, PCB> getNextReady, SchedulingDecision lastDecision)
        {
            if (lastDecision.PCB.status == ProgramStatus.Running && lastDecision.TimeUntilPremption > 0)
            {
                return new SchedulingDecision(PCB: lastDecision.PCB, timeUntilPremption: lastDecision.TimeUntilPremption - 1);
            }

            return new SchedulingDecision(PCB: getNextReady(0), timeUntilPremption: timeQuantum-1);
        }
    }
}