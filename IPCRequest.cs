namespace VM
{
    public abstract record IPCRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record CreateSemaphore(string Key, int InitialCount) : IPCRequest;
        public record WaitSemaphore(PCB PCB, string Key) : IPCRequest;
        public record SignalSemaphore(string Key) : IPCRequest;

        public record CreateMutex(string Key) : IPCRequest;
        public record LockMutex(PCB PCB, string Key) : IPCRequest;
        public record UnlockMutex(PCB PCB, string Key) : IPCRequest;
    }
}