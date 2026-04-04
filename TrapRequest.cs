namespace VM
{
    public record TrapRequest(
        INTRPT Interrupt,
        PCB PCB,
        int CpuIndex
    ) : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
    }
}