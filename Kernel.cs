//for baseTimeQuantum in [10, 20, 30]:
//for ratio in [1:2, 1:3, 1:4]:
// for programSize in [SM, MED, LG]:
//for bound in [CPU, IO]:
//run simulation of multilevel queue
//(small is 1200) 1
//(medium is ---) 10
//(large is ---)  100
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
        public event Action? ReportIdle;

        public readonly Action Reboot;

        public Kernel(MainMemory memory, CPU[] cpu, ISystemClock systemClock, Action Reboot)
        {
            this.cpu = cpu;
            this.systemClock = systemClock;
            this.Reboot = Reboot;
            
            scheduler = new(this, cpu.Length);
            dispatcher = new(cpu, (PCB PCB) => Request(new ProcessRequest(Operation: ProcessOperation.SetStatus, PCB: PCB, Status: ProgramStatus.Ready)));
            processManager = new(this);
            loaderManager = new(this);
            memoryManager = new(this, memory);
            executionManager = new(this, cpu);
            diagnosticsManager = new(this);
            trapManager = new(this);
            ioManager = new(this);

            SetEventSubscriptions();
        }

        private void SetEventSubscriptions()
        {
            systemClock.TickOccurred += Tick;
            processManager.PCBTerminating += dispatcher.SaveContextForTerminatingPCB;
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

        public void ReportIfIdle(int processCount)
        {
            if (processCount > 0)
                return;
            ReportIdle?.Invoke();
        }


        //CPU API
        public void EnterKernelMode(PCB PCB, int i) => dispatcher.EnterKernelMode(PCB, i);
        public void EnterUserMode(PCB PCB, int i) => dispatcher.EnterUserMode(PCB, i);

       
        //SystemClock API
        public int TickCount() => systemClock.TickCount;


        //from quant experiment
        public void DisableGantt() => diagnosticsManager.TrackTickInfo = false;

        public void SetRegister(int cpuIndex, int reg, int value)
        {
            cpu[cpuIndex].SetRegister(reg, value);
        }
        public static void LS()
        {
            foreach (var file in Directory.GetFiles(".", "*.osx"))
            {
                Console.WriteLine(Path.GetFileName(file));
            }
        }

        public IKernelResult Request(IKernelRequest request)
        {
            return request switch
            {
                MemoryRequest r => HandleMemoryRequest(r),
                ProcessRequest r => HandleProcessRequest(r),
                IORequest r => HandleIORequest(r),
                SchedulerRequest r => HandleSchedulerRequest(r),
                TrapRequest r => HandleTrapRequest(r),
                DiagnosticsRequest r => HandleDiagnosticsRequest(r),
                LoaderRequest r => HandleLoaderRequest(r),
                _ => throw new NotSupportedException()
            };
        }

        private MemoryResult HandleMemoryRequest(MemoryRequest request) => memoryManager.HandleRequest(request);
        private ProcessResult HandleProcessRequest(ProcessRequest request) => processManager.HandleRequest(request);
        private IOResult HandleIORequest(IORequest request) => ioManager.HandleRequest(request);
        private KernelResult HandleSchedulerRequest(SchedulerRequest request) => scheduler.HandleRequest(request);
        private KernelResult HandleTrapRequest(TrapRequest request) => trapManager.HandleRequest(request);
        private KernelResult HandleDiagnosticsRequest(DiagnosticsRequest request) => diagnosticsManager.HandleRequest(request);
        private KernelResult HandleLoaderRequest(LoaderRequest request) => loaderManager.HandleRequest(request);
    }
}
