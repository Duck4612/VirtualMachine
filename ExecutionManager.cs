using System;
using static System.Net.Mime.MediaTypeNames;

public class ExecutionManager
{
    //RunPrograms()

    //Handling ExecutionResult

    //Calling dispatcher

    //CPU state transitions

    //Updating status
    private readonly Kernel kernel;
    private readonly Scheduler scheduler;
    private readonly Dispatcher dispatcher;
    private PCB[] nextPCB;
    private readonly PCB[] loadedPCB;
    private readonly CPU[] cpu;
    public ExecutionManager(Kernel kernel, Scheduler scheduler, Dispatcher dispatcher, CPU[] cpu)
	{
        this.kernel = kernel;
        this.scheduler = scheduler;
        this.dispatcher = dispatcher;
        this.cpu = cpu;
        nextPCB = new PCB[cpu.Length];
        loadedPCB = new PCB[cpu.Length];
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            loadedPCB[i] = PCB.Null;
        }
    }

    private void LogError(ErrorCode errorCode, int PID = 0) => kernel.LogError(errorCode, PID);

    public void Schedule(int tickCount)
    {
        for (int i = 0; i < loadedPCB.Length; i++)
        {
            if (loadedPCB[i].status == ProgramStatus.Running)
            {
                UpdateCPUTime(loadedPCB[i], tickCount);
            }
        }

        nextPCB = scheduler.NextProcess(loadedPCB, kernel.GetNextReady, tickCount);
    }

    private void UpdateCPUTime(PCB pcb, int tickCount)
    {
        //pcb.cpuTime += tickCount - lastScheduledTime;
        //pcb.lastScheduledTime = tickCount;
    }

    public void Dispatch()
    {
        for (int i = 0; i < cpu.Length; i++)
        {
            if (loadedPCB[i] != nextPCB[i])
            {
                if (loadedPCB[i] != PCB.Null)
                {
                    
                }
                kernel.LogScheduler($"Switching {loadedPCB[i].PID} -> {nextPCB[i].PID}");
                dispatcher.ContextSwitch(cpu[i], nextPCB[i], loadedPCB[i]);
                loadedPCB[i] = nextPCB[i];

                if (loadedPCB[i] != PCB.Null)
                {
                    loadedPCB[i].LastStartRunTime = kernel.TickCount();
                    kernel.SetStatus(loadedPCB[i], ProgramStatus.Running);
                }
            }
        }
    }

    public void Execute()
    {
        for (int i = 0; i < cpu.Length; i++)
        {
            if (loadedPCB[i] == PCB.Null)
            {
                continue; // No process loaded on this CPU
            }

            var result = cpu[i].Execute();
            HandleExecutionResult(i, result);
        }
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
                kernel.ProcessFault(loadedPCB[i], f.Error);
                kernel.EnterUserMode(i); //switch back to user mode
                break;
        }
    }
}
