using VM;

namespace VM
{
    public class ProcessManager
    {
        private readonly Kernel kernel;
        public ForkHandler forkWaitable;

        private readonly ProcessQueue jobQueue = new("Job");
        private readonly ProcessQueue[] readyQueues = [new("First Ready"), new("Second Ready"), new("FCFS Ready")];
        private readonly ProcessQueue terminatingQueue = new("Terminating");
        public readonly Dictionary<int, PCB> processTable = [];
        public event Action<PCB>? PCBTerminating;

        public ProcessManager(Kernel kernel)
        {
            this.kernel = kernel;
            forkWaitable = new ForkHandler(terminate: PCB => SetStatus(PCB, ProgramStatus.Terminated),
                                           setToReap: PCB => terminatingQueue.Push(PCB));
            kernel.Request(new IORequest.ConnectWaitable(forkWaitable));
        }

        private static readonly Dictionary<ProgramStatus, ProgramStatus[]> validTransitions =
        new()
        {
        { ProgramStatus.New, new[] { ProgramStatus.New, ProgramStatus.Ready, ProgramStatus.Terminated } },
        { ProgramStatus.Ready, new[] { ProgramStatus.Running, ProgramStatus.Terminated } },
        { ProgramStatus.Running, new[] { ProgramStatus.Ready, ProgramStatus.Waiting, ProgramStatus.Terminated } },
        { ProgramStatus.Waiting, new[] { ProgramStatus.Ready, ProgramStatus.Terminated } },
        { ProgramStatus.Terminated, new[] { ProgramStatus.Terminated } },
        };

        private int PIDCounter = 1;
        private int AssignPID() => PIDCounter++;

        public IKernelResult HandleRequest(IKernelRequest request)
        {
            switch (request)
            {
                case ProcessRequest.Fork r:
                {
                    int pid = Fork(r.PCB);
                    r.PCB.registers.Z = pid;

                    return  pid >= 0 ? KernelResult<int>.Ok(data: pid) : KernelResult<int>.Fail(data: pid, error: "Fork failed");
                }
                case ProcessRequest.Exit r:
                {
                    forkWaitable.Exit(r.PCB);
                    return KernelResult.Ok();
                }
                case ProcessRequest.Wait r:
                {
                    kernel.Request(new IORequest.Wait(PCB: r.PCB, Waitable: forkWaitable));
                    return KernelResult.Ok();
                }
                case ProcessRequest.Terminate r:
                {
                    SetStatus(r.PCB, ProgramStatus.Terminated);
                    return KernelResult.Ok();
                }
                case ProcessRequest.RegisterPCB r:
                {
                    var PCB = RegisterPCB(r.LoadInfo);
                    if (PCB == PCB.Null)
                        return KernelResult<PCB>.Fail(data: PCB.Null, error: "PCB Failed");
                    return KernelResult<PCB>.Ok(PCB);
                }
                case ProcessRequest.GetNextJob r:
                {
                    var PCB = GetNextJob();
                    return KernelResult<PCB>.Ok(PCB);
                }
                case ProcessRequest.GetNextReady r:
                {
                    
                    if (r.QueueLevel < 0 || r.QueueLevel >= readyQueues.Length)
                        return KernelResult<PCB>.Fail(data: PCB.Null, error: "Invalid queue level");
                    var nextPCB = GetNextReady(r.QueueLevel);
                    return KernelResult<PCB>.Ok(nextPCB);
                }
                case ProcessRequest.SetStatus r:
                {
                    SetStatus(r.PCB, r.Status);
                    return KernelResult.Ok();
                }
                case ProcessRequest.QueueDump:
                {
                    var queues = QueueDump();
                    return KernelResult<ProcessQueue[]>.Ok(queues);
                }
                default:
                    return KernelResult.Fail($"Unknown ProcessRequest");
            }
        }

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

        private PCB CreatePCB(LoadInfo loadInfo) => new(AssignPID(), loadInfo.BSize, loadInfo.PC, loadInfo.LoaderAddress, loadInfo.FilePath);
        private PCB ChildPCB(PCB parent, (int, int) addressBounds) => new(AssignPID(), parent, addressBounds);

        public PCB GetNextJob() => PopFromQueue(jobQueue);
        public PCB GetNextReady(int i)
        {
            return PopFromQueue(readyQueues[i]);
        }

        private PCB PopFromQueue(ProcessQueue queue)
        {
            if (queue.Peek() == PCB.Null)
                return PCB.Null;

            kernel.Log(LogCatalog.QueueDump(queue));
            var nextFromQueue = queue.Pop();

            //consider removing two logs in the same place

            kernel.Log(LogCatalog.Dequeue(nextFromQueue, queue)); 

            return nextFromQueue;
        }

        public PCB RegisterPCB(LoadInfo loadInfo)
        {
            var PCB = CreatePCB(loadInfo);

            var addressLowerBound = loadInfo.LoaderAddress;
            var addressUpperBound = loadInfo.LoaderAddress + loadInfo.BSize - 1;
            var region = new MemoryRegion(lower: addressLowerBound, upper: addressUpperBound, ownerPid: PCB.PID);
            var result = kernel.Request(new MemoryRequest.Alloc(Region: region));

            RegisterProcess(PCB, ProgramStatus.New);
            return PCB;
        }

        private void RegisterProcess(PCB PCB, ProgramStatus status)
        {
            if (PCB == PCB.Null)
                return;

            PCB.ArrivalTime = kernel.TickCount();
            processTable[PCB.PID] = PCB;
            SetStatus(PCB, status);
        }

        public void SetStatus(PCB PCB, ProgramStatus newStatus)
        {
            if (PCB == PCB.Null)
                return;

            int now = kernel.TickCount();
            var oldStatus = PCB.status;
            if (!validTransitions[oldStatus].Contains(newStatus))
            {
                var message = $"Process attempted to switch from {oldStatus} to {newStatus}";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidStateTransition, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID));
                ResolveNewStatus(PCB, ProgramStatus.Terminated, now); //kill process on invalid transition
                return;
            }
            kernel.Log(LogCatalog.StatusChange(PCB, oldStatus, newStatus));

            ResolveOldStatus(PCB, oldStatus, now);
            ResolveNewStatus(PCB, newStatus, now);
        }

        private void ResolveOldStatus(PCB PCB, ProgramStatus oldStatus, int now)
        {
            switch (oldStatus)
            {
                case (ProgramStatus.New):
                    jobQueue.Remove(PCB);
                    return;
                case (ProgramStatus.Ready):
                    foreach (var queue in readyQueues)
                        queue.Remove(PCB);
                    return;
                case (ProgramStatus.Running):
                    PCB.TotalRunTime += now - PCB.LastStartRunTime;
                    PCB.TimeSlicesUsed++;
                    kernel.Log(LogCatalog.TimeSliceFinished(PCB));
                    kernel.Request(new SchedulerRequest.ProcessFinishedTimeslice(PCB: PCB));
                    return;
                case (ProgramStatus.Waiting):
                    return;
                case (ProgramStatus.Terminated):
                    return;
            }
        }

        private void ResolveNewStatus(PCB PCB, ProgramStatus newStatus, int now)
        {
            PCB.status = newStatus;
            switch (newStatus)
            {
                case ProgramStatus.New:
                    jobQueue.Push(PCB);
                    break;
                case ProgramStatus.Ready:
                    if (PCB.ArrivalTime == -1)
                        PCB.ArrivalTime = now;
                    PCB.LastReadyTime = now;
                    readyQueues[PCB.QueueLevel].Push(PCB);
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
                    terminatingQueue.Push(PCB);
                    break;
            }
        }

        public void PreemptProcess(PCB PCB, int i)
        {
            if (PCB == PCB.Null)
                return;
            if (PCB.status != ProgramStatus.Running)
            {
                var message = $"Attempted to preempt process not in Running state";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidPreempt, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID));
                return;
            }

            PCB.PreemptedTimeSlices++;
            SetStatus(PCB, ProgramStatus.Ready);
        }

        public TickInfo RecordTickInfo(int tickCount, PCB[] runningThisTick)
        {
            var ProcessStates = new Dictionary<int,ProgramStatus>();
            var arrivals = new Dictionary<int, int>();
            var completions = new Dictionary<int, int>();
            var queueLevels = new Dictionary<int, int>();

            foreach (var kvp in processTable)
            {
                ProcessStates[kvp.Key] = kvp.Value.status;
                if (kvp.Value.ArrivalTime == tickCount)
                    arrivals[kvp.Key] = tickCount;
                if (kvp.Value.CompletionTime == tickCount)
                    completions[kvp.Key] = tickCount;
                queueLevels[kvp.Key] = kvp.Value.QueueLevel;
            }

            foreach (var PCB in runningThisTick)
                if (PCB != PCB.Null)
                    ProcessStates[PCB.PID] = ProgramStatus.Running;

            return new TickInfo(tickCount, arrivals, completions, ProcessStates, queueLevels);
        }

        public void ReapProcesses()
        {
            var toReap = terminatingQueue.Pop();

            while (toReap != PCB.Null)
            {
                if (!toReap.IsZombie)
                {
                    kernel.Log(LogCatalog.Reaping(toReap));
                    ReapProcess(toReap);
                }
                toReap = terminatingQueue.Pop();
            }
        }

        private void ReapProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null)
        {
            if (errorCode != null)
            {
                kernel.LogError(new ErrorInfo(ErrorCode: errorCode.Value, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PCB.PID));
            }

            kernel.Request(new DiagnosticsRequest.CoreDump(PCB: PCB));
            kernel.Request(new DiagnosticsRequest.ErrorDump(PCB: PCB));
            
            kernel.Request(new DiagnosticsRequest.RecordSchedulingStats(PCB: PCB));

            ForkHandler.OrphanizeChildren(PCB);
            ForkHandler.RemoveFromParentChildList(PCB);
            kernel.Request(new MemoryRequest.FreeProcessMemory(PCB));
            processTable.Remove(PCB.PID);
            if (processTable.Count == 0)
                kernel.ReportIfIdle();
        }

        public int Fork(PCB parent)
        {
            var allocResult = kernel.Request(new MemoryRequest.AllocForProcess(parent));

            if (!allocResult.Success)
                return -1;

            var childMemoryBounds = allocResult.Data;
            var child = ChildPCB(parent, childMemoryBounds);
            
            if (child == PCB.Null)
                return -1;
            ForkHandler.AddToParentChildList(child);
            RegisterProcess(child, ProgramStatus.Ready);

            kernel.Log(LogCatalog.Fork(parent, child));

            return child.PID;
        }
    }
}