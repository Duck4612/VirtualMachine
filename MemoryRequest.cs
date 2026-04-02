namespace VM
{
    public abstract record MemoryRequest : IKernelRequest
    {
        public record Read(int Address) : MemoryRequest, IKernelRequest<byte>;

        public record Write(int Address, byte Value) : MemoryRequest, IKernelRequest;

        public record Alloc(MemoryRegion Region) : MemoryRequest, IKernelRequest<(int LowerBound, int UpperBound)>;

        public record Copy(MemoryRegion Source, MemoryRegion Destination, PCB PCB) : MemoryRequest, IKernelRequest;

        public record Free(MemoryRegion Region) : MemoryRequest, IKernelRequest;

        public record AllocForProcess(PCB Parent, PCB Child) : MemoryRequest, IKernelRequest<(int LowerBound, int UpperBound)>;

        public record FreeProcessMemory(PCB PCB) : MemoryRequest, IKernelRequest;
    }
}