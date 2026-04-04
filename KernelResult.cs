namespace VM
{
    public record KernelResult<T>(
        bool Success,
        T Data
    ) : IKernelResult
    {
        public static KernelResult<T> Ok(T data) => new(Success: true, Data: data);
        public static KernelResult<T> Fail(T data) => new(Success: false, Data: data);
    }


    public record KernelResult(
        bool Success,
        Void Data = new()
    ) : KernelResult<Void>(Success, Data)
    {
        public static KernelResult Ok() => new(Success: true);
        public static KernelResult Fail() => new(Success: false);
    }

    public struct Void { }
}