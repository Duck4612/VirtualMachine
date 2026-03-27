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
        private static IOResult Ok() => new(true);
        private static IOResult Fail(string error) => new(false, error);
        public IOResult HandleRequest(IORequest request)
        {
            switch (request.Operation)
            {
                case IOOperation.Wait:
                {
                    if (request.PCB == PCB.Null || request.Waitable == null)
                        return Fail("Invalid Wait request");

                    Wait(request.PCB, request.Waitable);
                    return Ok();
                }
                case IOOperation.Sleep:
                {
                    if (request.PCB == PCB.Null)
                        return Fail("Invalid Sleep request");

                    Wait(request.PCB, Sleeper);
                    return Ok();
                }
                default:
                    return Fail($"Unknown IO operation: {request.Operation}");
            }
        }



        public void ConnectWaitable(IWaitable waitable)
        {
            waitables.Add(waitable);
        }

        public void Wait(PCB PCB, IWaitable waitingOn)
        {
            waitingOn.Add(PCB);
            kernel.Request(new ProcessRequest(Operation: ProcessOperation.SetStatus, PCB: PCB, Status: ProgramStatus.Waiting));
        }

        public void PollWaiting(IWaitable waitable, int tickCount)
        {
            var pollResult = waitable.Poll(tickCount);
            
            var logInfo = LogCatalog.ProcessesWakingUp(pollResult, tickCount, waitable);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
            foreach (var PCB in pollResult)
            {
                kernel.Request(new ProcessRequest(Operation: ProcessOperation.SetStatus, PCB: PCB, Status: ProgramStatus.Ready));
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