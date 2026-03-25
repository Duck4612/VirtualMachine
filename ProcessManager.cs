namespace VM
{
    public class ProcessManager
    {
        private readonly Kernel kernel;
        private readonly ProcessQueue jobQueue;
        private readonly ProcessQueue[] readyQueues;
        private readonly ProcessQueue waitQueue;
        private readonly ProcessQueue terminatingQueue;
        public readonly Dictionary<int, PCB> processTable;
        public event Action<PCB>? PCBTerminating;
        public ProcessManager(Kernel kernel)
        {
            this.kernel = kernel;
            jobQueue = new ProcessQueue("Job");

            readyQueues = [new ("First Ready"), new ("Second Ready"), new ("FCFS Ready")];
            waitQueue = new ProcessQueue("Wait");
            terminatingQueue = new ProcessQueue("Terminating");
            processTable = new();
        }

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

        public ProcessResult HandleRequest(ProcessRequest request)
        {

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

            kernel.Log(LogCatalog.QueueDump(queue));
            var nextFromQueue = queue.Pop();

            kernel.Log(LogCatalog.Dequeue(nextFromQueue, queue));
            
            return nextFromQueue;
        }

        public PCB RegisterPCB(LoadInfo loadInfo, int now)
        {
            var PCB = CreatePCB(loadInfo);
            PCB.ArrivalTime = now;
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
                kernel.LogError(ErrorCode.InvalidStateTransition, PCB.PID, $"Process attempted to switch from {oldStatus} to {newStatus}");
                ResolveNewStatus(PCB, ProgramStatus.Terminated, now); //kill process on invalid transition
                return;
            }
            kernel.Log(LogCatalog.StatusChange(PCB, oldStatus, newStatus));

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
                    kernel.Log(LogCatalog.TimeSliceFinished(PCB));
                    kernel.ProcessFinishedTimeslice(PCB);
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
                kernel.LogError(ErrorCode.InvalidPreempt, PCB.PID, $"Attempted to preempt process not in Running state");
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

        public void KillProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null) => ReapProcess(PCB, errorCode, errorMessage);

        public void ReapProcesses()
        {
            var toReap = terminatingQueue.Pop();
            
            while (toReap != PCB.Null)
            {
                kernel.Log(new LogInfo($"Reaping {toReap.PID}", VerboseLevel.Debug, VerboseFlags.Error));
                ReapProcess(toReap);
                toReap = terminatingQueue.Pop();
            }
        }

        private void ReapProcess(PCB PCB, ErrorCode? errorCode = null, string? errorMessage = null)
        {
            if (errorCode != null)
            {
                kernel.LogError(errorCode.Value, PCB.PID, errorMessage);
            }

            kernel.CoreDump(PCB);
            kernel.ErrorDump(PCB);
            RemoveFromParentChildList(PCB);
            kernel.FreeMemory(PCB.registers.BR, PCB.registers.BR + PCB.registers.SL - 1);
            kernel.RecordSchedulingStats(PCB);
            processTable.Remove(PCB.PID);
            kernel.ReportIfIdle(processTable.Count);
            terminatingQueue.Remove(PCB);
        }

        public int Fork(PCB parent)
        {
            if (parent == PCB.Null)
                return -1;

            if (!kernel.AllocateMemoryForFork(parent, out (int, int) childMemoryBounds))
                return -1;

            if (!kernel.CopyMemory((parent.registers.BR, parent.registers.BR + parent.registers.SL - 1), childMemoryBounds, parent.PID))
                return -1;

            var child = ChildPCB(parent, childMemoryBounds);
            if (child == PCB.Null)
                return -1;

            child.ArrivalTime = kernel.TickCount();

            AddToParentChildList(child);
            child.status = ProgramStatus.Ready;
            child.LastReadyTime = kernel.TickCount();
            RegisterProcess(child, readyQueues[0]);

            kernel.Log(LogCatalog.Fork(parent, child));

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

            kernel.Log(LogCatalog.Exit(PCB, exitCode));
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
