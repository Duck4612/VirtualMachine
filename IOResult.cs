namespace VM
{
    public record IOResult(
        bool Success,
        string? Error = null
    ) : KernelResult(Success, Error);
}