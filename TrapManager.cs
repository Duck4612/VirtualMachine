using System;

public class TrapManager
{
    private readonly Kernel kernel;
    public TrapManager(Kernel kernel)
	{
        this.kernel = kernel;
    }

    private void LogError(ErrorCode errorCode, int PID = 0) => kernel.LogError(errorCode, PID);

    public void HandleTrap(PCB PCB, int cpuIndex, INTRPT? interrupt = null)
    {
        switch (interrupt)
        {
            case INTRPT.INT0:
                kernel.VerboseLog("Halting process with PID " + PCB.PID);
                kernel.TerminationTrapResult(cpuIndex, new ExecutionResult.Halt());
                break;
            case INTRPT.INT1:
                //Console.WriteLine("The result of register 1 is {0}", cpu[cpuIndex].GetRegister((int)Reg.R1));
                break;
            case INTRPT.INT10:
                Console.ReadLine();
                break;
            case null:
                kernel.LogError(ErrorCode.InvalidTrap, PCB.PID);
                break;
            default:
                kernel.LogError(ErrorCode.InvalidTrap, PCB.PID);
                Console.WriteLine("Loading unknown interrupt: {0}", interrupt);
                break;
        }
    }
}
