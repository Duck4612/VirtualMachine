
//Centralize PCB + queues inside Kernel
//Wire execution loop + ExecutionResult handling
//Attach Shell as a frontend

using System.Collections.Generic;
using System.Security.Cryptography;

public class Kernel
{
    private readonly MainMemory memory;
    private readonly CPU[] cpu;
    private readonly SystemClock systemClock;

    private readonly Loader loader;
    private readonly Scheduler scheduler;
    private readonly Dispatcher dispatcher;

    public readonly ProcessManager processManager;
    public readonly LoaderManager loaderManager;
    public readonly MemoryManager memoryManager;
    public readonly ExecutionManager executionManager;
    public readonly DiagnosticsManager diagnosticsManager;
    public readonly TrapManager trapManager;

    public Kernel(MainMemory memory, CPU[] cpu, SystemClock systemClock)
	{
        this.memory = memory;
        this.cpu = cpu;
        this.systemClock = systemClock;

        systemClock.TickOccurred += Tick;

        loader = new();
        scheduler = new();
        dispatcher = new();

        processManager = new(this);
        loaderManager = new(this, loader);
        memoryManager = new(this, memory);
        executionManager = new(this, scheduler, dispatcher, cpu);
        diagnosticsManager = new(this);
        trapManager = new(this, (int cpuIndex, Reg reg) => cpu[cpuIndex].GetRegister((int)reg));
    }

    private bool verbose = false;


    //Error management
    public void Tick(int tickCount)
    {
        loaderManager.AdmitArrivals(tickCount);
        loaderManager.LoadJobQueue();
        executionManager.Schedule(tickCount);
        executionManager.Dispatch();
        executionManager.Execute();
        systemClock.IncrementTick();
    }

    public void EnableVerboseMode() => verbose = true;
    public void DisableVerboseMode() => verbose = false;

    //CPU API
    public void EnterKernelMode(int i) => cpu[i].EnterKernelMode();
    public void EnterUserMode(int i) => cpu[i].EnterUserMode();


    //MemoryManager API
    public void WriteToMemory(int address, byte value) => memoryManager.WriteToMemory(address, value);
    public byte ReadFromMemory(int address) => memoryManager.ReadFromMemory(address);
    public bool AllocateMemory(int lowerBound, int upperBound) => memoryManager.AllocateMemory(lowerBound, upperBound);
    public bool AllocateMemoryForFork(PCB parent, out (int, int) bounds) => memoryManager.AllocateMemoryForFork(parent, out bounds);
    public void CopyMemory((int,int) copyFrom, (int,int) copyTo) => memoryManager.CopyMemory(copyFrom, copyTo);
    public void FreeMemory(int lowerBound, int upperBound) => memoryManager.FreeMemory(lowerBound, upperBound);

    //SystemClock API
    public int TickCount() => systemClock.TickCount;

    //TrapManager API
    public void HandleTrap(PCB PCB, int cpuIndex, INTRPT? interrupt = null) => trapManager.HandleTrap(PCB, cpuIndex, interrupt);


    //ProcessManager API
    public void RegisterPCB(LoadInfo loadInfo) => processManager.RegisterPCB(loadInfo);
    public PCB GetNextJob() => processManager.GetNextJob();
    public PCB GetNextReady() => processManager.GetNextReady();
    public string PathFromPID(int PID) => processManager.GetProgramPath(PID);
    public void SetStatus(PCB PCB, ProgramStatus status) => processManager.SetStatus(PCB, status);
    public PCB PCBFromProgramName(string name) => processManager.PCBFromName(name);
    public void Fork(PCB PCB, int cpuIndex) => cpu[cpuIndex].SetRegister((int)Reg.Z, processManager.Fork(PCB));
    public void TerminationTrapResult(int i, ExecutionResult result) => executionManager.HandleExecutionResult(i, result);
    public void Exit(PCB PCB, int exitCode) => processManager.Exit(PCB, exitCode);
    


    //DiagnosticsManager API
    public void LogError(ErrorCode errorCode, int PID = 0) => diagnosticsManager.LogError(errorCode, PID);
    public void VerboseLog(string message) { if (verbose) diagnosticsManager.VerboseLog(message); }
    public void PCBVerboseLog(PCB PCB, string message) { if (PCB.verbose) diagnosticsManager.VerboseLog(message); }
    public void PrintTime() => diagnosticsManager.PrintTime();
    public void CoreDump(PCB PCB) => diagnosticsManager.CoreDump(PCB);
    public void ErrorDump(PCB PCB) => diagnosticsManager.ErrorDump(PCB);
    public void ErrorDump() => diagnosticsManager.ErrorDump();


    //LoaderManager API
    public void SubmitPrograms(List<(string path, int arrival, bool verbose)> programs) => loaderManager.SubmitPrograms(programs);
    public void LS() => loaderManager.LS();
}
