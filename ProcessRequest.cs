namespace VM
{
    public abstract record ProcessRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record Fork(PCB PCB, int CpuIndex) : ProcessRequest, IKernelRequest<int>;
        public record Exit(PCB PCB) : ProcessRequest;
        public record Wait(PCB PCB, int CpuIndex) : ProcessRequest;
        public record Terminate(PCB PCB) : ProcessRequest;
        public record RegisterPCB(LoadInfo LoadInfo) : ProcessRequest, IKernelRequest<PCB>;
        public record GetNextJob() : ProcessRequest, IKernelRequest<PCB>;
        public record GetNextReady(int QueueLevel) : ProcessRequest, IKernelRequest<PCB>;
        public record QueueDump() : ProcessRequest, IKernelRequest<ProcessQueue[]>;
        public record SetStatus(PCB PCB, ProgramStatus Status) : ProcessRequest;
    }
}

