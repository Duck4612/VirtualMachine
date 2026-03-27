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
        private static ProcessResult Ok(object? data = null) => new(Success: true, Data: data);

        private static ProcessResult Fail(string error) => new(Success: false, Data: null, Error: error);
        public ProcessResult HandleRequest(ProcessRequest request)
        {
            switch (request.Operation)
            {
                case ProcessOperation.Fork:
                {
                    int pid = Fork(request.PCB);

                    if (request.CpuIndex >= 0 && pid >= 0)
                        kernel.SetRegister(request.CpuIndex, (int)Reg.Z, pid);

                    return new ProcessResult(
                        Success: pid >= 0,
                        Data: pid,
                        Error: pid < 0 ? "Fork failed" : null
                    );
                }
                case ProcessOperation.Exit:
                {
                    if (request.ExitCode == null)
                        return Fail("ExitCode is required");

                    Exit(request.PCB, request.ExitCode.Value);
                    return Ok();
                }
                case ProcessOperation.Wait:
                {
                    int pid = Wait(request.PCB);

                    if (request.CpuIndex >= 0 && pid >= 0)
                        kernel.SetRegister(request.CpuIndex, (int)Reg.Z, pid);

                    return Ok(pid);
                }
                case ProcessOperation.Terminate:
                {
                    SetStatus(request.PCB, ProgramStatus.Terminated);
                    return Ok();
                }
                case ProcessOperation.RegisterPCB:
                {
                    if (request.LoadInfo == null)
                        return Fail("LoadInfo is required");

                    var PCB = RegisterPCB(request.LoadInfo);
                    if (PCB == PCB.Null)
                        return Fail("PCB Failed");
                    return Ok(PCB);
                }
                case ProcessOperation.GetNextJob:
                {
                    var pcb = GetNextJob();
                    return Ok(pcb);
                }
                case ProcessOperation.GetNextReady:
                {
                    if (request.QueueLevel < 0 || request.QueueLevel >= readyQueues.Length)
                        return Fail("Invalid queue level");
                    var pcb = GetNextReady(request.QueueLevel);
                    return Ok(pcb);
                }
                case ProcessOperation.SetStatus:
                {
                    SetStatus(request.PCB, request.Status);
                    return Ok();
                }
                case ProcessOperation.QueueDump:
                {
                    var queues = QueueDump();
                    return Ok(queues);
                }
                default:
                    return Fail($"Unknown operation: {request.Operation}");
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
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
            var nextFromQueue = queue.Pop();

            //consider removing two loginfos in the same place

            logInfo = LogCatalog.Dequeue(nextFromQueue, queue); 
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));

            return nextFromQueue;
        }

        public PCB RegisterPCB(LoadInfo loadInfo)
        {
            var PCB = CreatePCB(loadInfo);

            var addressLowerBound = loadInfo.LoaderAddress;
            var addressUpperBound = loadInfo.LoaderAddress + loadInfo.BSize - 1;
            var region = new MemoryRegion(lower: addressLowerBound, upper: addressUpperBound, ownerPid: PCB.PID);
            var result = kernel.Request(new MemoryRequest(Operation: MemoryOperation.Alloc, PCB: PCB, Region: region));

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
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                ResolveNewStatus(PCB, ProgramStatus.Terminated, now); //kill process on invalid transition
                return;
            }
            var logInfo = LogCatalog.StatusChange(PCB, oldStatus, newStatus);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));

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
                    kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
                    kernel.Request(new SchedulerRequest(Operation: SchedulerOperation.ProcessFinishedTimeslice, PCB: PCB));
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
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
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
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
                ReapProcess(toReap);
                toReap = terminatingQueue.Pop();
            }
        }

        private void ReapProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null)
        {
            if (errorCode != null)
            {
                var errorInfo = new ErrorInfo(ErrorCode: errorCode.Value, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PCB.PID);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
            }

            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.CoreDump, PCB: PCB));
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.ErrorDump, PCB: PCB));

            RemoveFromParentChildList(PCB);
            kernel.Request(new MemoryRequest(Operation: MemoryOperation.Free, PCB: PCB));
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.RecordSchedulingStats, PCB: PCB));
            processTable.Remove(PCB.PID);
            kernel.ReportIfIdle(processTable.Count);
            terminatingQueue.Remove(PCB);
        }

        public int Fork(PCB parent)
        {
            if (parent == PCB.Null)
                return -1;

            var allocResult = (MemoryResult)kernel.Request(new MemoryRequest(Operation: MemoryOperation.Alloc, PCB: parent));
            
            if (!allocResult.Success)
                return -1;

            var childMemoryBounds = ((int,int))allocResult.Bounds!;
            var child = ChildPCB(parent, childMemoryBounds);
            
            if (child == PCB.Null)
                return -1;

            child.ArrivalTime = kernel.TickCount();

            AddToParentChildList(child);
            child.status = ProgramStatus.Ready;
            child.LastReadyTime = kernel.TickCount();
            RegisterProcess(child, readyQueues[0]);

            var logInfo = LogCatalog.Fork(parent, child);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));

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
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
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
