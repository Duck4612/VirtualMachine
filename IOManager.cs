namespace VM
{
    public class IOManager
    {

        private readonly List<IWaitable> waitables;
        private readonly Kernel kernel;

        public IOManager(Kernel kernel)
        {
            this.kernel = kernel;
            waitables = [];
        }

        public IOResult HandleRequest(IORequest request)
        {

        }

        public void ConnectWaitable(IWaitable waitable)
        {
            waitables.Add(waitable);
        }

        public void Wait(PCB PCB, IWaitable waitingOn)
        {
            waitingOn.Add(PCB);
            kernel.SetStatus(PCB, ProgramStatus.Waiting);
        }

        public void PollWaiting(IWaitable waitable, int tickCount)
        {
            var pollResult = waitable.Poll(tickCount);
            kernel.Log(LogCatalog.ProcessesWakingUp(pollResult, tickCount, waitable));
            foreach (var PCB in pollResult)
            {
                kernel.SetStatus(PCB, ProgramStatus.Ready);
            }
        }

        public void HandleIO(int tickCount)
        {
            foreach (var waitable in waitables)
            {
                PollWaiting(waitable, tickCount);
            }
        }
    }
}