namespace VM
{
    public record ProcessResult(
        bool Success,
        string? Error = null,
        object? Data = null
    ) : KernelResult(Success, Error, Data);
}