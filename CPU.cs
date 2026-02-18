public class CPU
{        
    public CPU(MainMemory memory)
    {
        this.memory = memory;
        interpreter = new Interpreter(this, memory.Read, memory.Write);
    }

    private Registers Registers = new();
    public int ModeBit { get; set; } = 1; //1 = user mode, 0 = kernel mode
    
    public readonly MainMemory memory;
    public readonly Interpreter interpreter;
    public void VerboseLog(string message) => System.Console.WriteLine("CPU: " + message);
    public void EnterKernelMode() => ModeBit = 0;
    public void EnterUserMode() => ModeBit = 1;

    public void SetRegister(int regID, int value) => Registers.reg[regID] = value;
       
    public int GetRegister(int regID) => Registers.reg[regID];

    public void IncrementPC(int value) => Registers.reg[(int)Reg.PC] += value;

    public ExecutionResult Execute()
    {
        ExecutionResult result = interpreter.Interpret();

        IncrementPC(6);
        return result;
    }

    public void LoadContex(Registers newRegisters)
    {
        Registers = newRegisters;
    }

    public Registers SaveContex()
    {
        return Registers;
    }
}
