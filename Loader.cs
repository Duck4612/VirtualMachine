using System.Text;
using static VM.Loader;

namespace VM
{
    public class Loader: IProcessTask
    {
        public Loader(MainMemory memory)
        {
            this.memory = memory;
        }

        private readonly MainMemory memory;
        private bool verbose;
        private readonly Queue<LoadInfo> loadQueue = new();
        private LoadInfo? currentLoad;

        public struct LoadInfo
        {
            public string fileName;
            public int PID;
            public int loadIndex;
            public bool verbose;
        }

        public bool Step(int pid)
        {
            if (currentLoad == null)
            {
                if (loadQueue.Count == 0)
                    return false;

                currentLoad = loadQueue.Dequeue();
            }

            if (!LoadNextByte(currentLoad.Value))
            {
                currentLoad = null;
            }

            return currentLoad != null || loadQueue.Count > 0;
        }

        public int? AddFileToLoad(string bFile, bool verbose)
        {
            try
            {
                using var fs = new FileStream(bFile, FileMode.Open, FileAccess.Read);
                using var reader = new BinaryReader(fs, Encoding.ASCII);

                int bSize = reader.ReadInt32();
                int PC = reader.ReadInt32();
                int loaderAddress = reader.ReadInt32();

                if (!ValidLoad(bSize, loaderAddress))
                    return null;

                var pcb = memory.RegisterProgram(bSize, PC, loaderAddress, verbose);

                var loadInfo = new LoadInfo
                {
                    fileName = bFile,
                    PID = pcb.PID,
                    loadIndex = loaderAddress,
                    verbose = verbose
                };

                loadQueue.Enqueue(loadInfo);

                return loadInfo.PID;
            }
            catch (Exception ex)
            {
                var message = $"Error loading '{bFile}': {ex.Message}";
                memory.SetError(message);
                VerboseLog(message);
                return null;
            }
        }


        private bool LoadNextByte(LoadInfo loadInfo)
        {
            verbose = loadInfo.verbose;
            var pcb = memory.GetPCB(loadInfo.PID)!;

            try
            {
                using var fs = new FileStream(loadInfo.fileName, FileMode.Open, FileAccess.Read);
                using var reader = new BinaryReader(fs, Encoding.ASCII);

                int headerSize = 12;
                int offsetInProgram = loadInfo.loadIndex - pcb.lowerMemoryLimit;

                fs.Seek(headerSize + offsetInProgram, SeekOrigin.Begin);

                byte dataByte = reader.ReadByte();
                VerboseLog($"Loaded byte {dataByte} into address {loadInfo.loadIndex} for program {loadInfo.PID}");

                memory.SetMemory(loadInfo.loadIndex++, dataByte);

                if (loadInfo.loadIndex > pcb.upperMemoryLimit)
                {
                    VerboseLog($"Finished loading program {loadInfo.PID}");
                    memory.SetProgramStatus(loadInfo.PID, ProgramStatus.Ready);
                    return false;
                }

                currentLoad = loadInfo;
                return true;
            }
            catch (Exception ex)
            {
                var message = $"Error loading '{loadInfo.fileName}': {ex.Message}";
                memory.SetError(message);
                VerboseLog(message);
                return false;
            }
        }


        public bool ValidLoad(int bSize, int loaderAddress)
        {
            var lowerMemoryLimit = loaderAddress;
            var upperMemoryLimit = loaderAddress + bSize - 1;
            if (lowerMemoryLimit < 0)
            {
                var message = "Loader Address (" + lowerMemoryLimit + ") is negative";
                memory.SetError(message);
                VerboseLog(message);
                return false;
            }

            if (upperMemoryLimit > memory.MemorySize())
            {
                var message = "Program upper loading location (" + upperMemoryLimit + ") exceeds memory bounds (" + memory.MemorySize() + ")";
                memory.SetError(message);
                VerboseLog(message);
                return false;
            }

            foreach (var process in memory.processTable)
            {
                int existingStart = process.Value.lowerMemoryLimit;
                int existingEnd = process.Value.upperMemoryLimit;
                int newStart = lowerMemoryLimit;
                int newEnd = upperMemoryLimit;
                if ((newStart <= existingEnd && newStart >= existingStart) || (newEnd <= existingEnd && newEnd >= existingStart))
                {
                    var message = "Program bounds (" + newStart + "-" + newEnd + ") overlaps with existing program (" + process.Key + ") bounds (" + existingStart + "-" + existingEnd + ")" ;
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
    }
}