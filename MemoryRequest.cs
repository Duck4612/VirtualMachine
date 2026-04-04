namespace VM
{
    public abstract record MemoryRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record Read(int Address) : MemoryRequest, IKernelRequest<byte>;
        public record ReadString(int Address) : MemoryRequest, IKernelRequest<string>;

        public record Write(int Address, byte Value) : MemoryRequest;

        public record Alloc(MemoryRegion Region) : MemoryRequest, IKernelRequest<(int LowerBound, int UpperBound)>;

        public record Copy(MemoryRegion Source, MemoryRegion Destination, PCB PCB) : MemoryRequest;

        public record Free(MemoryRegion Region) : MemoryRequest;

        public record AllocForProcess(PCB Parent, PCB Child) : MemoryRequest, IKernelRequest<(int LowerBound, int UpperBound)>;

        public record FreeProcessMemory(PCB PCB) : MemoryRequest;
        public record CreateSharedRegion(string Key, int Size, PCB Owner) : MemoryRequest, IKernelRequest<int>;
        public record AttachSharedRegion(string Key, PCB PCB) : MemoryRequest;
        public record DetachSharedRegion(string Key, PCB PCB) : MemoryRequest;
        public record UnlinkSharedRegion(string Key, PCB PCB) : MemoryRequest;
    }
}