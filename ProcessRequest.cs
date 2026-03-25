namespace VM
{
    public record ProcessRequest(
        ProcessOperation Operation,
        PCB PCB,
        int CpuIndex = -1,
        int? ExitCode = null
    ) : KernelRequest;
}