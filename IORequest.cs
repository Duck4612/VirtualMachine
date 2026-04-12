namespace VM
{
    public abstract record IORequest : IKernelRequest
    {
        public record Wait(PCB PCB, IWaitable Waitable) : IORequest;
        public record Sleep(PCB PCB) : IORequest;
        public record ConnectWaitable(IWaitable Waitable) : IORequest;
        public record DisconnectWaitable(IWaitable Waitable) : IORequest;
    }
}