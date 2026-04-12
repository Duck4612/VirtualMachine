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
                    return KernelResult.Fail();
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
                    kernel.LogError(new ErrorInfo(ErrorCode: loadResult.Error!.Value, Timestamp: kernel.TickCount(), Message: loadResult.ErrorMessage, PID: 0));
                }
                else
                {
                    kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: loadResult.ErrorMessage, PID: 0));
                }
                return false;
            }

            if (loadInfo == null)
            {
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: "Load result missing information about load", PID: 0));
                return false;
            }

            return true;
        }

        public void LoadJobQueue()
        {
            var nextPID = GetNextJob();
            while (nextPID != PCB.Null)
            {
                LoadProcess(nextPID);
                nextPID = GetNextJob();
            }
        }

        private int GetNextJob()
        {
            return kernel.Request(new ProcessRequest.GetNextJob()).Data;
        }

        private void Write(int pid, int address, byte value)
        {
            kernel.Request(new MemoryRequest.Write(PID: pid, Address: address, Value: value));
        }

        private void LoadProcess(int PID)
        {
            var pathRequestResult = kernel.Request(new ProcessRequest.GetPath(PID));
            var pcbRequestResult = kernel.Request(new ProcessRequest.GetPCB(PID));
            if (!pathRequestResult.Success || !pcbRequestResult.Success)
                return;
            var resolvedPath = VMPaths.ResolveProgramPath(pathRequestResult.Data);
            var PCB = pcbRequestResult.Data;
            Loader.LoadProgram(resolvedPath, PCB.registers.SL, (address, value) => Write(PCB.PID,address,value));
            kernel.Request(new DiagnosticsRequest.MemoryDump(PCB: PCB));
            kernel.Request(new ProcessRequest.SetStatus(PID: PCB.PID, Status: ProgramStatus.Ready));
        }


    }
}