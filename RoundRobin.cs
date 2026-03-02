
namespace VM
{
    public class RoundRobin(int timeQuantum) : ISchedulingAlgorithm
    {
        private readonly int timeQuantum = timeQuantum;

        public string Name { get; } = "Round Robin";
        public SchedulingDecision Schedule(Func<PCB> getNextJob, SchedulingDecision lastDecision)
        {
            if (lastDecision.PCB.status == ProgramStatus.Running)
            {
                if (lastDecision.TimeUntilPremption > 0)
                {
                    return new SchedulingDecision(PCB: lastDecision.PCB, timeUntilPremption: lastDecision.TimeUntilPremption - 1);
                }
            }

            return new SchedulingDecision(PCB: getNextJob(), timeUntilPremption: timeQuantum);
        }
    }
}