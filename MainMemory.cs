using System.Reflection.Metadata.Ecma335;

namespace VM
{
    public class MainMemory(int MemoryLength = 100000)
    {

        private readonly byte[] memory = new byte[MemoryLength];
        private readonly string[] errors = new string[100000];
        private int errorIndex = 0;
        private int PIDCounter = 1;

        public Dictionary<int, PCB> processTable = new();
        public Dictionary<int, string> processNames = new();

        private int? newQueueHead = null;
        private int? newQueueTail = null;
        private int? readyQueueHead = null;
        private int? readyQueueTail = null;
        private int? waitingQueueHead = null;
        private int? waitingQueueTail = null;
        private int? terminatedQueueHead = null;
        private int? terminatedQueueTail = null;


        public void SetMemory(int index, byte Byte) => memory[index] = Byte;
        
        public byte GetMemory(int index) => memory[index];
        
        public void SetError(string error) => errors[errorIndex++] = error;
        
        public PCB? GetPCB(int PID) => processTable.TryGetValue(PID, out PCB? value) ? value : null;
        
        public int MemorySize() => memory.Length;

        public int PIDFromName(string programName)
        {
            foreach (var entry in processNames)
            {
                if (entry.Value == programName)
                {
                    return entry.Key;
                }
            }
            return -1; // Program name not found
        }

        public PCB RegisterProgram(int bSize, int PC, int loaderAddress,bool verbose)
        {
            var pcb = new PCB(PIDCounter++, bSize, PC, loaderAddress, verbose);
            if (newQueueTail is null)
            {
                newQueueHead = newQueueTail = pcb.PID;
            }
            else
            {
                var tailPCB = GetPCB(newQueueTail.Value);
                tailPCB!.PIDQueuePointer = pcb.PID;
                newQueueTail = pcb.PID;
            }
            processTable[pcb.PID] = pcb;
            return pcb;
        }

        public int? ReadyQueueHead() => readyQueueHead;

        public bool SetProgramStatus(int PID, ProgramStatus newStatus)
        {
            var pcb = GetPCB(PID);
            if (pcb is null)
            {
                SetError("Program " + PID + " not found in program directory to set status.");
                return false;
            }

            //update this to prevent invalid status changes
            switch (newStatus)
            {
                case ProgramStatus.New:
                    SetError("Invalid attempt to return " + PID + " to 'New' status");
                    return false;
                case ProgramStatus.Ready:
                    if (pcb.status != ProgramStatus.New && pcb.status != ProgramStatus.Waiting)
                    {
                        SetError("Invalid attempt to set " + PID + " to 'Ready' status from " + pcb.status);
                        return false;
                    }
                    if (pcb.status == ProgramStatus.Waiting)
                    {
                        waitingQueueHead = GetPCB(waitingQueueHead!.Value)!.PIDQueuePointer;
                        if (waitingQueueHead is null)
                        {
                            waitingQueueTail = null;
                        }
                    }
                    if (pcb.status == ProgramStatus.New)
                    {
                        newQueueHead = GetPCB(newQueueHead!.Value)!.PIDQueuePointer;
                        if (newQueueHead is null)
                        {
                            newQueueTail = null;
                        }
                    }
                    if (readyQueueTail is null)
                    {
                        readyQueueHead = readyQueueTail = PID;
                    }
                    else
                    {
                        var tailPCB = GetPCB(readyQueueTail.Value);
                        tailPCB!.PIDQueuePointer = PID;
                        readyQueueTail = PID;
                    }
                    pcb.status = newStatus;
                    return true;
                case ProgramStatus.Running:
                    if (pcb.status != ProgramStatus.Ready)
                    {
                        SetError("Invalid attempt to set " + PID + " to 'Running' status from " + pcb.status);
                        return false;
                    }
                    readyQueueHead = GetPCB(readyQueueHead!.Value)!.PIDQueuePointer;
                    if (readyQueueHead is null)
                    {
                        readyQueueTail = null;
                    }
                    else
                    {
                        var headPCB = GetPCB(readyQueueHead.Value);
                        headPCB!.PIDQueuePointer = null;
                        readyQueueTail = PID;
                    }
                        pcb.status = newStatus;
                    return true;
                case ProgramStatus.Waiting:
                    if (pcb.status != ProgramStatus.Running)
                    {
                        SetError("Invalid attempt to set " + PID + " to 'Waiting' status from " + pcb.status);
                        return false;
                    }
                    if (waitingQueueTail is null)
                    {
                        waitingQueueHead = waitingQueueTail = PID;
                    }
                    else
                    {
                        var tailPCB = GetPCB(waitingQueueTail.Value);
                        tailPCB!.PIDQueuePointer = PID;
                        waitingQueueTail = PID;
                    }
                    pcb.status = newStatus;
                    return true;
                case ProgramStatus.Terminated:
                    if (pcb.status != ProgramStatus.Running)
                    {
                        SetError("Invalid attempt to set " + PID + " to 'Terminated' status from " + pcb.status);
                        return false;
                    }
                    if (terminatedQueueTail is null)
                    {
                        terminatedQueueHead = terminatedQueueTail = PID;
                    }
                    else
                    {
                        var tailPCB = GetPCB(terminatedQueueTail.Value);
                        tailPCB!.PIDQueuePointer = PID;
                        terminatedQueueTail = PID;
                    }
                    pcb.status = newStatus;
                    return true;
                default:
                    SetError("Invalid status " + newStatus + " for program " + PID);
                    return false;
            }
        }

        public void CoreDump(bool verbose)
        {
            foreach (var PID in processTable.Keys)
            {
                CoreDump(PID, verbose);
                Console.WriteLine();
            }
        }

        public void CoreDump(int PID, bool verbose)
        {
            var pcb = GetPCB(PID);
            if (pcb is null)
            {
                Console.WriteLine("No core dump available for program: " + PID);
                return;
            }

            VerboseLog("Core Dump for Program: " + PID, verbose);

            for (int i = pcb!.lowerMemoryLimit; i <= pcb.upperMemoryLimit; i++)
            {
                Console.WriteLine(i + " " + GetMemory(i));
            }
            Console.WriteLine();
        }

        public void ErrorDump(bool verbose)
        {
            for (int i = 0; i < errorIndex; i++)
            {
                Console.WriteLine(errors[i]);
            }
        }

        public void ErrorDump(string programName, bool verbose)
        {
            for (int i = 0; i < errorIndex; i++)
            {
                Console.WriteLine(errors[i]);
            }
        }

        private void VerboseLog(string message, bool verbose)
        {
            if (verbose)
                Console.WriteLine(message);
        }
    }
}