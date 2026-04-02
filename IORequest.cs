namespace VM
{
    public abstract record IORequest : IKernelRequest
    {
        public record Wait(PCB PCB, IWaitable Waitable) : IORequest, IKernelRequest;

        public record Sleep(PCB PCB) : IORequest, IKernelRequest;
        public record ConnectWaitable(IWaitable Waitable) : IORequest, IKernelRequest;
    }
}