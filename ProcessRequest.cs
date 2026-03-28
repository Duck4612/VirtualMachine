namespace VM
{
    public abstract record ProcessRequest : IKernelRequest
    {
        public record Fork(PCB PCB, int CpuIndex) : ProcessRequest, IKernelRequest<int>;
        public record Exit(PCB PCB, int ExitCode) : ProcessRequest, IKernelRequest;

        public record Wait(PCB PCB, int CpuIndex) : ProcessRequest, IKernelRequest<int>;

        public record Terminate(PCB PCB) : ProcessRequest, IKernelRequest<PCB>;

        public record RegisterPCB(LoadInfo LoadInfo) : ProcessRequest, IKernelRequest<PCB>;

        public record GetNextJob() : ProcessRequest, IKernelRequest<PCB>;

        public record GetNextReady(int QueueLevel) : ProcessRequest, IKernelRequest<PCB>;

        public record QueueDump() : ProcessRequest, IKernelRequest<ProcessQueue[]>;

        public record SetStatus(PCB PCB, ProgramStatus Status) : ProcessRequest, IKernelRequest;
    }
}

