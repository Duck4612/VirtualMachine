public interface ISchedulingAlgorithm
{
    string Name { get; }
    PCB ChoosePID(Func<PCB> getNextJob, PCB loadedPCB);
}
