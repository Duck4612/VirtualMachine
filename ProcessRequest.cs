namespace VM
{
    public abstract record ProcessRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record Fork(int PID, int CpuIndex) : ProcessRequest, IKernelRequest<int>;
        public record Exit(int PID) : ProcessRequest;
        public record Wait(int PID, int CpuIndex) : ProcessRequest;
        public record Terminate(int PID) : ProcessRequest;
        public record RegisterPCB(LoadInfo LoadInfo) : ProcessRequest, IKernelRequest<int>;
        public record GetNextJob() : ProcessRequest, IKernelRequest<int>;
        public record GetNextReady(int QueueLevel) : ProcessRequest, IKernelRequest<PCB>;
        public record GetPCB(int PID) : ProcessRequest, IKernelRequest<PCB>;
        public record GetPath(int PID) : ProcessRequest, IKernelRequest<string>;
        public record QueueDump() : ProcessRequest, IKernelRequest<ProcessQueue[]>;
        public record SetStatus(int PID, ProgramStatus Status) : ProcessRequest;
    }
}

