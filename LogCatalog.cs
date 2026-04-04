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

        public static LogInfo TimeQuantumExpired(PCB PCB, int cpuIndex)
        {
            var message = $"CPU {cpuIndex}: Time quantum expired for PID {PCB.PID}";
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
            string message = "";
            if (PCBs.Count > 0)
            {
                message += "PIDs ";
                foreach (var PCB in PCBs)
                {
                    message += $" {PCB.PID}";
                }
                message += $" finished waiting on {waitable} at tickcount {tickCount}";
            }

            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Scheduler;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.Process ========================
        public static LogInfo PCBRegistered(PCB PCB)
        {
            var message = $"Registered PCB PID {PCB.PID} (Arrival={PCB.ArrivalTime})";
            var level = VerboseLevel.Info;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Reaping(PCB PCB)
        {
            var message = $"Reaping {PCB.PID}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.Error;
            return Log(message, level, flag);
        }

        public static LogInfo StatusChange(PCB PCB, ProgramStatus oldStatus, ProgramStatus newStatus)
        {
            var message = $"Process {PCB.PID} status changing from {oldStatus} to {newStatus}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Fork(PCB parent, PCB child)
        {
            var message = $"Fork: Parent {parent.PID} -> Child {child.PID}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo WaitForChild(PCB parent)
        {
            var message = $"PID {parent.PID} waiting for child process";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Process;
            return Log(message, level, flag);
        }

        public static LogInfo Exit(PCB PCB, int exitCode)
        {
            var message = $"PID {PCB.PID} exited | ExitCode: {exitCode} | Status: {(PCB.IsZombie ? "Zombie" : (PCB.Parent == PCB.Null ? "Orphan" : "Standard"))}";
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
        public static LogInfo TrapInvoked(int cpuIndex, PCB PCB, INTRPT interrupt)
        {
            var message = $"CPU {cpuIndex}: PID {PCB.PID} invoked trap {interrupt}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Trap;
            return Log(message, level, flag);
        }
        //======================== VerboseFlags.CPU ========================
        public static LogInfo InstructionExecuted(int cpuIndex, PCB PCB)
        {
            var message = $"CPU {cpuIndex}: Executed instruction for PID {PCB.PID}";    //somehow wire to also get the instruction in the message?
            var level = VerboseLevel.Trace;
            var flag = VerboseFlags.CPU;
            return Log(message, level, flag);
        }

        public static LogInfo ContextSwitch(int cpuIndex, PCB from, PCB to)
        {
            var message = $"CPU {cpuIndex}: Context switch {from.PID} → {to.PID}";
            var level = VerboseLevel.Debug;
            var flag = VerboseFlags.CPU;
            return Log(message, level, flag);
        }

        //======================== VerboseFlags.Queue ========================
        public static LogInfo Enqueue(PCB PCB, ProcessQueue queue)
        {
            var message = $"PID {PCB.PID} enqueued to {queue.Name}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Queue;
            return Log(message, level, flag);
        }
        public static LogInfo Dequeue(PCB PCB, ProcessQueue queue)
        {
            var message = $"PID {PCB.PID} dequeued from {queue.Name}";
            var level = VerboseLevel.Detailed;
            var flag = VerboseFlags.Queue;
            return Log(message, level, flag);
        }
        public static LogInfo PeekQueue(PCB PCB, ProcessQueue queue)
        {
            var message = $"PID {PCB.PID} peeked in {queue.Name}";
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
        public static LogInfo ProcessKilled(PCB pcb, ErrorCode code)
        {
            var message = $"PID {pcb.PID} terminated due to {code}";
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
    }
}