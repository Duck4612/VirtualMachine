public class Scheduler(int cpuLength, Func<PCB> getNextReady)
{
    private ISchedulingAlgorithm Algorithm;
    private Func<PCB> getNextReady = getNextReady;
    private PCB[] lastSelected = new PCB[cpuLength];

    public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
    {
        Algorithm = algorithm;
        //LogScheduler($"Scheduling algorithm set to {Algorithm.Name}", VerboseLevel.Info);
    }

    public PCB Select(int i, int tickCount)
    {
        Algorithm.Schedule(getNextReady, lastSelected[i]);
        return lastSelected[i];
    }
}

