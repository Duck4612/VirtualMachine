public class Scheduler()
{
    private ISchedulingAlgorithm schedulingAlgorithm = new FCFS();
    
    public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
    {
        schedulingAlgorithm = algorithm;
    }

    public PCB[] NextProcess(PCB[] loadedPCB, Func<PCB> getNextJob, int tickCount)
    {
        var nextPCB = new PCB[loadedPCB.Length];
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            nextPCB[i] = schedulingAlgorithm.ChoosePID(getNextJob, loadedPCB[i]);
        }
        return nextPCB;
    }
}

