namespace VM
{
    public abstract record IPCRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record CreateSemaphore(int InitialCount) : IPCRequest, IKernelRequest<int>;
        public record WaitSemaphore(int Id, PCB PCB) : IPCRequest;
        public record SignalSemaphore(int Id) : IPCRequest;

        public record CreateMutex() : IPCRequest, IKernelRequest<int>;
        public record LockMutex(int Id, PCB PCB) : IPCRequest;
        public record UnlockMutex(int Id, PCB PCB) : IPCRequest;
    }
}