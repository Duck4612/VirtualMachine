namespace VM
{
    public interface ISchedulingAlgorithm
    {
        string Name { get; }
        SchedulingDecision Schedule(Func<PCB> getNextJob, SchedulingDecision lastDecision);
    }
}