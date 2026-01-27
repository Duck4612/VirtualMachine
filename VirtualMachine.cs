namespace VM
{
    public class VirtualMachine
    {
        public VirtualMachine()
        {
            Memory = new MainMemory();
            Cpu = new CPU(Memory);
            Loader = new Loader(Memory);
            var pcb = Memory.RegisterProgram(1, 0, 0, false);
            Memory.SetProgramStatus(pcb.PID, ProgramStatus.Ready);
            Interpreter = new Interpreter(Cpu, Memory);
            Shell = new VM(Memory, Loader, Interpreter);
        }

        public CPU Cpu { get; }
        public MainMemory Memory { get; }
        public Loader Loader { get; }
        public Interpreter Interpreter { get; }
        public IShell Shell { get; set; }

        public void Initialize()
        {
            Shell.Run();
        }
    }
}
