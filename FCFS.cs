namespace VM
{
    public class FCFS : ISchedulingAlgorithm
    {
        public string Name { get; } = "FCFS";
        public PCB Schedule(Func<PCB> getNextReady, PCB loadedPCB)
        {
            var selection = (loadedPCB.status == ProgramStatus.Running) ? loadedPCB : getNextReady();
            return selection;
        }
    }
}