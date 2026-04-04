namespace VM
{
    public class TrapManager(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;
        private static readonly Random rng = new();

        private static void Output(string message) => Console.WriteLine(message);

        public IKernelResult HandleRequest(TrapRequest request)
        {
            var result = HandleTrap(request.PCB, request.CpuIndex, request.Interrupt);
            return result;
        }

        public IKernelResult HandleTrap(PCB PCB, int cpuIndex, INTRPT interrupt)
        {
            kernel.Log(LogCatalog.TrapInvoked(cpuIndex, PCB, interrupt));
            switch (interrupt)
            {
                case INTRPT.Halt:
                    kernel.Request(new ProcessRequest.SetStatus(PCB: PCB, Status: ProgramStatus.Terminated));
                    break;
                case INTRPT.Fork:
                    kernel.Request(new ProcessRequest.Fork(PCB, cpuIndex));
                    break;
                case INTRPT.Wait:
                    kernel.Request(new ProcessRequest.Wait(PCB: PCB, CpuIndex: cpuIndex));
                    break;
                case INTRPT.Exit:
                    PCB.ExitCode = PCB.registers.Z;
                    kernel.Request(new ProcessRequest.Exit(PCB: PCB));
                    kernel.Log(LogCatalog.Exit(PCB, PCB.ExitCode));
                    break;
                case INTRPT.SemInit:
                    var initialCount = PCB.registers.R0;
                    kernel.Request(new IPCRequest.CreateSemaphore(initialCount));
                    break;
                case INTRPT.SemWait:
                    break;
                case INTRPT.SemSignal:
                    break;
                case INTRPT.MutexInit:
                    break;
                case INTRPT.MutexLock:
                    break;
                case INTRPT.MutexUnlock:
                    break;
                case INTRPT.ShmOpen:
                    break;
                case INTRPT.MMap:
                    break;
                case INTRPT.ShmDt:

                    break;
                case INTRPT.ShmUnlink:
                    break;
                case INTRPT.Print0:
                    Output($"The result of register 0 is {PCB.registers.R0}");
                    break;
                case INTRPT.Print1:
                    Output($"The result of register 1 is {PCB.registers.R1}");
                    break;
                case INTRPT.Print2:
                    Output($"The result of register 2 is {PCB.registers.R2}");
                    break;
                case INTRPT.Print3:
                    Output($"The result of register 3 is {PCB.registers.R3}");
                    break;
                case INTRPT.Print4:
                    Output($"The result of register 4 is {PCB.registers.R4}");
                    break;
                case INTRPT.Print5:
                    Output($"The result of register 5 is {PCB.registers.R5}");
                    break;
                case INTRPT.IOSimulation:
                    IOSimulation(PCB);
                    break;
                case INTRPT.QueueLevelOutput:
                    Output($"PID {PCB.PID} current queue level: {PCB.QueueLevel}");
                    kernel.Request(new ProcessRequest.SetStatus(PCB: PCB, Status: ProgramStatus.Ready));
                    break;
                case INTRPT.Sleep:
                    PCB.WakeupTime = PCB.registers.R0 + kernel.TickCount();
                    kernel.Request(new IORequest.Sleep(PCB: PCB));
                    break;
                default:
                    kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidTrap, Timestamp: kernel.TickCount(), Message: $"Loading unknown interrupt: {interrupt}", PID: PCB.PID));
                    break;
            }

            return KernelResult.Ok();
        }

        private void IOSimulation(PCB PCB)
        {
            PCB.registers.R1 += 1; //increment total cpu count
            PCB.registers.R3 -= 1; //decrement remaining cpu time
            var R3 = PCB.registers.R3;
            var R4 = PCB.registers.R4;
            var R5 = PCB.registers.R5;
            var random = rng.Next(1, R4 + R5 + 1);
            
            if (R3 > 0)
            {
                PCB.registers.PC -= Interpreter.InstructionSize; //repeat instruction until cpu time is up
            }

            if (random > R4)
            {
                //Output($"Process {PCB.PID} rolled {random} (expected ratio of {R4}:{R5}) | IO Instruction #{++PCB.registers.R2,-5} | CPU Instruction #{PCB.registers.R1,-5} | Instructions Remaining #{PCB.registers.R3,-5}");
                kernel.Request(new ProcessRequest.SetStatus(PCB: PCB, Status: ProgramStatus.Ready));
            }
        }

    }
}