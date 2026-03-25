namespace VM
{
    public class TrapManager
    {
        private readonly Kernel kernel;
        private static readonly Random rng = new();
        public TrapManager(Kernel kernel)
        {
            this.kernel = kernel;
        }
        private static void Output(string message) => Console.WriteLine(message);

        public KernelResult HandleRequest(TrapRequest request)
        {
            var result = HandleTrap(request.PCB, request.CpuIndex, request.Interrupt);
            return result;
        }

        public KernelResult HandleTrap(PCB PCB, int cpuIndex, INTRPT interrupt)
        {
            kernel.Log(LogCatalog.TrapInvoked(cpuIndex, PCB, interrupt));
            switch (interrupt)
            {
                case INTRPT.Halt:
                    kernel.SetStatus(PCB, ProgramStatus.Terminated);
                    break;
                case INTRPT.Fork:
                    kernel.Fork(PCB, cpuIndex);
                    break;
                case INTRPT.Wait:
                    kernel.WaitForChild(PCB);
                    break;
                case INTRPT.Exit:
                    kernel.Exit(PCB, PCB.registers.Z);
                    break;
                case INTRPT.INT10:
                    Console.ReadLine();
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
                    IOSimulation(PCB, cpuIndex);
                    break;
                case INTRPT.QueueLevelOutput:
                    Output($"PID {PCB.PID} current queue level: {PCB.QueueLevel}");
                    kernel.SetStatus(PCB, ProgramStatus.Ready);
                    break;
                case INTRPT.Sleep:
                    PCB.WakeupTime = PCB.registers.R0 + kernel.TickCount();
                    kernel.Sleep(PCB);
                    break;
                default:
                    kernel.LogError(ErrorCode.InvalidTrap, PCB.PID);
                    Output($"Loading unknown interrupt: {interrupt}");
                    break;
            }

            return new BasicResult(Success: true);
        }

        private void IOSimulation(PCB PCB, int cpuIndex)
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
                kernel.SetStatus(PCB, ProgramStatus.Ready);
            }
        }

    }
}