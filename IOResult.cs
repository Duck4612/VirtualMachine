namespace VM
{
    public record IOResult(bool Success) : KernelResult(Success);
}