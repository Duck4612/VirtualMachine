namespace VM
{
    public class LoaderManager
    {
        private readonly Kernel kernel;
        private readonly List<ProgramArrival> arrivalQueue;
        private readonly Action<int, byte> Write;
        public LoaderManager(Kernel kernel, Action<int, byte> Write)
        {
            this.kernel = kernel;
            this.Write = Write;
            arrivalQueue = new();
        }

        public void SubmitPrograms(List<(string path, int arrival)> programs)
        {
            foreach (var (path, arrival) in programs)
            {
                arrivalQueue.Add(new ProgramArrival(path, arrival));
            }
        }

        public KernelResult HandleRequest(LoaderRequest request)
        {

        }

        public void AdmitArrivals(int tickCount)
        {
            var arrivals = arrivalQueue
                .Where(process => process.ArrivalTime <= tickCount)
                .ToList();

            foreach (var arrival in arrivals)
            {
                var path = arrival.Path;
                var loadResult = Loader.ExtractHeader(path);
                if (ValidLoad(loadResult))
                    kernel.RegisterPCB(loadResult.Info!);

                arrivalQueue.Remove(arrival);
            }
        }


        private bool ValidLoad(LoadResult loadResult)
        {
            var loadInfo = loadResult.Info;
            if (!loadResult.Success)
            {
                if (loadResult.Error != null)
                {
                    kernel.LogError(loadResult.Error!.Value, PID: 0, loadResult.ErrorMessage);
                }
                else
                {
                    kernel.LogError(ErrorCode.InvalidLoadInfo, PID: 0, loadResult.ErrorMessage);
                }
                return false;
            }

            if (loadInfo == null)
            {
                kernel.LogError(ErrorCode.InvalidLoadInfo, PID: 0, "Load result missing information about load");
                return false;
            }

            var addressLowerBound = loadInfo.LoaderAddress;
            var addressUpperBound = loadInfo.LoaderAddress + loadInfo.BSize - 1;

            if (!kernel.AllocateMemory(addressLowerBound, addressUpperBound))
            {
                // The specific error is logged in AllocateMemory, so we don't need to log it again here.
                return false;
            }

            return true;
        }

        public void LoadJobQueue()
        {
            var nextPCB = kernel.GetNextJob();
            while (nextPCB != PCB.Null)
            {
                LoadPCB(nextPCB);
                nextPCB = kernel.GetNextJob();
            }
        }

        private void LoadPCB(PCB PCB)
        {
            if (PCB == PCB.Null)
                return;
            Loader.LoadPCB(PCB, Write);
            kernel.MemoryDump(PCB);
            kernel.SetStatus(PCB, ProgramStatus.Ready);
        }

        public void LS()
        {
            foreach (var file in Directory.GetFiles(".", "*.osx"))
            {
                Console.WriteLine(Path.GetFileName(file));
            }
        }
    }
}