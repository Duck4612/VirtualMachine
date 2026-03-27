namespace VM
{
    public record BasicResult(
        bool Success, 
        string? Error = null, 
        object? Data = null
    ): KernelResult(Success, Error, Data);
}