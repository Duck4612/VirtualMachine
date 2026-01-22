using System;
using System.Net.NetworkInformation;

namespace VM
{
    public class MainMemory(int MemoryLength = 100000)
    {

        private readonly byte[] memory = new byte[MemoryLength];
        private readonly string[] errors = new string[100000];
        private int errorIndex = 0;

        public Dictionary<string, ProgramInfo> programDirectory = new();

        public struct ProgramInfo
        {
            //PCB (process control block)
            //process state
            //process number
            //process counter
            //registers
            //memory limits (where it is etc)
            //list of open files
            public int bSize, PC, loaderAddress;
            public string programName, infoMessage;
            public ProgramStatus status;
        }

        public enum ProgramStatus
        {
            New,
            Ready,
            Running,
            Waiting,
            Terminated,
            None
        }

        public void SetMemory(int index, byte Byte)
        {
            memory[index] = Byte;
        }

        public byte GetMemory(int index)
        {
            return memory[index];
        }

        public void SetError(string error)
        {
            errors[errorIndex++] = error;
        }

        public ProgramInfo GetProgram(string programName)
        {
            if (!programDirectory.ContainsKey(programName))
            {
                SetError(programName + " not found in program directory.");
                return new ProgramInfo { programName = programName, status = ProgramStatus.None };
            }

            return programDirectory[programName];
        }

        public ProgramInfo CreateProgramInfo(string programName, int bSize, int PC, int loaderAddress)
        {
            return new ProgramInfo
            {
                bSize = bSize,
                PC = PC,
                loaderAddress = loaderAddress,
                programName = programName,
                infoMessage = "\nProgram Name: "+programName+"\nbyte size: "+bSize+"\nPC: "+PC+"\nLoader Address: "+loaderAddress,
                status = ProgramStatus.New
            };
        }

        public int MemorySize()
        {
            return memory.Length;
        }

        public void RegisterProgram(ProgramInfo pInfo)
        {
            if (pInfo.status != ProgramStatus.New)
            {
                SetError("Program '" + pInfo.programName + "' status must be New to register.");
                return;
            }

            if (programDirectory.ContainsKey(pInfo.programName))
            {
                //maybe change this to
                //pInfo.status = ProgramStatus.Terminated;
                SetError("Program '" + pInfo.programName + "' is already registered in program directory.");
                return;
            }

            programDirectory[pInfo.programName] = pInfo;
        }

        public void SetProgramStatus(ProgramInfo pInfo, ProgramStatus status)
        {
            if (!programDirectory.ContainsKey(pInfo.programName) || pInfo.status == ProgramStatus.None)
            {
                SetError("Program '" + pInfo.programName + "' not found in program directory to set status.");
                return;
            }

            switch (pInfo.status)
            {
                case ProgramStatus.New:
                    if (status != ProgramStatus.Ready)
                    {
                        SetError("Invalid status transition from New to " + status + " for program '" + pInfo.programName + "'.");
                        return;
                    }
                    break;
                case ProgramStatus.Ready:
                    if (status != ProgramStatus.Running)
                    {
                        SetError("Invalid status transition from Ready to " + status + " for program '" + pInfo.programName + "'.");
                        return;
                    }
                    break;
                case ProgramStatus.Running:
                    if (status != ProgramStatus.Ready && status != ProgramStatus.Waiting && status != ProgramStatus.Terminated)
                    {
                        SetError("Invalid status transition from Running to " + status + " for program '" + pInfo.programName + "'.");
                        return;
                    }
                    break;
                case ProgramStatus.Waiting:
                    if (status != ProgramStatus.Ready)
                    {
                        SetError("Invalid status transition from Waiting to " + status + " for program '" + pInfo.programName + "'.");
                        return;
                    }
                    break;
                case ProgramStatus.Terminated:
                    SetError("No valid transitions from Terminated for program '" + pInfo.programName + "'.");
                    return;
            }

            pInfo.status = status;
            programDirectory[pInfo.programName] = pInfo;
        }

        public void CoreDump(bool verbose)
        {
            foreach (var program in programDirectory.Keys)
            {
                CoreDump(program, verbose);
                Console.WriteLine();
            }
        }

        public void CoreDump(string programName, bool verbose)
        {
            var pInfo = GetProgram(programName);
            if (pInfo.status == ProgramStatus.None)
            {
                Console.WriteLine("No core dump available for program: " + programName);
                return;
            }

            if (verbose)             
            {
                Console.WriteLine("Core Dump for Program: " + pInfo.programName);
                Console.WriteLine("Program Size: " + pInfo.bSize);
                Console.WriteLine("Program PC: " + pInfo.PC);
                Console.WriteLine("Program Loader Address: " + pInfo.loaderAddress);
            }

            for (int i = pInfo.loaderAddress + 1; i < pInfo.loaderAddress + pInfo.bSize; i++)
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
    }
}