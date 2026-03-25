namespace VM
{
    public record BasicResult(bool Success, string? Error = null)
        : KernelResult(Success, Error);
}