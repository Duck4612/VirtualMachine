namespace VM
{
    public abstract record IPCRequest : IKernelRequest
    {
        public record CreateSemaphore(int PID, string Key, int InitialCount) : IPCRequest;
        public record WaitSemaphore(PCB PCB, string Key) : IPCRequest;
        public record SignalSemaphore(int PID, string Key) : IPCRequest;

        public record CreateMutex(int PID, string Key) : IPCRequest;
        public record LockMutex(PCB PCB, string Key) : IPCRequest;
        public record UnlockMutex(PCB PCB, string Key) : IPCRequest;
    }
}