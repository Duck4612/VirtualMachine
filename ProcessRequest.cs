namespace VM
{
    public record ProcessRequest(
        ProcessOperation Operation,
        PCB PCB,
        int CpuIndex = -1,
        int? ExitCode = null,
        int QueueLevel = 0,
        LoadInfo? LoadInfo = null,
        ProgramStatus Status = ProgramStatus.Terminated
    ) : KernelRequest;
}