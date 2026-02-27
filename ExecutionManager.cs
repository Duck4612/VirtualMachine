using System;
using static System.Net.Mime.MediaTypeNames;

public class ExecutionManager
{
    private readonly Kernel kernel;


    private readonly PCB[] nextPCB;
    private readonly PCB[] loadedPCB;
    private readonly CPU[] cpu;
    public ExecutionManager(Kernel kernel, CPU[] cpu)
	{
        this.kernel = kernel;
        this.cpu = cpu;
        nextPCB = new PCB[cpu.Length];
        loadedPCB = new PCB[cpu.Length];
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            loadedPCB[i] = PCB.Null;
            nextPCB[i] = PCB.Null;
        }
    }

    public void Schedule(int tickCount)
    {
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            if (loadedPCB[i].status == ProgramStatus.Running)
            {
                UpdateCPUTime(loadedPCB[i], tickCount);
            }
            nextPCB[i] = scheduler.Select(loadedPCB[i], kernel.GetNextReady, tickCount);

            if (nextPCB[i] == loadedPCB[i])
                continue;

            kernel.LogScheduler($"Scheduling program {nextPCB[i].PID} to run on CPU {i} ({cpu.Length} total CPUs)", VerboseLevel.Debug);
        }
    }

    private void UpdateCPUTime(PCB pcb, int tickCount)
    {
        //pcb.cpuTime += tickCount - lastScheduledTime;
        //pcb.lastScheduledTime = tickCount;
    }

    public void Dispatch(int i)
    {
        if (loadedPCB[i] == nextPCB[i])
            continue;

        kernel.LogScheduler($"Switching {loadedPCB[i].PID} -> {nextPCB[i].PID}");
        Dispatcher.ContextSwitch(cpu, nextPCB, loadedPCB, i);

        if (loadedPCB[i] == PCB.Null)
            continue;

        loadedPCB[i].LastStartRunTime = kernel.TickCount();
        kernel.SetStatus(loadedPCB[i], ProgramStatus.Running);
        
    }

    public void Execute(int i)
    {

        if (loadedPCB[i] == PCB.Null)
            continue; // No process loaded on this CPU
            
        var result = cpu[i].Execute();
        HandleExecutionResult(i, result);
        
    }

    public void HandleExecutionResult(int i, ExecutionResult result)
    {
        switch(result)
        {
            case ExecutionResult.Continue:
                // Keep process on CPU
                break;
            case ExecutionResult.Block:
                kernel.RecordTimeslice(loadedPCB[i], i);
                kernel.SetStatus(loadedPCB[i], ProgramStatus.Waiting);
                loadedPCB[i] = PCB.Null; // CPU becomes idle
                break;
            case ExecutionResult.Halt:
                kernel.RecordTimeslice(loadedPCB[i], i);
                kernel.SetStatus(loadedPCB[i], ProgramStatus.Terminated);
                loadedPCB[i] = PCB.Null; 
                break;
            case ExecutionResult.Trap t:
                kernel.EnterKernelMode(i); //switch to kernel mode
                kernel.HandleTrap(loadedPCB[i], i, t.Interrupt);
                kernel.EnterUserMode(i); //switch back to user mode
                break;
            case ExecutionResult.Fault f:
                kernel.RecordTimeslice(loadedPCB[i], i);
                kernel.EnterKernelMode(i); //switch to kernel mode
                kernel.ProcessFault(loadedPCB[i], f.Error, f.Message);
                kernel.EnterUserMode(i); //switch back to user mode
                break;
        }
    }
}
