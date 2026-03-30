using System.Net;
using static VM.LoaderRequest;

namespace VM
{
    public class LoaderManager
    {
        private readonly Kernel kernel;
        private readonly List<ProgramArrival> arrivalQueue = [];

        public LoaderManager(Kernel kernel)
        {
            this.kernel = kernel;
            Directory.CreateDirectory(VMPaths.ProgramDirectory);
        }

        public IKernelResult HandleRequest(LoaderRequest request)
        {
            switch (request)
            {
                case SubmitPrograms r:
                    SubmitPrograms(r.Programs);
                    return KernelResult.Ok();
                case AdmitArrivals r:
                    AdmitArrivals(r.TickCount);
                    return KernelResult.Ok();
                case LoadJobQueue r:
                    LoadJobQueue();
                    return KernelResult.Ok();
                case ScheduleArrival r:
                    arrivalQueue.Add(new ProgramArrival(r.Path, r.Arrival));
                    return KernelResult.Ok();
                default:
                    return KernelResult.Fail("Unknown LoaderRequest");
            }
        }

        public void SubmitPrograms(List<(string path, int arrival)> programs)
        {
            foreach (var (path, arrival) in programs)
            {
                arrivalQueue.Add(new ProgramArrival(path, arrival));
            }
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
                    kernel.Request(new ProcessRequest.RegisterPCB(loadResult.Info!));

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
                    var errorInfo = new ErrorInfo(ErrorCode: loadResult.Error!.Value, Timestamp: kernel.TickCount(), Message: loadResult.ErrorMessage, PID: 0);
                    kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
                }
                else
                {
                    var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: loadResult.ErrorMessage, PID: 0);
                    kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
                }
                return false;
            }

            if (loadInfo == null)
            {
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: "Load result missing information about load", PID: 0);
                kernel.Request(new DiagnosticsRequest.LogError(ErrorInfo: errorInfo));
                return false;
            }

            return true;
        }

        public void LoadJobQueue()
        {
            var nextPCB = GetNextJob();
            while (nextPCB != PCB.Null)
            {
                LoadPCB(nextPCB);
                nextPCB = GetNextJob();
            }
        }

        private PCB GetNextJob()
        {
            return kernel.Request(new ProcessRequest.GetNextJob()).Data;
        }

        private void Write(int address, byte value)
        {
            kernel.Request(new MemoryRequest.Write(Address: address, Value: value));
        }

        private void LoadPCB(PCB PCB)
        {
            if (PCB == PCB.Null)
                return;
            Loader.LoadPCB(PCB, Write);
            kernel.Request(new DiagnosticsRequest.MemoryDump(PCB: PCB));
            kernel.Request(new ProcessRequest.SetStatus(PCB: PCB, Status: ProgramStatus.Ready));
        }


    }
}