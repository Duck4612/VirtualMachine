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
            if (PCB.status != ProgramStatus.Running)
                kernel.SetStatus(PCB, ProgramStatus.Running);
            var result = cpu[i].Execute();
            HandleExecutionResult(i, PCB, result);
        }

        public void HandleExecutionResult(int i, PCB PCB, ExecutionResult result)
        {
            switch (result)
            {
                case ExecutionResult.Continue:
                    break;
                case ExecutionResult.Block:
                    kernel.RecordTimeslice(PCB, i);
                    kernel.SetStatus(PCB, ProgramStatus.Waiting);
                    break;
                case ExecutionResult.Halt:
                    kernel.RecordTimeslice(PCB, i);
                    kernel.SetStatus(PCB, ProgramStatus.Terminated);
                    break;
                case ExecutionResult.Trap t:
                    kernel.EnterKernelMode(i); //switch to kernel mode
                    kernel.HandleTrap(PCB, i, t.Interrupt);
                    kernel.EnterUserMode(i); //switch back to user mode
                    break;
                case ExecutionResult.Fault f:
                    kernel.RecordTimeslice(PCB, i);
                    kernel.EnterKernelMode(i); //switch to kernel mode
                    kernel.ProcessFault(PCB, f.Error, f.Message);
                    kernel.EnterUserMode(i); //switch back to user mode
                    break;
            }
        }
    }
}