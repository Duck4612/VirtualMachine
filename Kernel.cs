namespace VM
{
    public class Kernel
    {
        private readonly CPU[] cpu;
        private readonly ISystemClock systemClock;

        public readonly ProcessManager processManager;
        private readonly LoaderManager loaderManager;
        private readonly MemoryManager memoryManager;
        private readonly ExecutionManager executionManager;
        private readonly DiagnosticsManager diagnosticsManager;
        private readonly TrapManager trapManager;
        private readonly Scheduler scheduler;
        private readonly Dispatcher dispatcher;
        private readonly IOManager ioManager;
        private readonly IPCManager ipcManager;
        public event Action? ReportIdle;

        public readonly Action Reboot;

        public Kernel(MainMemory memory, CPU[] cpu, MMU mmu, ISystemClock systemClock, Action Reboot)
        {
            this.cpu = cpu;
            this.systemClock = systemClock;
            this.Reboot = Reboot;

            for (int i = 0; i < cpu.Length; i++)
            {
                cpu[i] = new CPU(this);
            }

            scheduler = new(this, cpu.Length);
            dispatcher = new(this, cpu);
            ioManager = new(this);
            processManager = new(this);
            loaderManager = new(this);
            memoryManager = new(this, memory, mmu);
            executionManager = new(this, cpu);
            diagnosticsManager = new(this);
            trapManager = new(this);
            ipcManager = new(this);

            SetEventSubscriptions();
        }

        private void SetEventSubscriptions()
        {
            systemClock.TickOccurred += Tick;
            processManager.PCBTerminating += dispatcher.SaveContextForTerminatingPCB;
            processManager.PCBTerminating += ipcManager.UnlinkProcess;
            scheduler.ProcessPreempted += processManager.PreemptProcess;
            scheduler.ProcessPreempted += dispatcher.PreemptProcess;
        }

        public void Tick(int tickCount)
        {
            loaderManager.AdmitArrivals(tickCount);
            loaderManager.LoadJobQueue();
            PCB[] runningThisTick = new PCB[cpu.Length];
            for (int i = 0; i < cpu.Length; i++)
            {
                var nextPCB = scheduler.Select(i);
                dispatcher.ContextSwitch(nextPCB, i);
                runningThisTick[i] = nextPCB;
                executionManager.Execute(nextPCB, i);
            }
            diagnosticsManager.RecordTickInfo(processManager.RecordTickInfo(tickCount, runningThisTick));

            ioManager.HandleIO(tickCount);

            for (int i = 0; i < cpu.Length; i++)
            {
                scheduler.CheckPreemption(i);
            }
            processManager.ReapProcesses();
        }

        public void Halt()
        {
            processManager.Halt();
        }

        public void Kill(int PID)
        {
            processManager.Halt(PID);
        }

        public void ReportIfIdle() => ReportIdle?.Invoke();
        public void EnterKernelMode(PCB PCB, int i) => dispatcher.EnterKernelMode(PCB, i);
        public void EnterUserMode(PCB PCB, int i) => dispatcher.EnterUserMode(PCB, i);
        public int TickCount() => systemClock.TickCount;
        public void DisableGantt() => diagnosticsManager.TrackTickInfo = false;

        public void SetRegister(int cpuIndex, int reg, int value) => dispatcher.SetRegister(cpuIndex, reg, value);
        
        public static void LS()
        {
            foreach (var file in Directory.GetFiles("Programs", "*.asm"))
            {
                Console.WriteLine(Path.GetFileName(file));
            }

            foreach (var file in Directory.GetFiles("Programs", "*.osx"))
            {
                Console.WriteLine(Path.GetFileName(file));
            }
        }

        public KernelResult Log(LogInfo logInfo) => Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
        public KernelResult LogError(ErrorInfo errorInfo) => Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));

        public KernelResult<T> Request<T>(IKernelRequest<T> request)
        {
            return request switch
            {
                MemoryRequest r => (KernelResult<T>)(object)memoryManager.HandleRequest(r),
                ProcessRequest r => (KernelResult<T>)(object)processManager.HandleRequest(r),
                IORequest r => (KernelResult<T>)(object)ioManager.HandleRequest(r),
                SchedulerRequest r => (KernelResult<T>)(object)scheduler.HandleRequest(r),
                TrapRequest r => (KernelResult<T>)(object)trapManager.HandleRequest(r),
                DiagnosticsRequest r => (KernelResult<T>)(object)diagnosticsManager.HandleRequest(r),
                LoaderRequest r => (KernelResult<T>)(object)loaderManager.HandleRequest(r),
                IPCRequest r => (KernelResult<T>)(object)ipcManager.HandleRequest(r),
                _ => throw new NotSupportedException()
            };
        }

        public KernelResult Request(IKernelRequest request)
        {
            return request switch
            {
                MemoryRequest r => (KernelResult)memoryManager.HandleRequest(r),
                ProcessRequest r => (KernelResult)processManager.HandleRequest(r),
                IORequest r => (KernelResult)ioManager.HandleRequest(r),
                SchedulerRequest r => (KernelResult)scheduler.HandleRequest(r),
                TrapRequest r => (KernelResult)trapManager.HandleRequest(r),
                DiagnosticsRequest r => (KernelResult)diagnosticsManager.HandleRequest(r),
                LoaderRequest r => (KernelResult)loaderManager.HandleRequest(r),
                IPCRequest r => (KernelResult)(object)ipcManager.HandleRequest(r),
                _ => throw new NotSupportedException()
            };
        }
    }
}


