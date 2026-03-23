namespace VM
{
    public record SchedulingStats
    {
        public readonly int Arrival;
        public readonly int Start;
        public readonly int Completion;
        public readonly int Run;
        public readonly int Wait;

        public SchedulingStats(int Arrival, int Start, int Completion, int Run, int Wait)
        {
            this.Arrival = Arrival;
            this.Start = Start;
            this.Completion = Completion;
            this.Run = Run;
            this.Wait = Wait;
        }

        public int Turnaround => Completion - Arrival;
        public int Response => Start - Arrival;
        //public int Wait => Turnaround - Run;
    }
}