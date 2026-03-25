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
        private readonly Sleep Sleeper = new();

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
            
            scheduler = new(this, cpu.Length, GetNextReady);
            dispatcher = new(cpu, (PCB PCB) => SetStatus(PCB, ProgramStatus.Running));
            processManager = new(this);
            loaderManager = new(this, WriteToMemory);
            memoryManager = new(this, memory);
            executionManager = new(this, cpu);
            diagnosticsManager = new(this);
            trapManager = new(this);
            ioManager = new(this);
            ioManager.ConnectWaitable(Sleeper);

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

        //IOManager API
        public void Sleep(PCB PCB) => ioManager.Wait(PCB, Sleeper);
        public void WaitEvent(PCB PCB, IWaitable waitable) => ioManager.Wait(PCB, waitable);

        //Scheduler API
        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm) => scheduler.SetSchedulingAlgorithm(algorithm);
        public void ProcessFinishedTimeslice(PCB PCB) => scheduler.CheckQueueLevel(PCB);
        public void ScheduleDetails() => scheduler.ScheduleDetails();

        //CPU API
        public void EnterKernelMode(PCB PCB, int i) => dispatcher.EnterKernelMode(PCB, i);
        public void EnterUserMode(PCB PCB, int i) => dispatcher.EnterUserMode(PCB, i);



        //MemoryManager API
        public void WriteToMemory(int address, byte value) => memoryManager.WriteToMemory(address, value);
        public byte ReadFromMemory(int address) => memoryManager.ReadFromMemory(address);
        public bool AllocateMemory(int lowerBound, int upperBound) => memoryManager.AllocateMemory(lowerBound, upperBound);
        public bool AllocateMemoryForFork(PCB parent, out (int, int) bounds) => memoryManager.AllocateMemoryForFork(parent, out bounds);
        public bool CopyMemory((int, int) copyFrom, (int, int) copyTo, int PID = 0) => memoryManager.CopyMemory(copyFrom, copyTo, PID);
        public void FreeMemory(int lowerBound, int upperBound) => memoryManager.FreeMemory(lowerBound, upperBound);

        //SystemClock API
        public int TickCount() => systemClock.TickCount;


        //ProcessManager API
        public PCB RegisterPCB(LoadInfo loadInfo) => processManager.RegisterPCB(loadInfo, TickCount());
        public PCB GetNextJob() => processManager.GetNextJob();
        public PCB GetNextReady(int i) => processManager.GetNextReady(i);
        public void SetStatus(PCB PCB, ProgramStatus status) => processManager.SetStatus(PCB, status);
        public void Fork(PCB PCB, int cpuIndex) => cpu[cpuIndex].SetRegister((int)Reg.Z, processManager.Fork(PCB));
        public void Exit(PCB PCB, int exitCode) => processManager.Exit(PCB, exitCode);
        public void ProcessFault(PCB PCB, ErrorCode fault, string? errorMessage) => processManager.KillProcess(PCB, fault, errorMessage);
        public void WaitForChild(PCB parent) => processManager.Wait(parent);
        public ProcessQueue[] QueueDump() => processManager.QueueDump();


        //DiagnosticsManager API
        public Dictionary<int, SchedulingStats> GetSchedulingStats() => diagnosticsManager.GetSchedulingStats();
        public void LogError(ErrorCode errorCode, int PID = 0, string? message = null) => diagnosticsManager.LogError(errorCode, PID, message);
        public void Log(LogInfo logInfo) => diagnosticsManager.Log(logInfo);
        public void MemoryDump(PCB PCB) => diagnosticsManager.MemoryDump(PCB);
        public void CoreDump(PCB PCB, VerboseLevel level = VerboseLevel.Detailed) => diagnosticsManager.CoreDump(PCB, level);
        public void ErrorDump(PCB PCB) => diagnosticsManager.ErrorDump(PCB);
        public void ErrorDump() => diagnosticsManager.ErrorDump();
        public void RecordSchedulingStats(PCB PCB) => diagnosticsManager.RecordSchedulingStats(PCB);
        public void DisplayVerboseSettings() => diagnosticsManager.DisplayVerboseSettings();
        public void EnableVerboseFlag(VerboseFlags flag) => diagnosticsManager.EnableFlag(flag);
        public void DisableVerboseFlag(VerboseFlags flag) => diagnosticsManager.DisableFlag(flag);
        public void SetVerboseLevel(VerboseLevel level) => diagnosticsManager.SetVerboseLevel(level);
        public void PrintGanttChart() => diagnosticsManager.GanttChart();
        public void ClearGanttRecords() => diagnosticsManager.ClearGanttRecords();
        public void PrintSchedulingStats() => diagnosticsManager.SchedulingStats();
        public void ClearSchedulingRecords() => diagnosticsManager.ClearSchedulingRecords();
        public void DebugDump() => diagnosticsManager.DebugDump();
        public void DisableGantt() => diagnosticsManager.TrackTickInfo = false;
        public string MLQDebug()
        {
            var avgRemaining = processManager.processTable.Values.Select(pcb => pcb.registers.R3).Average();
            return $"Average ticks remaining: {avgRemaining}";
        }

        //LoaderManager API
        public void SubmitPrograms(List<(string path, int arrival)> programs) => loaderManager.SubmitPrograms(programs);
        public void LS() => loaderManager.LS();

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
