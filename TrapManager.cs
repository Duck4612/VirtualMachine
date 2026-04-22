namespace VM
{
    public class TrapManager(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;
        private static readonly Random rng = new();

        private static void Output(string message) => Console.WriteLine(message);

        public IKernelResult HandleRequest(TrapRequest request)
        {
            var result = HandleTrap(request.PCB, request.CpuIndex, request.Interrupt);
            return result;
        }

        private bool TryReadStringArg(int PID, int address, out string value)
        {
            var result = kernel.Request(new MemoryRequest.ReadString(PID, address));
            if (!result.Success)
            {
                value = string.Empty;
                return false;
            }

            value = result.Data;
            return true;
        }

        private static int IPCAddress(PCB PCB) => PCB.registers.R0; //Assume IPC key is passed in R0 for all IPC-related traps
        private static int IPCValue(PCB PCB) => PCB.registers.R1; //Assume IPC value is passed in R1 for all IPC-related traps
        private static void SetIPCResult(PCB PCB, int result) => PCB.registers.R0 = result; //Assume IPC result is returned in R0 for all IPC-related traps

        public IKernelResult HandleTrap(PCB PCB, int cpuIndex, INTRPT interrupt)
        {
            var PID = PCB.PID;
            kernel.Log(LogCatalog.TrapInvoked(cpuIndex, PID, interrupt));
            switch (interrupt)
            {
                case INTRPT.Halt:
                    kernel.Request(new ProcessRequest.SetStatus(PID: PID, Status: ProgramStatus.Terminated));
                    break;
                case INTRPT.Fork:
                    kernel.Request(new ProcessRequest.Fork(PID, cpuIndex));
                    break;
                case INTRPT.Wait:
                    kernel.Request(new ProcessRequest.Wait(PID: PID, CpuIndex: cpuIndex));
                    break;
                case INTRPT.Exit:
                    PCB.ExitCode = PCB.registers.Z;
                    kernel.Request(new ProcessRequest.Exit(PID: PID));
                    kernel.Log(LogCatalog.Exit(PCB, PCB.ExitCode));
                    break;
                case INTRPT.SemInit or INTRPT.SyncWait or INTRPT.SyncSignal or INTRPT.SyncRelease or INTRPT.MutexInit:
                    if (!ProcessSyncObjectTrap(PCB, interrupt))
                        return KernelResult.Fail();
                    break;
                case INTRPT.ShmOpen or INTRPT.ShmAt or INTRPT.ShmDt or INTRPT.ShmUnlink:
                    if (!SharedMemoryTrap(PCB, interrupt))
                        return KernelResult.Fail();
                    break;
                case INTRPT.Print0:
                    Output($"[PID {PCB.PID}] register 0 is {PCB.registers.R0}");
                    break;
                case INTRPT.Print1:
                    Output($"[PID {PCB.PID}] register 1 is {PCB.registers.R1}");
                    break;
                case INTRPT.Print2:
                    Output($"[PID {PCB.PID}] register 2 is {PCB.registers.R2}");
                    break;
                case INTRPT.Print3:
                    Output($"[PID {PCB.PID}] register 3 is {PCB.registers.R3}");
                    break;
                case INTRPT.Print4:
                    Output($"[PID {PCB.PID}] register 4 is {PCB.registers.R4}");
                    break;
                case INTRPT.Print5:
                    Output($"[PID {PCB.PID}] register 5 is {PCB.registers.R5}");
                    break;
                case INTRPT.IOSimulation:
                    IOSimulation(PCB);
                    break;
                case INTRPT.QueueLevelOutput:
                    Output($"PID {PCB.PID} current queue level: {PCB.QueueLevel}");
                    kernel.Request(new ProcessRequest.SetStatus(PID: PCB.PID, Status: ProgramStatus.Ready));
                    break;
                case INTRPT.Sleep:
                    PCB.WakeupTime = PCB.registers.R0 + kernel.TickCount();
                    kernel.Request(new IORequest.Sleep(PCB: PCB));
                    break;
                default:
                    kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidTrap, Timestamp: kernel.TickCount(), Message: $"Loading unknown interrupt: {interrupt}", PID: PCB.PID));
                    kernel.Request(new ProcessRequest.SetStatus(PID: PID, Status: ProgramStatus.Terminated));
                    break;
            }

            return KernelResult.Ok();
        }

        private bool ProcessSyncObjectTrap(PCB PCB, INTRPT intrpt)
        {
            if (!TryReadStringArg(PCB.PID, IPCAddress(PCB), out var key))
                return false;

            IPCRequest request = intrpt switch
            {
                INTRPT.SemInit => new IPCRequest.CreateSemaphore(PID: PCB.PID, Key: key, InitialCount: IPCValue(PCB)),
                INTRPT.MutexInit => new IPCRequest.CreateMutex(PID: PCB.PID, key),
                INTRPT.SyncWait => new IPCRequest.Wait(PCB, key),
                INTRPT.SyncRelease => new IPCRequest.Release(PCB, key),
                INTRPT.SyncSignal => new IPCRequest.Signal(PCB: PCB, key),
                _ => throw new Exception("Invalid interrupt for ProcessSyncObjectTrap")
            };

            var result = kernel.Request(request);
            return result.Success;
        }

        private bool SharedMemoryTrap(PCB PCB, INTRPT intrpt)
        {
            if (!TryReadStringArg(PCB.PID, IPCAddress(PCB), out var key))
                return false;

            var address = IPCAddress(PCB);
            var value = IPCValue(PCB);
            int resultValue;

            switch (intrpt)
            {
                case INTRPT.ShmOpen:
                {
                    var result = kernel.Request(new MemoryRequest.CreateSharedRegion(Key: key, Size: value, Owner: PCB.PID));
                    if (!result.Success)
                        return false;
                    resultValue = result.Data;
                    SetIPCResult(PCB, result.Data);
                    break;
                }
                case INTRPT.ShmAt:
                {
                    var result = kernel.Request(new MemoryRequest.AttachSharedRegion(Key: key, PID: PCB.PID));
                    if (!result.Success)
                        return false;
                    SetIPCResult(PCB, result.Data);
                    break;
                }
                case INTRPT.ShmDt:
                {
                    kernel.Request(new MemoryRequest.DetachSharedRegion(Key: key, PID: PCB.PID));
                    break;
                }
                case INTRPT.ShmUnlink:
                {
                    kernel.Request(new MemoryRequest.UnlinkSharedRegion(Key: key, PID: PCB.PID));
                    break;
                }
            }
            return true;
        }

        private void IOSimulation(PCB PCB)
        {
            PCB.registers.R1 += 1; //increment total cpu count
            PCB.registers.R3 -= 1; //decrement remaining cpu time
            var R3 = PCB.registers.R3;
            var R4 = PCB.registers.R4;
            var R5 = PCB.registers.R5;
            var random = rng.Next(1, R4 + R5 + 1);
            
            if (R3 > 0)
            {
                PCB.registers.PC -= Interpreter.InstructionSize; //repeat instruction until cpu time is up
            }

            if (random > R4)
            {
                //Output($"Process {PCB.PID} rolled {random} (expected ratio of {R4}:{R5}) | IO Instruction #{++PCB.registers.R2,-5} | CPU Instruction #{PCB.registers.R1,-5} | Instructions Remaining #{PCB.registers.R3,-5}");
                kernel.Request(new ProcessRequest.SetStatus(PID: PCB.PID, Status: ProgramStatus.Ready));
            }
        }

    }
}