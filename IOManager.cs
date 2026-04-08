namespace VM
{
    public class IOManager
    {

        private readonly List<IWaitable> waitables;
        private readonly Kernel kernel;
        private readonly Sleep Sleeper;

        public IOManager(Kernel kernel)
        {
            this.kernel = kernel;
            waitables = [];
            Sleeper = new();
            ConnectWaitable(Sleeper);
        }

        public IKernelResult HandleRequest(IORequest request)
        {
            switch (request)
            {
                case IORequest.Wait r:
                {
                    Wait(r.PCB, r.Waitable);
                    return KernelResult.Ok();
                }
                case IORequest.Sleep r:
                {
                    Wait(r.PCB, Sleeper);
                    return KernelResult.Ok();
                }
                case IORequest.ConnectWaitable r:
                {
                    ConnectWaitable(r.Waitable);
                    return KernelResult.Ok();
                }
                case IORequest.DisconnectWaitable r:
                {
                    DisconnectWaitable(r.Waitable);
                    return KernelResult.Ok();
                }
                default:
                    return KernelResult.Fail();
            }
        }



        private void ConnectWaitable(IWaitable waitable)
        {
            waitables.Add(waitable);
        }

        private void DisconnectWaitable(IWaitable waitable)
        {
            waitables.Remove(waitable);
        }

        public void Wait(PCB PCB, IWaitable waitingOn)
        {
            waitingOn.Add(PCB);
            kernel.Request(new ProcessRequest.SetStatus(PID: PCB.PID, Status: ProgramStatus.Waiting));
        }

        public void PollWaiting(IWaitable waitable, int tickCount)
        {
            var pollResult = waitable.Poll(tickCount);
            if (pollResult.Count > 0)
            {
                kernel.Log(LogCatalog.ProcessesWakingUp(pollResult, tickCount, waitable));
            }
            foreach (var PCB in pollResult)
            {
                kernel.Request(new ProcessRequest.SetStatus(PID: PCB.PID, Status: ProgramStatus.Ready));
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