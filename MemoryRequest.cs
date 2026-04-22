namespace VM
{
    public abstract record MemoryRequest : IKernelRequest
    {
        public record Read(int PID, int Address) : MemoryRequest, IKernelRequest<byte>;
        public record ReadString(int PID, int Address) : MemoryRequest, IKernelRequest<string>;

        public record Write(int PID, int Address, byte Value) : MemoryRequest;

        public record Alloc(int PID, int Size) : MemoryRequest, IKernelRequest<int>;
        public record AllocFork(int PID, int ParentPID) : MemoryRequest, IKernelRequest<int>;
        public record AllocPCB(int PID) : MemoryRequest, IKernelRequest<PCBMemoryAccessor?>;

        public record GetSharedMem() : MemoryRequest, IKernelRequest<Dictionary<string, SharedMemoryRegion>>;

        public record FreeProcessMemory(int PID) : MemoryRequest;
        public record CreateSharedRegion(int Owner, string Key, int Size) : MemoryRequest, IKernelRequest<int>;
        public record AttachSharedRegion(int PID, string Key) : MemoryRequest, IKernelRequest<int>;
        public record DetachSharedRegion(int PID, string Key) : MemoryRequest;
        public record UnlinkSharedRegion(int PID, string Key) : MemoryRequest;
    }
}