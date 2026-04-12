//Info
//  Fork
//  Exit
//  ContextSwitch
//  QuantumExpired
//  ProcessKilled
//  ProcessBlocked
//Detailed
//  Scheduling decisions
//  Queue movement
//  Trap invoked
//  Status change
//Debug
//  Memory allocation
//  Timeslice record
//  Continue scheduling
//Trace
//  Memory read/write
//  Instruction-level execution
namespace VM
{
    public static class LogCatalog
    {
        private static LogInfo Log(string message, VerboseLevel level, VerboseFlags flag) => new (message, level, flag);

        //======================== VerboseFlags.Scheduler ========================


        public static LogInfo PCBQueueLevelAdjusted(PCB PCB, double successRate)
        {
            var message = $"{successRate * 100,2}% of timeslices for {PCB.PID} finished without preemption -> Queue Level set to {PCB.QueueLevel}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }
        public static LogInfo SchedulingDecision(int cpuIndex, PCB previous, PCB next, int quantum)
        {
            var message = $"CPU {cpuIndex}: Scheduling {next.PID} (Previous: {previous.PID}) from queue level {next.QueueLevel} with a time quantum of {quantum}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        public static LogInfo TimeQuantumExpired(int PID, int cpuIndex)
        {
            var message = $"CPU {cpuIndex}: Time quantum expired for PID {PID}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        public static LogInfo SchedulingAlgorithmSet(ISchedulingAlgorithm algorithm)
        {
            var message = $"Scheduling algorithm set to {algorithm}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        public static LogInfo TimeSliceFinished(PCB PCB)
        {
            var message = $"Finished timeslice for PID {PCB.PID} with queue level {PCB.QueueLevel} and {PCB.TimeSlicesUsed} time slices since queue level evaluation";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        public static LogInfo ProcessesWakingUp(List<PCB> PCBs, int tickCount, IWaitable waitable)
        {
            var PIDs = new List<int>();
            foreach (var pcb in PCBs)
            {
                PIDs.Add(pcb.PID);
            }
            string message = "";
            if (PIDs.Count > 0)
            {
                message += "PIDs ";
                foreach (var PID in PIDs)
                {
                    message += $" {PID}";
                }
                message += $" finished waiting on {waitable} at tickcount {tickCount}";
            }

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.Process ========================
        public static LogInfo PCBRegistered(int PID, int now)
        {
            var message = $"Registered PCB PID {PID} (Arrival={now})";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Reaping(int PID)
        {
            var message = $"Reaping {PID}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Error;
            return Log(message, level, flag);
        }

        public static LogInfo StatusChange(int PID, ProgramStatus oldStatus, ProgramStatus newStatus)
        {
            var message = $"Process {PID} status changing from {oldStatus} to {newStatus}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Fork(int parent, int child)
        {
            var message = $"Fork: Parent {parent} -> Child {child}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo WaitForChild(int PID)
        {
            var message = $"PID {PID} waiting for child process";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Exit(PCB PCB, int exitCode)
        {
            var message = $"PID {PCB.PID} exited | ExitCode: {exitCode} | Status: {(PCB.ParentPID == PCB.Null ? "Orphan" : PCB.Status)}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.Memory ========================


        public static LogInfo AllocateMemory(int lowerBound, int upperBound, MemorySection sectionType, int PID)
        {
            var message = $"Allocated {sectionType} Memory Block [{lowerBound}-{upperBound}] for PID {PID}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Memory;
            return Log(message, level, flag);
        }

        public static LogInfo AllocateMemoryFork(int lowerBound, int upperBound, int PID)
        {
            var message = $"Allocated [{lowerBound}-{upperBound}] for child of PID {PID}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Memory;
            return Log(message, level, flag);
        }

        public static LogInfo CopyMemory(int fromStart, int fromEnd, int toStart, int toEnd)
        {
            var message = $"Copying {fromStart}-{fromEnd} to {toStart}-{toEnd}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Memory;
            return Log(message, level, flag);
        }

        public static LogInfo FreeMemory(int lowerBound, int upperBound)
        {
            var message = $"Freed [{lowerBound}-{upperBound}]";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Memory;
            return Log(message, level, flag);
        }
        //======================== VerboseFlags.Trap ========================
        public static LogInfo TrapInvoked(int cpuIndex, int PID, INTRPT interrupt)
        {
            var message = $"CPU {cpuIndex}: PID {PID} invoked trap {interrupt}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Trap;
            return Log(message, level, flag);
        }
        //======================== VerboseFlags.CPU ========================
        public static LogInfo InstructionExecuted(int cpuIndex, int PID)
        {
            var message = $"CPU {cpuIndex}: Executed instruction for PID {PID}";    //somehow wire to also get the instruction in the message?
            var level = VerboseLevel.Trace;
            var flag = VerboseFlags.CPU;
            return Log(message, level, flag);
        }

        public static LogInfo InstructionExecution(INSTR Instr, int PC, int PID)
        {
            var message = $"PID {PID} | PC {PC} | Instr {Instr}";    //somehow wire to also get the instruction in the message?
            var level = VerboseLevel.Trace;
            var flag = VerboseFlags.CPU;
            return Log(message, level, flag);
        }

        public static LogInfo ContextSwitch(int cpuIndex, int from, int to)
        {
            var message = $"CPU {cpuIndex}: Context switch {from} → {to}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.CPU;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.Queue ========================
        public static LogInfo Enqueue(int PID, ProcessQueue queue)
        {
            var message = $"PID {PID} enqueued to {queue.Name}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Queue;
            return Log(message, level, flag);
        }
        public static LogInfo Dequeue(int PID, ProcessQueue queue)
        {
            var message = $"PID {PID} dequeued from {queue.Name}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Queue;
            return Log(message, level, flag);
        }
        public static LogInfo PeekQueue(int PID, ProcessQueue queue)
        {
            var message = $"PID {PID} peeked in {queue.Name}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Queue;
            return Log(message, level, flag);
        }

        public static LogInfo QueueDump(ProcessQueue queue)
        {
            var message = queue.ToString();
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Queue;
            return new LogInfo(message, level, flag);
        }

        //======================== VerboseFlags.Error ========================
        public static LogInfo ProcessKilled(int PID, ErrorCode code)
        {
            var message = $"PID {PID} terminated due to {code}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.Error;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.IPC ========================
        public static LogInfo SemaphoreCreated(int pid, int initialCount, string name)
        {
            var message = $"PID {pid} created semaphore | InitialCount: {initialCount}  | Key: {name}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo SemaphoreWait(int pid, bool acquiredImmediately, string name)
        {
            var message = acquiredImmediately
                ? $"PID {pid} acquired semaphore | Key: {name}"
                : $"PID {pid} waiting on semaphore | Key: {name}";

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }

        public static LogInfo SemaphoreSignal(int pid, bool wokeProcess, string name)
        {
            var message = wokeProcess
                ? $"PID {pid} signaled semaphore (woke waiting process) | Key: {name}"
                : $"PID {pid} signaled semaphore (incremented count) | Key: {name}";

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo MutexCreated(int pid, string name)
        {
            var message = $"PID {pid} created mutex | Key: {name}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo MutexLock(int pid, bool acquired, string name)
        {
            var message = acquired
                ? $"PID {pid} acquired mutex | Key: {name}"
                : $"PID {pid} waiting for mutex | Key: {name}";

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo MutexUnlock(int pid, bool passedToNext, string name)
        {
            var message = passedToNext
                ? $"PID {pid} released mutex (ownership transferred) | Key: {name}"
                : $"PID {pid} released mutex (now free) | Key: {name}";

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo SharedMemoryCreated(int pid, string key, int size)
        {
            var message = $"PID {pid} created shared memory | Size: {size} | Key: {key}";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }
        public static LogInfo SharedMemoryAttached(int pid, string key)
        {
            var message = $"PID {pid} attached to shared memory | Key: {key}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }

        public static LogInfo SharedMemoryDetached(int pid, string key)
        {
            var message = $"PID {pid} detached from shared memory | Key: {key}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.IPC;
            
            return Log(message, level, flag);
        }

        public static LogInfo SharedMemoryUnlinked(int pid, string key, int remainingAttached)
        {
            var message = remainingAttached == 0
                ? $"PID {pid} unlinked shared memory | Key: {key}"
                : $"PID {pid} unlinked shared memory | Key: {key} (still attached by {remainingAttached} processes)";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.IPC;
            return Log(message, level, flag);
        }

        //======================== Paging / Frames ========================

        public static LogInfo FrameAllocated(int pid, int frame)
        {
            var message = $"PID {pid}: Allocated frame {frame}";
            return Log(message, VerboseLevel.Debug, VerboseFlags.Memory);
        }

        public static LogInfo FrameFreed(int pid, int frame)
        {
            var message = $"PID {pid}: Freed frame {frame}";
            return Log(message, VerboseLevel.Debug, VerboseFlags.Memory);
        }

        public static LogInfo PageMapped(int pid, int page, int frame, bool shared = false)
        {
            var type = shared ? "SHARED" : "PRIVATE";
            var message = $"PID {pid}: Mapped page {page} | frame {frame} ({type})";
            return Log(message, VerboseLevel.Debug, VerboseFlags.Memory);
        }

        public static LogInfo PageUnmapped(int pid, int page, int frame)
        {
            var message = $"PID {pid}: Unmapped page {page} from frame {frame}";
            return Log(message, VerboseLevel.Debug, VerboseFlags.Memory);
        }

        public static LogInfo AddressTranslated(int pid, int va, int pa)
        {
            var message = $"PID {pid}: VA {va} | PA {pa}";
            return Log(message, VerboseLevel.Trace, VerboseFlags.Memory);
        }

        public static LogInfo PageCopied(int pid, int fromFrame, int toFrame)
        {
            var message = $"PID {pid}: Copied frame {fromFrame} | frame {toFrame}";
            return Log(message, VerboseLevel.Debug, VerboseFlags.Memory);
        }
    }
}