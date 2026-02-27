
public class RoundRobin: ISchedulingAlgorithm
{
    public string Name { get; } = "Round Robin";
    public PCB Schedule(Func<PCB> getNextReady, PCB loadedPCB)
    {
        return getNextReady();
    }
}
