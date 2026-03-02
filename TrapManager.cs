namespace VM
{
    public class TrapManager
    {
        private readonly Kernel kernel;
        private readonly Func<int, Reg, int> GetRegister;
        public TrapManager(Kernel kernel, Func<int, Reg, int> getRegister)
        {
            this.kernel = kernel;
            GetRegister = getRegister;
        }

        public void HandleTrap(PCB PCB, int cpuIndex, INTRPT interrupt)
        {
            kernel.Log(LogCatalog.TrapInvoked(cpuIndex, PCB, interrupt));
            switch (interrupt)
            {
                case INTRPT.Halt:
                    kernel.TerminationTrapResult(cpuIndex, PCB, new ExecutionResult.Halt("Halting process with PID " + PCB.PID));
                    break;
                case INTRPT.Fork:
                    kernel.Fork(PCB, cpuIndex);
                    break;
                case INTRPT.Wait:
                    kernel.RecordTimeslice(PCB, cpuIndex);
                    kernel.WaitForChild(PCB);
                    break;
                case INTRPT.Exit:
                    kernel.RecordTimeslice(PCB, cpuIndex);
                    kernel.Exit(PCB, GetRegister(cpuIndex, Reg.Z));
                    break;
                case INTRPT.INT10:
                    Console.ReadLine();
                    break;
                case INTRPT.Print0:
                    Console.WriteLine("The result of register 0 is {0}", GetRegister(cpuIndex, Reg.R0));
                    break;
                case INTRPT.Print1:
                    Console.WriteLine("The result of register 1 is {0}", GetRegister(cpuIndex, Reg.R1));
                    break;
                case INTRPT.Print2:
                    Console.WriteLine("The result of register 2 is {0}", GetRegister(cpuIndex, Reg.R2));
                    break;
                case INTRPT.Print3:
                    Console.WriteLine("The result of register 3 is {0}", GetRegister(cpuIndex, Reg.R3));
                    break;
                case INTRPT.Print4:
                    Console.WriteLine("The result of register 4 is {0}", GetRegister(cpuIndex, Reg.R4));
                    break;
                case INTRPT.Print5:
                    Console.WriteLine("The result of register 5 is {0}", GetRegister(cpuIndex, Reg.R5));
                    break;
                default:
                    kernel.LogError(ErrorCode.InvalidTrap, PCB.PID);
                    Console.WriteLine("Loading unknown interrupt: {0}", interrupt);
                    break;
            }
        }
    }
}