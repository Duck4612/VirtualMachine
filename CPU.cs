namespace VM
{
    public class CPU
    {
        private readonly Interpreter interpreter;
        private const int instructionSize = 6;
        private readonly int[] _registers = new int[Registers.Length];
        private readonly Registers Registers;

        public CPU(MainMemory memory)
        {
            int read(int address) => Read(address);
            void write(int address, int value) => Write(address, value);
            var regAccess = new RegisterAccess(read, write);
            Registers = new Registers(regAccess);

            interpreter = new Interpreter(this, 
                pc => memory.Read(pc + Registers.BR), 
                (pc, value) => memory.Write(pc + Registers.BR, value)
            );
        }

        private int Read(int address) => _registers[address];
        private void Write(int address, int value) => _registers[address] = value;


        public int ModeBit { get; set; } = 1; //1 = user mode, 0 = kernel mode


        public void EnterKernelMode() => ModeBit = 0;
        public void EnterUserMode() => ModeBit = 1;

        public void SetRegister(byte regID, int value) => Registers[(Reg)regID] = value;
        public void SetRegister(Reg regID, int value) => Registers[regID] = value;
        public int GetRegister(int regID) => Registers[(Reg)regID];
        public int GetRegister(Reg regID) => Registers[regID];

        public void IncrementPC(int value) => Registers.PC += value;

        public ExecutionResult Execute()
        {
            ExecutionResult result = interpreter.Interpret();
            IncrementPC(instructionSize);
            return result;
        }

        public void LoadContext(Registers newRegisters)
        {
            for (int i = 0; i < Registers.Length; i++)
            {
                Registers[(Reg)i] = newRegisters[(Reg)i];
            }
        }

        public void SaveContext(Registers registersToSaveTo)
        {
            for (int i = 0; i < Registers.Length; i++)
            {
                registersToSaveTo[(Reg)i] = Registers[(Reg)i];
            }
        }
    }
}