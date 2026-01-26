namespace VM
{
    public class VirtualMachine
    {
        public VirtualMachine(CPU cpu, MainMemory memory, Loader loader, Interpreter interpreter)
        {
            Cpu = cpu;
            Memory = memory;
            Loader = loader;
            Interpreter = interpreter;
        }

        public CPU Cpu { get; }
        public MainMemory Memory { get; }
        public Loader Loader { get; }
        public Interpreter Interpreter { get; }
    }
}