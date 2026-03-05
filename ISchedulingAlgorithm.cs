namespace VM
{
    public interface ISchedulingAlgorithm
    {
        string Name { get; }
        SchedulingDecision Schedule(Func<int, PCB> getNextJob, SchedulingDecision lastDecision);
    }
}