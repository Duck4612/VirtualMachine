namespace VM
{
    public abstract record MemoryRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record Read(int Address) : MemoryRequest, IKernelRequest<byte>;
        public record ReadString(int Address) : MemoryRequest, IKernelRequest<string>;

        public record Write(int Address, byte Value) : MemoryRequest;

        public record Alloc(int Size, int PID) : MemoryRequest, IKernelRequest<int>;
        public record AllocFork(int Size, int PID, int ParentPID) : MemoryRequest, IKernelRequest<int>;
        public record AllocPCB(int PID) : MemoryRequest, IKernelRequest<PCBMemoryAccessor>;
        public record Copy(MemoryRegion Source, MemoryRegion Destination, int PID) : MemoryRequest;

        public record Free(MemoryRegion Region) : MemoryRequest;

        public record FreeProcessMemory(int PID) : MemoryRequest;
        public record CreateSharedRegion(string Key, int Size, int Owner) : MemoryRequest, IKernelRequest<int>;
        public record AttachSharedRegion(string Key, int PID) : MemoryRequest, IKernelRequest<int>;
        public record DetachSharedRegion(string Key, int PID) : MemoryRequest;
        public record UnlinkSharedRegion(string Key, int PID) : MemoryRequest;
    }
}