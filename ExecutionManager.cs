namespace VM
{
    public class ExecutionManager
    {
        private readonly Kernel kernel;

        private readonly CPU[] cpu;
        public ExecutionManager(Kernel kernel, CPU[] cpu)
        {
            this.kernel = kernel;
            this.cpu = cpu;
        }

        public void Execute(PCB PCB, int i)
        {
            if (PCB == PCB.Null)
                return;
            var result = cpu[i].Execute();
            HandleExecutionResult(i, PCB, result);
        }

        public void HandleExecutionResult(int cpuIndex, PCB PCB, ExecutionResult result)
        {
            switch (result)
            {
                case ExecutionResult.Continue:
                    break;
                case ExecutionResult.Trap t:
                    kernel.EnterKernelMode(PCB, cpuIndex); //switch to kernel mode
                    kernel.Request(new TrapRequest(t.Interrupt, PCB, cpuIndex));
                    kernel.EnterUserMode(PCB, cpuIndex); //switch back to user mode
                    break;
                case ExecutionResult.Fault f:
                    kernel.EnterKernelMode(PCB, cpuIndex); //switch to kernel mode
                    var errorInfo = new ErrorInfo(ErrorCode: f.Error, Timestamp: kernel.TickCount(), Message: f.Message, PID: PCB.PID);
                    kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                    kernel.Request(new ProcessRequest(Operation: ProcessOperation.Terminate, PCB: PCB, CpuIndex: cpuIndex));
                    break;
            }
        }
    }
}