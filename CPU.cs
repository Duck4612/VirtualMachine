namespace VM
{
    public class CPU
    {
        private readonly MainMemory memory;
        private readonly Interpreter interpreter;
        private const int instructionSize = 6;
        private Registers Registers = new();
        public CPU(MainMemory memory)
        {
            this.memory = memory;
            interpreter = new Interpreter(this, (int pc) => memory.Read(pc + Registers.BR), (int pc, byte value) => memory.Write(pc + Registers.BR, value)); //make pc logical instead of physical
        }

        
        public int ModeBit { get; set; } = 1; //1 = user mode, 0 = kernel mode


        public void EnterKernelMode() => ModeBit = 0;
        public void EnterUserMode() => ModeBit = 1;

        public void SetRegister(int regID, int value) => Registers[regID] = value;

        public int GetRegister(int regID) => Registers[regID];

        public void IncrementPC(int value) => Registers.PC += value;

        public ExecutionResult Execute()
        {
            ExecutionResult result = interpreter.Interpret();
            IncrementPC(instructionSize);
            return result;
        }

        public void LoadContext(Registers newRegisters)
        {
            Registers = new(newRegisters);
        }

        public Registers SaveContext()
        {
            return new(Registers);
        }
    }
}