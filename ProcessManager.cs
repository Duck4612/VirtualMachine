namespace VM
{
    public class ProcessManager
    {
        private readonly Kernel kernel;
        private readonly ForkHandler forkWaitable;

        private readonly ProcessQueue jobQueue;
        private readonly ProcessQueue[] readyQueues;
        private readonly ProcessQueue terminatingQueue;
        private readonly Dictionary<int, PCB> processTable = [];
        private readonly Dictionary<int, string> pathTable = [];
        public event Action<PCB>? PCBTerminating;

        public ProcessManager(Kernel kernel)
        {
            this.kernel = kernel;

            void terminate(PCB PCB) => SetStatus(PCB, ProgramStatus.Terminated);
            void zombify(PCB PCB) => SetStatus(PCB, ProgramStatus.Zombie);
            PCB? getPCB(int PID) => processTable.TryGetValue(PID, out var pcb) ? pcb : null;
            forkWaitable = new ForkHandler(terminate, zombify, getPCB);
            kernel.Request(new IORequest.ConnectWaitable(forkWaitable));

            int getNextInQueue(int PID)            
            {
                if (PID == PCB.NullPID)
                    return -1;
                if (!processTable.TryGetValue(PID, out var pcb))
                    return -1;
                return pcb.QueuePointer;
            }

            void setNextInQueue(int PID, int next) 
            {
                if (PID == PCB.NullPID)
                    return;
                if (!processTable.TryGetValue(PID, out var pcb))
                    return;
                pcb.QueuePointer = next;
            }

            jobQueue = new ProcessQueue("Job", getNextInQueue, setNextInQueue);
            readyQueues = [new("First Ready", getNextInQueue, setNextInQueue), new("Second Ready", getNextInQueue, setNextInQueue), new("FCFS Ready", getNextInQueue, setNextInQueue)];
            terminatingQueue = new ProcessQueue("Terminating", getNextInQueue, setNextInQueue);
        }

        private static readonly Dictionary<ProgramStatus, ProgramStatus[]> validTransitions =
        new()
        {
            { ProgramStatus.New, new[] { ProgramStatus.New, ProgramStatus.Ready, ProgramStatus.Terminated } },
            { ProgramStatus.Ready, new[] { ProgramStatus.Running, ProgramStatus.Terminated } },
            { ProgramStatus.Running, new[] { ProgramStatus.Ready, ProgramStatus.Waiting, ProgramStatus.Terminated } },
            { ProgramStatus.Waiting, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
            { ProgramStatus.Terminated, new[] { ProgramStatus.Terminated } },
            { ProgramStatus.Zombie, new[] { ProgramStatus.Terminated } },
        };

        private int PIDCounter = 1;
        private int AssignPID => PIDCounter++;


        public void Halt(int PID)
        {
            processTable.TryGetValue(PID, out var process);
            if (process == null)
                return;
            SetStatus(process, ProgramStatus.Terminated);
        }
        public void Halt()
        {
            foreach (var PCB in processTable.Values)
            {
                SetStatus(PCB, ProgramStatus.Terminated);
            }
        }

        public IKernelResult HandleRequest(IKernelRequest request)
        {
            switch (request)
            {
                case ProcessRequest.GetPCB r:
                {
                    var pcb = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    return pcb != null ? KernelResult<PCB>.Ok(data: pcb) : KernelResult<PCB>.Fail(data: PCB.Null);
                }
                case ProcessRequest.GetPath r:
                {
                    var path = pathTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    return path != null ? KernelResult<string>.Ok(data: path) : KernelResult<string>.Fail(data: "");
                }
                case ProcessRequest.Fork r:
                {
                    var PCB = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    if (PCB == null)
                        return KernelResult<int>.Fail(data: PCB.Null.PID);
                    int pid = Fork(PCB);
                    PCB.registers.Z = pid;

                    return  pid >= 0 ? KernelResult<int>.Ok(data: pid) : KernelResult<int>.Fail(data: pid);
                }
                case ProcessRequest.Exit r:
                {
                    var PCB = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    if (PCB == null)
                        return KernelResult.Fail();
                    forkWaitable.Exit(PCB);
                    return KernelResult.Ok();
                }
                case ProcessRequest.Wait r:
                {
                    var PCB = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    if (PCB == null)
                        return KernelResult.Fail();
                    kernel.Request(new IORequest.Wait(PCB: PCB, Waitable: forkWaitable));
                    return KernelResult.Ok();
                }
                case ProcessRequest.Terminate r:
                {
                    var PCB = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    if (PCB == null)
                        return KernelResult.Fail();
                    SetStatus(PCB, ProgramStatus.Terminated);
                    return KernelResult.Ok();
                }
                case ProcessRequest.RegisterPCB r:
                {
                    var PID = RegisterPCB(r.LoadInfo);
                    if (PID == PCB.Null)
                        return KernelResult<int>.Fail(data: PCB.NullPID);
                    return KernelResult<int>.Ok(PID);
                }
                case ProcessRequest.GetNextJob r:
                {
                    var PID = GetNextJob();
                    return KernelResult<int>.Ok(PID);
                }
                case ProcessRequest.GetNextReady r:
                {
                    if (r.QueueLevel < 0 || r.QueueLevel >= readyQueues.Length)
                        return KernelResult<PCB>.Fail(data: PCB.Null);
                    var nextPID = GetNextReady(r.QueueLevel);
                    if (nextPID == PCB.Null)
                        return KernelResult<PCB>.Fail(data: PCB.Null);
                    var nextPCB = processTable[nextPID];
                    return KernelResult<PCB>.Ok(nextPCB);
                }
                case ProcessRequest.SetStatus r:
                {
                    var PCB = processTable.TryGetValue(r.PID, out var foundPCB) ? foundPCB : null;
                    if (PCB == null)
                        return KernelResult.Fail();
                    SetStatus(PCB, r.Status);
                    return KernelResult.Ok();
                }
                case ProcessRequest.QueueDump:
                {
                    var queues = QueueDump();
                    return KernelResult<ProcessQueue[]>.Ok(queues);
                }
                default:
                    // Consider returning an error here instead of just failing with no message
                    return KernelResult.Fail();
            }
        }

        //====================== QUEUE MANAGEMENT ======================

        public ProcessQueue[] QueueDump()
        {
            var queues = new ProcessQueue[readyQueues.Length + 3];
            queues[0] = jobQueue;
            for (int i = 0; i < readyQueues.Length; i++)
            {
                queues[i + 1] = readyQueues[i];
            }
            queues[^1] = terminatingQueue;
            return queues;
        }

        public int GetNextJob() => PopFromQueue(jobQueue);
        public int GetNextReady(int i) => PopFromQueue(readyQueues[i]);

        private int PopFromQueue(ProcessQueue queue)
        {
            if (queue.Peek() == PCB.Null)
                return PCB.NullPID;

            kernel.Log(LogCatalog.QueueDump(queue));
            var nextFromQueue = queue.Pop();

            //consider removing two logs in the same place

            kernel.Log(LogCatalog.Dequeue(nextFromQueue, queue)); 

            return nextFromQueue;
        }

        //====================== PCB MANAGEMENT ======================
        private int RequestPCBMemory(int processSize, int parentPID = -1)
        {
            var PID = AssignPID;
            var pcbResult = kernel.Request(new MemoryRequest.AllocPCB(PID: PID));
            if (!pcbResult.Success)
                return PCB.NullPID;
            
            var processResult = processTable.TryGetValue(parentPID, out var parent) //parentPID is the requesting parent, -1 if pcb creation is not from a parent process
                ? kernel.Request(new MemoryRequest.AllocFork(PID: PID, ParentPID: parentPID))
                : kernel.Request(new MemoryRequest.Alloc(Size: processSize, PID: PID));

            if (!processResult.Success)
            {
                //dealloc pcb memory if process memory allocation fails to avoid leaks
                return PCB.NullPID;
            }

            processTable[PID] = new PCB(pcbResult.Data!);
            var pcb = processTable[PID];
            pcb.InitializeNew(PID, parentPID);
            return PID;
        }

        public int RegisterPCB(LoadInfo loadInfo)
        {
            var PID = RequestPCBMemory(loadInfo.BSize - 1);
            if (PID == PCB.Null)
                return PCB.NullPID;

            var newPCB = processTable[PID];

            pathTable[PID] = Path.GetFileName(loadInfo.FilePath);
            
            var stackBase = loadInfo.BSize - 1;
            newPCB.registers.SP = stackBase;
            newPCB.registers.FP = stackBase;
            newPCB.registers.SL = loadInfo.BSize;
            newPCB.registers.SB = stackBase;
            newPCB.registers.PC = loadInfo.PC;
            newPCB.registers.IR = loadInfo.PC;
            SetStatus(newPCB, ProgramStatus.New);

            return newPCB.PID;
        }

        public int Fork(PCB parent)
        {
            var PID = RequestPCBMemory(parent.Size, parent.PID);
            if (PID == PCB.Null)
                return PCB.NullPID;

            var child = processTable[PID];
            pathTable[PID] = pathTable[parent.PID];

            
            parent.registers.CopyTo(child.registers);
            parent.registers.Z = child.PID;
            child.registers.Z = 0;

            forkWaitable.AddToParentChildList(child);
            
            SetStatus(child, ProgramStatus.Ready);

            kernel.Log(LogCatalog.Fork(parent.PID, child.PID));

            return child.PID;
        }

        public void ReapProcesses()
        {
            var terminatingPID = terminatingQueue.Pop();
            PCB toReap;

            while (terminatingPID != PCB.NullPID)
            {
                toReap = processTable[terminatingPID];
                kernel.Log(LogCatalog.Reaping(toReap.PID));
                ReapProcess(toReap);
                terminatingPID = terminatingQueue.Pop();
            }
        }

        private void ReapProcess(PCB PCB)
        {
            kernel.Request(new DiagnosticsRequest.CoreDump(PCB: PCB));
            kernel.Request(new DiagnosticsRequest.ErrorDump(PCB: PCB));

            kernel.Request(new DiagnosticsRequest.RecordSchedulingStats(PCB: PCB));

            forkWaitable.OrphanizeChildren(PCB);
            forkWaitable.RemoveFromParentChildList(PCB);
            kernel.Request(new MemoryRequest.FreeProcessMemory(PCB.PID));
            processTable.Remove(PCB.PID);
            if (processTable.Count == 0)
                kernel.ReportIfIdle();
        }

        //====================== STATUS MANAGEMENT ======================

        public void SetStatus(PCB PCB, ProgramStatus newStatus)
        {
            if (PCB.PID == PCB.Null)
                return;

            int now = kernel.TickCount();
            var oldStatus = PCB.Status;
            if (!validTransitions[oldStatus].Contains(newStatus))
            {
                var message = $"Process attempted to switch from {oldStatus} to {newStatus}";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidStateTransition, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID));
                ResolveNewStatus(PCB, ProgramStatus.Terminated, now); //kill process on invalid transition
                return;
            }
            kernel.Log(LogCatalog.StatusChange(PCB.PID, oldStatus, newStatus));

            ResolveOldStatus(PCB, oldStatus, now);
            ResolveNewStatus(PCB, newStatus, now);
        }

        private void ResolveOldStatus(PCB PCB, ProgramStatus oldStatus, int now)
        {
            switch (oldStatus)
            {
                case ProgramStatus.New:
                    jobQueue.Remove(PCB.PID);
                    return;
                case ProgramStatus.Ready:
                    foreach (var queue in readyQueues)
                        queue.Remove(PCB.PID);
                    return;
                case ProgramStatus.Running:
                    PCB.TotalRunTime += now - PCB.LastStartRunTime;
                    PCB.TimeSlicesUsed++;
                    kernel.Log(LogCatalog.TimeSliceFinished(PCB));
                    kernel.Request(new SchedulerRequest.ProcessFinishedTimeslice(PCB: PCB));
                    return;
                case ProgramStatus.Waiting:
                    return;
                case ProgramStatus.Terminated:
                    return;
                case ProgramStatus.Zombie:
                    processTable[PCB.ParentPID].registers.Z = PCB.ExitCode;
                    return;
            }
        }

        private void ResolveNewStatus(PCB PCB, ProgramStatus newStatus, int now)
        {
            PCB.Status = newStatus;
            switch (newStatus)
            {
                case ProgramStatus.New:
                    jobQueue.Push(PCB.PID);
                    break;
                case ProgramStatus.Ready:
                    if (PCB.ArrivalTime == -1)
                        PCB.ArrivalTime = now;
                    PCB.LastReadyTime = now;
                    readyQueues[PCB.QueueLevel].Push(PCB.PID);
                    break;
                case ProgramStatus.Waiting:
                    break;
                case ProgramStatus.Running:
                    if (PCB.StartTime == -1)
                        PCB.StartTime = now;

                    PCB.TotalWaitTime += now - PCB.LastReadyTime;
                    PCB.LastStartRunTime = now;
                    break;
                case ProgramStatus.Terminated:
                    PCBTerminating?.Invoke(PCB);   
                    if (PCB.CompletionTime == -1)
                        PCB.CompletionTime = now;
                    terminatingQueue.Push(PCB.PID);
                    break;
                case ProgramStatus.Zombie:
                    PCBTerminating?.Invoke(PCB);
                    if (PCB.CompletionTime == -1)
                        PCB.CompletionTime = now;
                    break;
            }
        }

        public void PreemptProcess(PCB PCB, int i)
        {
            if (PCB.PID == PCB.Null)
                return;
            if (PCB.Status != ProgramStatus.Running)
            {
                var message = $"Attempted to preempt process not in Running state";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidPreempt, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID));
                return;
            }

            PCB.PreemptedTimeSlices++;
            SetStatus(PCB, ProgramStatus.Ready);
        }

        //====================== Diagnostics INFO ======================

        public TickInfo RecordTickInfo(int tickCount, PCB[] runningThisTick)
        {
            var ProcessStates = new Dictionary<int,ProgramStatus>();
            var arrivals = new Dictionary<int, int>();
            var completions = new Dictionary<int, int>();
            var queueLevels = new Dictionary<int, int>();

            foreach (var kvp in processTable)
            {
                ProcessStates[kvp.Key] = kvp.Value.Status;
                if (kvp.Value.ArrivalTime == tickCount)
                    arrivals[kvp.Key] = tickCount;
                if (kvp.Value.CompletionTime == tickCount)
                    completions[kvp.Key] = tickCount;
                queueLevels[kvp.Key] = kvp.Value.QueueLevel;
            }

            foreach (var PCB in runningThisTick)
                if (PCB.PID != PCB.Null)
                    ProcessStates[PCB.PID] = ProgramStatus.Running;

            return new TickInfo(tickCount, arrivals, completions, ProcessStates, queueLevels);
        }
    }
}