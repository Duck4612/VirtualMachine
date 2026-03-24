namespace VM
{
    public class FCFS : ISchedulingAlgorithm
    {
        public string Name { get; } = "FCFS";
        public string Details()
        {
            return $"Algorithm: {Name}";
        }
        public SchedulingDecision Schedule(Func<int, PCB> getNextReady, SchedulingDecision lastDecision)
        {
            var selection = (lastDecision.PCB.status == ProgramStatus.Running) ? lastDecision.PCB : getNextReady(0);
            return new SchedulingDecision(PCB: selection);
        }
    }
}