using static System.Runtime.InteropServices.JavaScript.JSType;

namespace VM
{
    public class ProcessManager(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;
        private readonly ProcessQueue jobQueue = new("Job");
        private readonly ProcessQueue[] readyQueues = [new("First Ready"), new("Second Ready"), new("FCFS Ready")];
        private readonly ProcessQueue waitQueue = new("Wait");
        private readonly ProcessQueue terminatingQueue = new("Terminating");
        public readonly Dictionary<int, PCB> processTable = [];
        public event Action<PCB>? PCBTerminating;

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

        public IKernelResult HandleRequest(IKernelRequest request)
        {
            switch (request)
            {
                case ProcessRequest.Fork r:
                {
                    int pid = Fork(r.PCB);

                    if (r.CpuIndex >= 0 && pid >= 0)
                        kernel.SetRegister(r.CpuIndex, (int)Reg.Z, pid);

                    return  pid >= 0 ? KernelResult<int>.Ok(data: pid) : KernelResult<int>.Fail(data: pid, error: "Fork failed");
                }
                case ProcessRequest.Exit r:
                {
                    Exit(r.PCB, r.ExitCode);
                    return KernelResult.Ok();
                }
                case ProcessRequest.Wait r:
                {
                    int pid = Wait(r.PCB);

                    if (r.CpuIndex >= 0 && pid >= 0)
                        kernel.SetRegister(r.CpuIndex, (int)Reg.Z, pid);

                    return KernelResult<int>.Ok(pid);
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
            queues[^2] = waitQueue;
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

        public PCB GetNextWait() => PopFromQueue(waitQueue);
        private PCB PopFromQueue(ProcessQueue queue)
        {
            if (queue.Peek() == PCB.Null)
                return PCB.Null;

            var logInfo = LogCatalog.QueueDump(queue);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
            var nextFromQueue = queue.Pop();

            //consider removing two loginfos in the same place

            logInfo = LogCatalog.Dequeue(nextFromQueue, queue); 
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));

            return nextFromQueue;
        }

        public PCB RegisterPCB(LoadInfo loadInfo)
        {
            var PCB = CreatePCB(loadInfo);

            var addressLowerBound = loadInfo.LoaderAddress;
            var addressUpperBound = loadInfo.LoaderAddress + loadInfo.BSize - 1;
            var region = new MemoryRegion(lower: addressLowerBound, upper: addressUpperBound, ownerPid: PCB.PID);
            var result = kernel.Request(new MemoryRequest.Alloc(Region: region));

            PCB.ArrivalTime = kernel.TickCount();

            RegisterProcess(PCB, jobQueue);
            return PCB;
        }

        private void RegisterProcess(PCB PCB, ProcessQueue queue)
        {
            if (PCB == PCB.Null)
                return;

            PCB.ArrivalTime = kernel.TickCount();
            processTable[PCB.PID] = PCB;
            queue.Push(PCB);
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
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidStateTransition, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID);
                kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
                ResolveNewStatus(PCB, ProgramStatus.Terminated, now); //kill process on invalid transition
                return;
            }
            var logInfo = LogCatalog.StatusChange(PCB, oldStatus, newStatus);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));

            PCB.status = newStatus;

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
                    var logInfo = LogCatalog.TimeSliceFinished(PCB);
                    kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
                    kernel.Request(new SchedulerRequest.ProcessFinishedTimeslice(PCB: PCB));
                    return;
                case (ProgramStatus.Waiting):
                    waitQueue.Remove(PCB);
                    return;
                case (ProgramStatus.Terminated):
                    return;
            }
        }

        private void ResolveNewStatus(PCB PCB, ProgramStatus newStatus, int now)
        {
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
                    waitQueue.Push(PCB);
                    break;
                case ProgramStatus.Running:
                    if (PCB.StartTime == -1)
                        PCB.StartTime = now;

                    PCB.TotalWaitTime += now - PCB.LastReadyTime;
                    PCB.LastStartRunTime = now;
                    break;
                case ProgramStatus.Terminated:
                    PCBTerminating?.Invoke(PCB);                    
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
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidPreempt, Timestamp: kernel.TickCount(), Message: message, PID: PCB.PID);
                kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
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
                var logInfo = LogCatalog.Reaping(toReap);
                kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
                ReapProcess(toReap);
                toReap = terminatingQueue.Pop();
            }
        }

        private void ReapProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null)
        {
            if (errorCode != null)
            {
                var errorInfo = new ErrorInfo(ErrorCode: errorCode.Value, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PCB.PID);
                kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
            }

            kernel.Request(new DiagnosticsRequest.CoreDump(PCB: PCB));
            kernel.Request(new DiagnosticsRequest.ErrorDump(PCB: PCB));

            RemoveFromParentChildList(PCB);
            kernel.Request(new MemoryRequest.FreeProcessMemory(PCB));
            kernel.Request(new DiagnosticsRequest.RecordSchedulingStats(PCB: PCB));
            processTable.Remove(PCB.PID);
            if (processTable.Count == 0)
                kernel.ReportIfIdle();
            terminatingQueue.Remove(PCB);
        }

        public int Fork(PCB parent)
        {
            if (parent == PCB.Null)
                return -1;

            var allocResult = kernel.Request(new MemoryRequest.AllocForProcess(parent));

            if (!allocResult.Success)
                return -1;

            var childMemoryBounds = allocResult.Data;
            var child = ChildPCB(parent, childMemoryBounds);
            
            if (child == PCB.Null)
                return -1;

            child.ArrivalTime = kernel.TickCount();

            AddToParentChildList(child);
            child.status = ProgramStatus.Ready;
            child.LastReadyTime = kernel.TickCount();
            RegisterProcess(child, readyQueues[0]);

            var logInfo = LogCatalog.Fork(parent, child);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));

            return child.PID;
        }

        private static void AddToParentChildList(PCB child)
        {
            var parent = child.Parent;
            if (parent.FirstChild == PCB.Null)
            {
                parent.FirstChild = child;
                return;
            }

            var nextChild = parent.FirstChild;
            while (nextChild.NextSibling != PCB.Null)
            {
                nextChild = nextChild.NextSibling;
            }
            nextChild.NextSibling = child;
        }

        public void Exit(PCB PCB, int exitCode)
        {
            PCB.ExitCode = exitCode;
            PCB.status = ProgramStatus.Terminated;

            var parent = PCB.Parent;

            if (parent == PCB.Null)
            {
                //child is orphan

            }
            else if (parent.IsWaitingForChild)
            {
                parent.IsWaitingForChild = false;

                // Return child's PID to parent
                var returnInfo = PCB.PID;
                parent.registers[(int)Reg.Z] = returnInfo;
                SetStatus(parent, ProgramStatus.Ready);
            }
            else
            {
                PCB.IsZombie = true;
                return; // do not free yet
            }

            var logInfo = LogCatalog.Exit(PCB, exitCode);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
            SetStatus(PCB, ProgramStatus.Terminated);
        }



        public int Wait(PCB parent)
        {
            if (parent == PCB.Null)
                return -1;

            var child = parent.FirstChild;
            if (child == PCB.Null)     //parent has no children? MAKE DECISION ON WHAT SHOULD HAPPEN WHEN NO CHILDREN CALLS WAIT
                return -1;

            while (child != PCB.Null)
            {
                if (child.IsZombie)
                {
                    int pid = child.PID;
                    SetStatus(child, ProgramStatus.Terminated);
                    return pid;
                }

                child = child.NextSibling;
            }

            parent.IsWaitingForChild = true;
            SetStatus(parent, ProgramStatus.Waiting);

            return -1; // value not used since parent is blocked
        }

        private static void RemoveFromParentChildList(PCB child)
        {
            var parent = child.Parent;

            if (parent.FirstChild == child)
            {
                parent.FirstChild = child.NextSibling;
                return;
            }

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
    }
}
