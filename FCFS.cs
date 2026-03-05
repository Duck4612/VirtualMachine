namespace VM
{
    public class FCFS : ISchedulingAlgorithm
    {
        public string Name { get; } = "FCFS";
        public SchedulingDecision Schedule(Func<int, PCB> getNextJob, SchedulingDecision lastDecision)
        {
            var selection = (lastDecision.PCB.status == ProgramStatus.Running) ? lastDecision.PCB : getNextJob(0);
            return new SchedulingDecision(PCB: selection);
        }
    }
}