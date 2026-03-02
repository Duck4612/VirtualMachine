namespace VM
{
    public class Scheduler(int cpuLength, Func<PCB> getNextReady)
    {
        private ISchedulingAlgorithm Algorithm = new FCFS();
        private readonly Func<PCB> getNextReady = getNextReady;
        private readonly SchedulingDecision[] lastSelected = SchedulingDecision.Array(cpuLength);
        public event Action<PCB>? ProcessPreempted;

        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
        {
            Algorithm = algorithm;
        }

        public void PreemptProcess(PCB PCB)
        {
            if (PCB == PCB.Null)
                return;

            ProcessPreempted?.Invoke(PCB);
        }

        public PCB Select(int tickCount, int i)
        {
            if (lastSelected[i].TimeUntilPremption == 0 && lastSelected[i].PCB.status == ProgramStatus.Running)
            {
                PreemptProcess(lastSelected[i].PCB);
            }

            lastSelected[i] = Algorithm.Schedule(getNextReady, lastSelected[i]);
            return lastSelected[i].PCB;
        }
    }
}
