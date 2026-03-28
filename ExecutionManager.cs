namespace VM
{
    public class ExecutionManager(Kernel kernel, CPU[] cpu)
    {
        private readonly Kernel kernel = kernel;
        private readonly CPU[] cpu = cpu;

        public void Execute(PCB PCB, int i)
        {
            if (PCB == PCB.Null)
                return;
            var result = cpu[i].Execute();
            HandleExecutionResult(i, PCB, result);
        }

        public void HandleExecutionResult(int cpuIndex, PCB PCB, ExecutionResult result)
        {
            if (result.Interrupt != null)
            {
                kernel.EnterKernelMode(PCB, cpuIndex);
                kernel.Request(new TrapRequest((INTRPT)result.Interrupt, PCB, cpuIndex));
                kernel.EnterUserMode(PCB, cpuIndex);
            }
            else if (result.Error != null)
            {
                kernel.EnterKernelMode(PCB, cpuIndex);
                var errorInfo = new ErrorInfo(ErrorCode: (ErrorCode)result.Error, Timestamp: kernel.TickCount(), Message: result.Message, PID: PCB.PID);
                kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
                kernel.Request(new ProcessRequest.Terminate(PCB: PCB));
            }
        }
    }
}