namespace VM
{
    public record MemoryRequest(
        MemoryOperation Operation,
        PCB PCB,
        int Address = 0,
        byte Value = 0,
        MemoryRegion? Region = null,
        MemoryRegion? Destination = null
    ) : KernelRequest;

}