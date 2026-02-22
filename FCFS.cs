
using System;

public class FCFS: ISchedulingAlgorithm
{
    public string Name { get; } = "FCFS";
    public PCB ChoosePID(Func<PCB> getNextReady, PCB loadedPCB)
    {
        if (loadedPCB == PCB.Null || loadedPCB.status != ProgramStatus.Running)
        {
            return getNextReady();
        }
        return loadedPCB;
    }
}
