namespace VM
{
    public abstract record IPCRequest : IKernelRequest
    {
        public record CreateSemaphore(int PID, string Key, int InitialCount) : IPCRequest;
        public record CreateMutex(int PID, string Key) : IPCRequest;
        public record Wait(PCB PCB, string Key) : IPCRequest;
        public record Signal(PCB PCB, string Key) : IPCRequest;
        public record Release(PCB PCB, string Key) : IPCRequest;
        public record GetState() : IPCRequest, IKernelRequest<Dictionary<string, IWaitable>>;
        public record GetLinked() : IPCRequest, IKernelRequest<Dictionary<string, HashSet<int>>>;
    }
}