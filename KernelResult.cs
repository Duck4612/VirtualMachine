using static System.Runtime.InteropServices.JavaScript.JSType;

namespace VM
{
    public record KernelResult<T>(
        bool Success,
        T Data,
        string? Error = null
    ) : IKernelResult
    {
        public static KernelResult<T> Ok(T data) => new(Success: true, Data: data);
        public static KernelResult<T> Fail(T data, string error) => new(Success: false, Data: data, Error: error);
    }


    public record KernelResult(
        bool Success,
        Void Data = new(),
        string? Error = null
    ) : KernelResult<Void>(Success, Data, Error)
    {
        public static KernelResult Ok() => new(Success: true);
        public static KernelResult Fail(string error) => new(Success: false, Error: error);
    }

    public struct Void { }
}