namespace VM
{
    public interface IKernelResult
    {
        bool Success { get; }
        string? Error { get; }
        object? Data { get; }
    }
}