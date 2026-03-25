namespace VM
{
    public record SchedulerRequest(
        SchedulerOperation Operation,
        PCB? PCB = null,
        ISchedulingAlgorithm? Algorithm = null,
        int CpuIndex = -1
    ) : KernelRequest;
}