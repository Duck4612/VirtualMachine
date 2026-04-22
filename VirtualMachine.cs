namespace VM
{
    public class VirtualMachine
    {
        public VirtualMachine()
        {
            Memory = new MainMemory();
            Cpu = new CPU[2];
            SystemClock = new SystemClock();
            MMU = new MMU();

            Kernel = new Kernel(Memory, Cpu, MMU, SystemClock, Reboot);
            KernelFacade = new KernelFacade(Kernel);
            Shell = new VMShell(KernelFacade);
        }

        public CPU[] Cpu { get; set; }
        public MainMemory Memory { get; set; }
        public ISystemClock SystemClock { get; set; }
        public Kernel Kernel { get; set; }
        public KernelFacade KernelFacade { get; set; }
        public IShell Shell { get; set; }
        public MMU MMU;

        public void Initialize()
        {
            Console.WriteLine("VM starting...");
            SystemClock.Start();
            Console.WriteLine("System clock started.");
            Shell.Run();
        }

        private void Reboot()
        {
            SystemClock.Stop();
            Console.WriteLine("Rebooting...\n");
            SetupKernel();
            Initialize();
        }

        private void SetupKernel()
        {
            Memory = new MainMemory();
            Cpu = new CPU[1];
            SystemClock = new SystemClock();
            MMU = new MMU();

            Kernel = new Kernel(Memory, Cpu, MMU, SystemClock, Reboot);
            KernelFacade = new KernelFacade(Kernel);
            Shell = new VMShell(KernelFacade);
        }
    }
}