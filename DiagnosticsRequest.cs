namespace VM
{
    public abstract record DiagnosticsRequest : IKernelRequest
    {
        public record Log(LogInfo LogInfo) : DiagnosticsRequest, IKernelRequest;

        public record LogError(ErrorInfo ErrorInfo) : DiagnosticsRequest, IKernelRequest;

        public record MemoryDump(PCB PCB) : DiagnosticsRequest, IKernelRequest;

        public record CoreDump(PCB PCB) : DiagnosticsRequest, IKernelRequest;

        public record ErrorDump(PCB? PCB = null) : DiagnosticsRequest, IKernelRequest;

        public record DebugDump() : DiagnosticsRequest, IKernelRequest;

        public record GetSchedulingStats() : DiagnosticsRequest, IKernelRequest<Dictionary<int, SchedulingStats>>;

        public record RecordSchedulingStats(PCB PCB) : DiagnosticsRequest, IKernelRequest;

        public record PrintSchedulingStats() : DiagnosticsRequest, IKernelRequest;

        public record ClearSchedulingRecords() : DiagnosticsRequest, IKernelRequest;

        public record PrintGanttChart() : DiagnosticsRequest, IKernelRequest;

        public record ClearGanttRecords() : DiagnosticsRequest, IKernelRequest;

        public record SetVerboseLevel(VerboseLevel Level) : DiagnosticsRequest, IKernelRequest;

        public record EnableVerboseFlag(VerboseFlags Flag) : DiagnosticsRequest, IKernelRequest;

        public record DisableVerboseFlag(VerboseFlags Flag) : DiagnosticsRequest, IKernelRequest;

        public record DisplayVerboseSettings() : DiagnosticsRequest, IKernelRequest;
    }
}