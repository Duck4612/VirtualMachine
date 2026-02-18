using System;
using System.IO;
using System.Security.Cryptography;

public class ProcessManager
{
    //PID allocation
    //PCB creation
    //PCB lookup
    //Process termination
    //Fork
    //Status transitions
    //Queue membership changes
    private readonly Kernel kernel;
    private readonly ProcessQueue jobQueue;
    private readonly ProcessQueue readyQueue;
    private readonly ProcessQueue waitQueue;

    public ProcessManager(Kernel kernel)
    {
        this.kernel = kernel;
        jobQueue = new ProcessQueue();
        readyQueue = new ProcessQueue();
        waitQueue = new ProcessQueue();
    }


    public Dictionary<int, PCB> processTable = new();

    private static readonly Dictionary<ProgramStatus, ProgramStatus[]> validTransitions =
    new()
    {
        { ProgramStatus.New, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
        { ProgramStatus.Ready, new[] { ProgramStatus.Running, ProgramStatus.Terminated } },
        { ProgramStatus.Running, new[] { ProgramStatus.Ready, ProgramStatus.Waiting, ProgramStatus.Terminated } },
        { ProgramStatus.Waiting, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
    };

    private int PIDCounter = 1;
    private int AssignPID() => PIDCounter++;

    private PCB CreatePCB(LoadInfo loadInfo) => new(AssignPID(), loadInfo.BSize, loadInfo.PC, loadInfo.LoaderAddress, loadInfo.FilePath);
    private PCB CreatePCB(int bSize, int PC, int loaderAddress) => new(AssignPID(), bSize, PC, loaderAddress);
    public PCB GetNextJob()
    {
        var nextJob = jobQueue.Pop();
        //kernel.VerboseLog("Jobs remaining: " + (jobQueue.Count));
        return nextJob;
    }

    public PCB GetNextReady()
    {
        var nextReady = readyQueue.Pop();
        //kernel.VerboseLog("Ready processes remaining: " + (readyQueue.Count));
        return nextReady;
    }
    public PCB GetPCB(int PID) => processTable.TryGetValue(PID, out PCB? value) ? value : PCB.Null;
    public string GetProgramPath(int PID) => processTable.TryGetValue(PID, out PCB? value) ? value.path : string.Empty;
    public PCB[] PCBList() => [.. processTable.Values];

    public void RegisterPCB(LoadInfo loadInfo)
    {
        processTable.Remove(-1);
        var PCB = CreatePCB(loadInfo);        
        processTable[PCB.PID] = PCB;
        jobQueue.Push(PCB);
    }
    private void LogError(ErrorCode errorCode, int PID = 0) => kernel.LogError(errorCode, PID);

    public void KillProcess(PCB PCB, ErrorCode? errorCode = null)
    {
        if (errorCode != null)
        {
            LogError(errorCode.Value, PCB.PID);
        }
        jobQueue.Remove(PCB);
        readyQueue.Remove(PCB);
        waitQueue.Remove(PCB);
        processTable.Remove(PCB.PID);
        //clear memory
        //log termination
    }

    public PCB PCBFromName(string programName)
    {
        programName = Path.GetFileName(programName);
        foreach (var PCB in processTable.Values)
        {
            if (Path.GetFileName(PCB.path) == programName)
            {
                return PCB;
            }
        }
        return PCB.Null; // Program name not found
    }

    public void SetStatus(PCB PCB, ProgramStatus newStatus)
    {
        var oldStatus = PCB.status;
        PCB.status = newStatus;

        if (!validTransitions[oldStatus].Contains(newStatus))
        {
            kernel.LogError(ErrorCode.InvalidStateTransition, PCB.PID);
            SetStatus(PCB, ProgramStatus.Terminated); //kill process on invalid transition
            return;
        }

        kernel.VerboseLog($"Process {PCB.PID} status changed from {oldStatus} to {newStatus}");
        switch (newStatus)
        {
            case ProgramStatus.New:
                jobQueue.Push(PCB);
                break;
            case ProgramStatus.Ready:
                jobQueue.Remove(PCB);
                waitQueue.Remove(PCB);
                readyQueue.Push(PCB);
                break;
            case ProgramStatus.Waiting:
                waitQueue.Push(PCB);
                break;
            case ProgramStatus.Running:
                readyQueue.Remove(PCB);
                break;
            case ProgramStatus.Terminated:
                readyQueue.Remove(PCB);
                KillProcess(PCB);
                break;
        }
        //log status change
    }

    private int Fork(int parentPID, int cpuIndex)
    {
        var parent = GetPCB(parentPID);
        if (parent.PID == -1)
            return -1;
        return -1;
        // 1. Create child PCB (copy metadata + registers)
        //var child = CreateChildPCB(parent);

        // 2. Duplicate memory
        //if (!DuplicateAddressSpace(parent, child))
        //{
        //    KillProcess(child.PID, ErrorCode.OutOfMemory);
        //    return -1;
        //}

        // 3. Fix fork return values
        //SetForkReturnValues(parent, child, cpuIndex);

        // 4. Add child to scheduler structures
        //processTable[child.PID] = child;
        //readyQueue.Push(child);

        //return child.PID;
    }
}
