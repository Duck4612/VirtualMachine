namespace VM
{
    public abstract record DiagnosticsRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record Log(LogInfo LogInfo) : DiagnosticsRequest;
        public record LogError(ErrorInfo ErrorInfo) : DiagnosticsRequest;
        public record MemoryDump(PCB PCB) : DiagnosticsRequest;
        public record CoreDump(PCB PCB) : DiagnosticsRequest;
        public record ErrorDump(PCB? PCB = null) : DiagnosticsRequest;
        public record DebugDump() : DiagnosticsRequest;
        public record GetSchedulingStats() : DiagnosticsRequest, IKernelRequest<Dictionary<int, SchedulingStats>>;
        public record RecordSchedulingStats(PCB PCB) : DiagnosticsRequest;
        public record PrintSchedulingStats() : DiagnosticsRequest;
        public record ClearSchedulingRecords() : DiagnosticsRequest;
        public record PrintGanttChart() : DiagnosticsRequest;
        public record ClearGanttRecords() : DiagnosticsRequest;
        public record SetVerboseLevel(VerboseLevel Level) : DiagnosticsRequest;
        public record EnableVerboseFlag(VerboseFlags Flag) : DiagnosticsRequest;
        public record DisableVerboseFlag(VerboseFlags Flag) : DiagnosticsRequest;
        public record DisplayVerboseSettings() : DiagnosticsRequest;
    }
}