using static System.Net.Mime.MediaTypeNames;

public class Scheduler(Action<string, VerboseLevel> log)
{
    private ISchedulingAlgorithm schedulingAlgorithm = new FCFS();
    private readonly Action<string, VerboseLevel> LogScheduler = log;
    public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
    {
        schedulingAlgorithm = algorithm;
        LogScheduler($"Scheduling algorithm set to {schedulingAlgorithm.Name}", VerboseLevel.Info);
    }

    public PCB[] NextProcess(PCB[] loadedPCB, Func<PCB> getNextReady, int tickCount)
    {
        var nextPCB = new PCB[loadedPCB.Length];
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            nextPCB[i] = schedulingAlgorithm.ChoosePID(getNextReady, loadedPCB[i]);
            if (nextPCB[i] != loadedPCB[i])
            LogScheduler($"Scheduling program {nextPCB[i].PID} to run on CPU {i}/{loadedPCB.Length}", VerboseLevel.Debug);
        }
        return nextPCB;
    }
}

