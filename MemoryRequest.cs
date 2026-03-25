namespace VM
{
    public record MemoryRequest(
        MemoryOperation Operation,
        int PID,
        int Address = 0,
        byte Value = 0,
        (int, int)? Bounds = null
    ) : KernelRequest;

}