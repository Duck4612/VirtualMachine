namespace VM
{
    public interface ISchedulingAlgorithm
    {
        string Name { get; }
        PCB Schedule(Func<PCB> getNextJob, PCB loadedPCB);
    }
}