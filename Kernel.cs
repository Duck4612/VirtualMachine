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
        private readonly SystemClock systemClock;

        public readonly ProcessManager processManager;
        private readonly LoaderManager loaderManager;
        private readonly MemoryManager memoryManager;
        private readonly ExecutionManager executionManager;
        private readonly DiagnosticsManager diagnosticsManager;
        private readonly TrapManager trapManager;
        private readonly Scheduler scheduler;
        private readonly Dispatcher dispatcher;

        public readonly Action Reboot;

        public Kernel(MainMemory memory, CPU[] cpu, SystemClock systemClock, Action Reboot)
        {
            this.cpu = cpu;
            this.systemClock = systemClock;
            this.Reboot = Reboot;
            
            scheduler = new(this, cpu.Length, GetNextReady);
            dispatcher = new(cpu, (PCB PCB) => SetStatus(PCB, ProgramStatus.Running), RecordTimeslice);
            processManager = new(this);
            loaderManager = new(this, memory.Write);
            memoryManager = new(this, memory);
            executionManager = new(this, cpu);
            diagnosticsManager = new(this);
            trapManager = new(this, (int cpuIndex, Reg reg) => cpu[cpuIndex].GetRegister((int)reg));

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
            for (int i = 0; i < cpu.Length; i++)
            {
                var nextPCB = scheduler.Select(i);
                dispatcher.ContextSwitch(nextPCB, i);
                executionManager.Execute(nextPCB, i);
            }
            diagnosticsManager.RecordTickInfo(processManager.RecordTickInfo(tickCount));
            for (int i = 0; i < cpu.Length; i++)
            {
                scheduler.CheckPreemption(i);
            }
            processManager.ReapProcesses();
        }

        //Scheduler API
        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm) => scheduler.SetSchedulingAlgorithm(algorithm);
        public void ProcessFinishedTimeslice(PCB PCB) => scheduler.CheckQueueLevel(PCB);

        //CPU API
        public void EnterKernelMode(int i) => cpu[i].EnterKernelMode();
        public void EnterUserMode(int i) => cpu[i].EnterUserMode();


        //MemoryManager API
        public void WriteToMemory(int address, byte value) => memoryManager.WriteToMemory(address, value);
        public byte ReadFromMemory(int address) => memoryManager.ReadFromMemory(address);
        public bool AllocateMemory(int lowerBound, int upperBound) => memoryManager.AllocateMemory(lowerBound, upperBound);
        public bool AllocateMemoryForFork(PCB parent, out (int, int) bounds) => memoryManager.AllocateMemoryForFork(parent, out bounds);
        public bool CopyMemory((int, int) copyFrom, (int, int) copyTo, int PID = 0) => memoryManager.CopyMemory(copyFrom, copyTo, PID);
        public void FreeMemory(int lowerBound, int upperBound) => memoryManager.FreeMemory(lowerBound, upperBound);

        //SystemClock API
        public int TickCount() => systemClock.TickCount;

        //TrapManager API
        public void HandleTrap(PCB PCB, int cpuIndex, INTRPT interrupt) => trapManager.HandleTrap(PCB, cpuIndex, interrupt);


        //ProcessManager API
        public PCB RegisterPCB(LoadInfo loadInfo) => processManager.RegisterPCB(loadInfo, TickCount());
        public PCB GetNextJob() => processManager.GetNextJob();
        public PCB GetNextReady(int i) => processManager.GetNextReady(i);
        public void SetStatus(PCB PCB, ProgramStatus status) => processManager.SetStatus(PCB, status);
        public void Fork(PCB PCB, int cpuIndex) => cpu[cpuIndex].SetRegister((int)Reg.Z, processManager.Fork(PCB));
        public void TerminationTrapResult(int i, PCB PCB, ExecutionResult result) => executionManager.HandleExecutionResult(i, PCB, result);
        public void Exit(PCB PCB, int exitCode) => processManager.Exit(PCB, exitCode);
        public void ProcessFault(PCB PCB, ErrorCode fault, string? errorMessage) => processManager.KillProcess(PCB, fault, errorMessage);
        public void WaitForChild(PCB parent) => processManager.Wait(parent);


        //DiagnosticsManager API
        public void LogError(ErrorCode errorCode, int PID = 0, string? message = null) => diagnosticsManager.LogError(errorCode, PID, message);
        public void Log(LogInfo logInfo) => diagnosticsManager.Log(logInfo);

        public string MemoryDump(int lower, int upper) => diagnosticsManager.DumpMemoryRange(lower, upper);
        public void CoreDump(PCB PCB, VerboseLevel level = VerboseLevel.Detailed) => diagnosticsManager.CoreDump(PCB, level);
        public void ErrorDump(PCB PCB) => diagnosticsManager.ErrorDump(PCB);
        public void ErrorDump() => diagnosticsManager.ErrorDump();
        public void RecordTimeslice(PCB PCB, int cpuIndex) => diagnosticsManager.RecordTimeslice(PCB, cpuIndex);
        public void RecordSchedulingStats(PCB PCB) => diagnosticsManager.RecordSchedulingStats(PCB);
        public void DisplayVerboseSettings() => diagnosticsManager.DisplayVerboseSettings();
        public void EnableVerboseFlag(VerboseFlags flag) => diagnosticsManager.EnableFlag(flag);
        public void DisableVerboseFlag(VerboseFlags flag) => diagnosticsManager.DisableFlag(flag);
        public void SetVerboseLevel(VerboseLevel level) => diagnosticsManager.SetVerboseLevel(level);
        public void PrintGanttChart() => diagnosticsManager.GanttChart();
        public void ClearGanttRecords() => diagnosticsManager.ClearGanttRecords();
        public void PrintSchedulingStats() => diagnosticsManager.SchedulingStats();
        public void ClearSchedulingRecords() => diagnosticsManager.ClearSchedulingRecords();
        


        //LoaderManager API
        public void SubmitPrograms(List<(string path, int arrival)> programs) => loaderManager.SubmitPrograms(programs);
        public void LS() => loaderManager.LS();
    }
}