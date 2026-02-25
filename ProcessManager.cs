using Microsoft.Win32;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Reflection;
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
    public readonly ProcessQueue readyQueue;
    private readonly ProcessQueue waitQueue;

    public ProcessManager(Kernel kernel)
    {
        this.kernel = kernel;
        jobQueue = new ProcessQueue("Job");
        readyQueue = new ProcessQueue("Ready");
        waitQueue = new ProcessQueue("Wait");
    }


    public Dictionary<int, PCB> processTable = new();

    private static readonly Dictionary<ProgramStatus, ProgramStatus[]> validTransitions =
    new()
    {
        { ProgramStatus.New, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
        { ProgramStatus.Ready, new[] { ProgramStatus.Running, ProgramStatus.Terminated } },
        { ProgramStatus.Running, new[] { ProgramStatus.Ready, ProgramStatus.Waiting, ProgramStatus.Terminated } },
        { ProgramStatus.Waiting, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
        { ProgramStatus.Terminated, new[] { ProgramStatus.Terminated } },
    };

    private int PIDCounter = 1;
    private int AssignPID() => PIDCounter++;

    private PCB CreatePCB(LoadInfo loadInfo) => new(AssignPID(), loadInfo.BSize, loadInfo.PC, loadInfo.LoaderAddress, loadInfo.FilePath);
    private PCB ChildPCB(PCB parent, (int,int) addressBounds) => new(AssignPID(), parent, addressBounds);

    public PCB GetNextJob()
    {
        if (jobQueue.Head != PCB.Null)
        {
            kernel.DumpJobQueue(jobQueue.Head);
        }
        var nextJob = jobQueue.Pop();
        if (nextJob != PCB.Null)
        {
            kernel.Log(VerboseFlags.Queue, VerboseLevel.Detailed, "Retrieving program " + nextJob.PID + " from job queue");
        }

        //kernel.VerboseLog("Jobs remaining: " + (jobQueue.Count));
        return nextJob;
    }

    public PCB GetNextReady()
    {
        if (readyQueue.Head != PCB.Null)
        {
            kernel.DumpReadyQueue(readyQueue.Head);
        }
        var nextReady = readyQueue.Pop();
        if (nextReady != PCB.Null)
        {
            kernel.Log(VerboseFlags.Queue, VerboseLevel.Detailed, "Retrieving program " + nextReady.PID + " from ready queue");
        }
        
        //kernel.VerboseLog("Ready processes remaining: " + (readyQueue.Count));
        return nextReady;
    }
    public PCB GetPCB(int PID) => processTable.TryGetValue(PID, out PCB? value) ? value : PCB.Null;
    public string GetProgramPath(int PID) => processTable.TryGetValue(PID, out PCB? value) ? value.path : string.Empty;
    public PCB[] PCBList() => [.. processTable.Values];

    public PCB RegisterPCB(LoadInfo loadInfo)
    {
        var PCB = CreatePCB(loadInfo);
        RegisterProcess(PCB, jobQueue);
        return PCB;
    }

    private void RegisterProcess(PCB PCB, ProcessQueue queue)
    {
        if (PCB == PCB.Null)
            return;

        processTable[PCB.PID] = PCB;
        queue.Push(PCB);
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
        return PCB.Null;
    }

    public void SetStatus(PCB PCB, ProgramStatus newStatus)
    {
        var oldStatus = PCB.status;


        kernel.LogProcess($"Process {PCB.PID} status changing from {oldStatus} to {newStatus}", VerboseLevel.Detailed);

        if (!validTransitions[oldStatus].Contains(newStatus))
        {
            kernel.LogError(ErrorCode.InvalidStateTransition, PCB.PID, $"Process attempted to switch from {oldStatus} to {newStatus}");
            SetStatus(PCB, ProgramStatus.Terminated); //kill process on invalid transition
            return;
        }
        int now = kernel.TickCount();
        
        if (PCB.status == ProgramStatus.Running)
        {
            PCB.TotalRunTime += now - PCB.LastStartRunTime;
        }
        PCB.status = newStatus;
        switch (newStatus)
        {
            case ProgramStatus.New:
                jobQueue.Push(PCB);
                break;
            case ProgramStatus.Ready:
                PCB.LastReadyTime = now;

                jobQueue.Remove(PCB);
                waitQueue.Remove(PCB);
                readyQueue.Push(PCB);
                break;
            case ProgramStatus.Waiting:
                waitQueue.Push(PCB);
                break;
            case ProgramStatus.Running:
                if (PCB.StartTime == -1)
                    PCB.StartTime = now;

                PCB.TotalWaitTime += now - PCB.LastReadyTime;
                PCB.LastStartRunTime = now;

                readyQueue.Remove(PCB);
                break;
            case ProgramStatus.Terminated:
                ReapProcess(PCB);
                break;
        }
        
    }

    public int Fork(PCB parent)
    {
        if (parent == PCB.Null)
            return -1;

        if (!kernel.AllocateMemoryForFork(parent, out (int, int) childMemoryBounds))
            return -1;

        var child = ChildPCB(parent, childMemoryBounds);
        if (child == PCB.Null) 
            return -1;

        if (!kernel.CopyMemory((parent.registers.BR, parent.registers.BR + parent.registers.SL - 1), childMemoryBounds, parent.PID))
        {
            kernel.LogProcess("Copying memory failed, terminating " + parent.PID);
            SetStatus(child, ProgramStatus.Terminated);
            SetStatus(parent, ProgramStatus.Terminated);
            return -1;
        }

        child.ArrivalTime = kernel.TickCount();
        
        SetChildPCBPointers(child);
        child.status = ProgramStatus.Ready;
        child.LastReadyTime = kernel.TickCount();
        RegisterProcess(child, readyQueue);

        kernel.LogProcess($"Fork: Parent {parent.PID} -> Child {child.PID}");

        return child.PID;
    }

    private void SetChildPCBPointers(PCB child)
    {
        var parent = child.Parent;
        if (parent.FirstChild == PCB.Null)
        {
            parent.FirstChild = child;
        }
        else
        {
            var parentNextChild = parent.FirstChild;
            while (parentNextChild.NextSibling != PCB.Null)
            {
                parentNextChild = parentNextChild.NextSibling;
            }
        }
    }

    public void Exit(PCB PCB, int exitCode)
    {
        PCB.ExitCode = exitCode;
        PCB.status = ProgramStatus.Terminated;

        var parent = PCB.Parent;

        if (parent != PCB.Null)
        {
            if (parent.IsWaitingForChild)
            {
                parent.IsWaitingForChild = false;

                // Return child's PID to parent
                parent.registers[(int)Reg.Z] = PCB.PID;
                SetStatus(parent, ProgramStatus.Ready);
                readyQueue.Push(parent);
            }
            else
            {
                PCB.IsZombie = true;
                kernel.LogProcess($"Process {PCB.PID} is now a zombie", VerboseLevel.Detailed);
                return; // do not free yet
            }
        }
        kernel.LogProcess($"PID {PCB.PID} exited with code {exitCode}");
        ReapProcess(PCB);
    }

    public void KillProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null) => ReapProcess(PCB, errorCode, errorMessage);
    private void ReapProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null)
    {
        if (errorCode != null)
        {
            kernel.LogError(errorCode.Value, PCB.PID, errorMessage);
        }
        PCB.CompletionTime = kernel.TickCount();
        jobQueue.Remove(PCB);
        readyQueue.Remove(PCB);
        waitQueue.Remove(PCB);
        kernel.FreeMemory(PCB.registers.BR, PCB.registers.BR + PCB.registers.SL - 1);
        kernel.RecordSchedulingStats(PCB);
        RemoveFromParentChildList(PCB);

        kernel.CoreDump(PCB);
        kernel.ErrorDump(PCB);

        processTable.Remove(PCB.PID);
    }

    public int Wait(PCB parent)
    {
        if (parent == PCB.Null)
            return -1;

        var child = parent.FirstChild;

        while (child != PCB.Null)
        {
            if (child.IsZombie)
            {
                int pid = child.PID;

                ReapProcess(child);

                return pid;
            }

            child = child.NextSibling;
        }

        // No zombie children
        parent.IsWaitingForChild = true;
        SetStatus(parent, ProgramStatus.Waiting);

        return -1; // value not used since parent is blocked
    }

    private void RemoveFromParentChildList(PCB child)
    {
        var parent = child.Parent;

        if (parent.FirstChild == child)
        {
            parent.FirstChild = child.NextSibling;
        }
        else
        {
            var current = parent.FirstChild;

            while (current != PCB.Null && current != null)
            {
                if (current.NextSibling == child)
                {
                    current.NextSibling = child.NextSibling;
                    break;
                }
                current = current.NextSibling;
            }
        }

        child.Parent = PCB.Null;
        child.NextSibling = PCB.Null;
    }


}
