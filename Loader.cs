using System;
using System.Net.NetworkInformation;
using System.Text;

namespace VM
{
    public class Loader
    {
        //how to handle:
        //out of bounds loading
        //overlap loading
        //these cause errors to be error dumped

        public Loader(MainMemory memory)
        {
            this.memory = memory;
        }

        private readonly MainMemory memory;
        private bool verbose;
        public void Load(string bFile) => Load(bFile, false);
        public void Load(string bFile, bool verbose)
        {
            this.verbose = verbose;

            try
            {
                using var fs = new FileStream(bFile, FileMode.Open, FileAccess.Read);
                using var reader = new BinaryReader(fs, Encoding.ASCII);

                var pInfo = memory.CreateProgramInfo(
                    bFile,
                    reader.ReadInt32(),
                    reader.ReadInt32(),
                    reader.ReadInt32()
                );

                if (!ValidLoad(memory, pInfo))
                    return;

                memory.RegisterProgram(pInfo);

                VerboseLog("Loader beginning loading into main memory...");
                VerboseLog("Program Name: " + pInfo.programName);
                VerboseLog("Byte Size: " + pInfo.bSize);
                VerboseLog("PC: " + pInfo.PC);
                VerboseLog("Loader Address: " + pInfo.loaderAddress);

                for (int i = pInfo.loaderAddress; i < pInfo.bSize + pInfo.loaderAddress; i++)
                {
                    memory.SetMemory(i, reader.ReadByte());
                    VerboseLog("Byte: " + memory.GetMemory(i));
                }

                VerboseLog("Loaded");
                memory.SetProgramStatus(pInfo, MainMemory.ProgramStatus.Ready);
            }
            catch (FileNotFoundException)
            {
                ReportLoadError($"Binary file '{bFile}' not found.");
            }
            catch (UnauthorizedAccessException)
            {
                ReportLoadError($"Access denied when loading '{bFile}'.");
            }
            catch (EndOfStreamException)
            {
                ReportLoadError($"Binary file '{bFile}' is malformed or incomplete.");
            }
            catch (IOException ex)
            {
                ReportLoadError($"I/O error while loading '{bFile}': {ex.Message}");
            }
        }


        public bool ValidLoad(MainMemory memory, MainMemory.ProgramInfo pInfo)
        {
            if (pInfo.loaderAddress < 0)
            {
                var message = "Loader Address (" + pInfo.loaderAddress + ") is negative for " + pInfo.programName;
                memory.SetError(message);
                VerboseLog(message);
                return false;
            }

            if (pInfo.loaderAddress + pInfo.bSize > memory.MemorySize())
            {
                int upperBound = pInfo.loaderAddress + pInfo.bSize;
                var message = "Load attempt bounds (" + pInfo.loaderAddress + " " + upperBound + ") exceeds memory bounds (" + memory.MemorySize() + ") for " + pInfo.programName;
                memory.SetError(message);
                VerboseLog(message);
                return false;
            }

            foreach (var program in memory.programDirectory)
            {
                int existingStart = program.Value.loaderAddress;
                int existingEnd = program.Value.loaderAddress + program.Value.bSize;
                int newStart = pInfo.loaderAddress;
                int newEnd = pInfo.loaderAddress + pInfo.bSize;
                if ((newStart <= existingEnd && newStart >= existingStart) || (newEnd <= existingEnd && newEnd >= existingStart))
                {
                    var message = "Program " + pInfo.programName + " (" + newStart + "-" + newEnd + ") overlaps with existing program " + program.Key + " (" + existingStart + "-" + existingEnd + ")" ;
                    memory.SetError(message);
                    VerboseLog(message);
                    return false;
                }
            }

            return true;
        }

        private void VerboseLog(string message)
        {
            if (verbose)
                Console.WriteLine(message);
        }

        private void ReportLoadError(string message)
        {
            memory.SetError(message);
            VerboseLog(message);
        }

    }
}