public class Scheduler(int cpuLength, Func<PCB> getNextReady)
{
    private ISchedulingAlgorithm Algorithm = new FCFS();
    private readonly Func<PCB> getNextReady = getNextReady;
    private readonly PCB[] lastSelected = PCB.Array(cpuLength);

    public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
    {
        Algorithm = algorithm;
        //LogScheduler($"Scheduling algorithm set to {Algorithm.Name}", VerboseLevel.Info);
    }

    public PCB Select(int tickCount, int i)
    {
        lastSelected[i] = Algorithm.Schedule(getNextReady, lastSelected[i]);
        return lastSelected[i];
    }
}

