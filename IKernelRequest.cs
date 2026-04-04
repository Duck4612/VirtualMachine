namespace VM
{
    public interface IKernelRequest 
    {
        int RequestingPID { get; init; }
    }
    public interface IKernelRequest<out T> : IKernelRequest { }
}