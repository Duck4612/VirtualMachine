
namespace VM
{
    public class MultiLevelFeedback : ISchedulingAlgorithm
    {
        private readonly int baseQuantum;
        private readonly int quantumRatio;
        private readonly int numberOfLevels = 3;
        private readonly int[] timeQuantums;

        public MultiLevelFeedback(int baseQuantum, int quantumRatio)
        {
            this.baseQuantum = baseQuantum;
            this.quantumRatio = (quantumRatio >= 2) ? quantumRatio : 2;
            timeQuantums = new int[numberOfLevels];
            for (int level = 0; level < numberOfLevels; level++)
            {
                timeQuantums[level] = (level < numberOfLevels-1) ? baseQuantum * (int)Math.Pow(quantumRatio, level) : 0;
            }
        }

        public string Name { get; } = "Multi-Level Queue";
        public string Details()
        {
            return $"Algorithm: {Name} | Base Quantum: {baseQuantum} | Quantum Ratio: {quantumRatio} | Levels: {timeQuantums.Length}";
        }

        public override string ToString()
        {
            return $"{Name} (Base Quantum: {baseQuantum}, Quantum Ratio: {quantumRatio}, Levels: {numberOfLevels})";
        }

        public SchedulingDecision Schedule(Func<int, PCB> getNextJob, SchedulingDecision lastDecision)
        {
            if (lastDecision.TimeUntilPremption == -1 && lastDecision.PCB.status == ProgramStatus.Running)
            {
                return new SchedulingDecision(PCB: lastDecision.PCB, timeUntilPremption: -1);
            }

            if (lastDecision.PCB.status == ProgramStatus.Running && lastDecision.TimeUntilPremption > 0)
            {
                return new SchedulingDecision(PCB: lastDecision.PCB, timeUntilPremption: lastDecision.TimeUntilPremption - 1);
            }

            //passing the above if statement means we need to select a new process

            for (int level = 0; level < numberOfLevels; level++)
            {
                var nextJob = getNextJob(level);
                if (nextJob == PCB.Null)
                    continue;

                return new SchedulingDecision(PCB: nextJob, timeUntilPremption: timeQuantums[level] - 1);
            }

            return new SchedulingDecision(PCB: PCB.Null);

        }
    }
}