
using System;

public class FCFS: ISchedulingAlgorithm
{
    public string Name { get; } = "FCFS";
    public PCB ChoosePID(Func<PCB> getNextJob, PCB loadedPCB)
    {
        if (loadedPCB.PID == -1)
        {
            return getNextJob();
        }
        return loadedPCB;
    }
}
