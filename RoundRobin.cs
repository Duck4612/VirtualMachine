
public class RoundRobin //: ISchedulingAlgorithm
{
    public string Name { get; } = "Round Robin";
    public PCB ChoosePID(ProcessQueue readyQueue, PCB loadedPCB)
    {
        if (loadedPCB.PID == -1)
        {
            return readyQueue.Pop();
        }
        else
        {
            //readyQueue.AddToQueueTail(loadedPCB);
            return readyQueue.Pop();
        }
    }
}
