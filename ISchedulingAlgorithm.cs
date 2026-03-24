namespace VM
{
    public interface ISchedulingAlgorithm
    {
        string Name { get; }
        SchedulingDecision Schedule(Func<int, PCB> getNextReady, SchedulingDecision lastDecision);
        string Details();
    }
}