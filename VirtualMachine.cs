namespace VM
{
    public class VirtualMachine
    {
        public VirtualMachine()
        {
            Memory = new MainMemory();
            Cpu = new CPU[1];

            for (int i = 0; i < Cpu.Length; i++)
            {
                Cpu[i] = new CPU(Memory);
            }

            SystemClock = new SystemClock();
            kernel = new Kernel(Memory, Cpu, SystemClock, Reboot);
            Shell = new VM(kernel);
        }

        public CPU[] Cpu { get; }
        public MainMemory Memory { get; }
        public SystemClock SystemClock { get; set; }
        public Kernel kernel { get; set; }
        public IShell Shell { get; set; }

        public void Initialize()
        {
            Console.WriteLine("VM starting...");
            SystemClock.Start();
            Console.WriteLine("System clock started.");
            Shell.Run();
        }

        private void Reboot()
        {
            kernel = new Kernel(Memory, Cpu, SystemClock, Reboot);
            Shell = new VM(kernel);
            SystemClock.TickCount = 0;
            Initialize();
        }
    }
}