namespace VM
{
    public interface IKernelRequest 
    {

    }
    public interface IKernelRequest<out T> : IKernelRequest { }
}