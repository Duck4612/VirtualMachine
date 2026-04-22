namespace VM
{
    public class DiagnosticsStore
    {
        public Dictionary<int, List<ErrorInfo>> Errors { get; } = [];
        public Dictionary<int, SchedulingStats> SchedulingStats { get; } = [];
        public List<TickInfo> TickInfo { get; } = [];


        public void RecordError(ErrorInfo errorInfo) 
        {
            if (!Errors.ContainsKey(errorInfo.PID))
                Errors[errorInfo.PID] = [];
            Errors[errorInfo.PID].Add(errorInfo);
        }
        public void RecordTickInfo(TickInfo info)
        {
            if (info.arrivals.Count == 0 && info.completions.Count == 0 && info.ProcessStates.Count == 0)
                return;

            TickInfo.Add(info);
        }
        public void RecordScheduling(PCB PCB)
        {
            SchedulingStats[PCB.PID] = new SchedulingStats(
                PCB.ArrivalTime,
                PCB.StartTime,
                PCB.CompletionTime,
                PCB.TotalRunTime,
                PCB.TotalWaitTime
            );
        }

        public void ClearTicks() => TickInfo.Clear();
        public void ClearScheduling() => SchedulingStats.Clear();
    }
}