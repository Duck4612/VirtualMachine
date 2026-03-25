namespace VM
{
    public abstract record KernelResult(bool Success, string? Error = null) : IKernelResult;
}