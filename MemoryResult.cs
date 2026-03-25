namespace VM
{
    public record MemoryResult(
        bool Success,
        byte? Value = null,
        (int, int)? Bounds = null,
        string? Error = null
    ) : KernelResult(Success, Error);
}