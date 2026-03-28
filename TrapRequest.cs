namespace VM
{
    public record TrapRequest(
        INTRPT Interrupt,
        PCB PCB,
        int CpuIndex
    ) : IKernelRequest;
}