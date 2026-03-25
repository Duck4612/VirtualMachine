namespace VM
{
    public record ProcessResult(
        bool Success,
        int? ReturnValue = null,
        string? Error = null
    ) : KernelResult(Success, Error);
}