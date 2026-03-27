namespace VM
{
    public record IORequest(
        IOOperation Operation,
        PCB PCB,
        IWaitable? Waitable = null
    ) : KernelRequest;
}