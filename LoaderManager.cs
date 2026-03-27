using System.Net;

namespace VM
{
    public class LoaderManager(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;
        private readonly List<ProgramArrival> arrivalQueue = [];

        private static BasicResult Ok() => new(true);
        private static BasicResult Fail(string error) => new(false, error);
        public KernelResult HandleRequest(LoaderRequest request)
        {
            switch (request.Operation)
            {
                case LoaderOperation.SubmitPrograms:
                    if (request.Programs == null)
                        return Fail("Programs list is required");
                    SubmitPrograms(request.Programs);
                    return Ok();

                case LoaderOperation.AdmitArrivals:
                    AdmitArrivals(request.TickCount);
                    return Ok();

                case LoaderOperation.LoadJobQueue:
                    LoadJobQueue();
                    return Ok();

                case LoaderOperation.ScheduleArrival:
                    if (request.Program == null)
                        return Fail("Program is required");

                    var (path, arrival) = request.Program.Value;
                    arrivalQueue.Add(new ProgramArrival(path, arrival));
                    return Ok();

                default:
                    return Fail($"Unknown operation: {request.Operation}");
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
                    kernel.Request(new ProcessRequest(Operation: ProcessOperation.RegisterPCB, PCB: PCB.Null, LoadInfo: loadResult.Info!));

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
                    kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                }
                else
                {
                    var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: loadResult.ErrorMessage, PID: 0);
                    kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                }
                return false;
            }

            if (loadInfo == null)
            {
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidLoadInfo, Timestamp: kernel.TickCount(), Message: "Load result missing information about load", PID: 0);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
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
            return (PCB)kernel.Request(new ProcessRequest(Operation: ProcessOperation.GetNextJob, PCB: PCB.Null)).Data!;
        }

        private void Write(int address, byte value)
        {
            kernel.Request(new MemoryRequest(Operation: MemoryOperation.Write, PCB: PCB.Null, Address: address, Value: value));
        }

        private void LoadPCB(PCB PCB)
        {
            if (PCB == PCB.Null)
                return;
            Loader.LoadPCB(PCB, Write);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.MemoryDump, PCB: PCB));
            kernel.Request(new ProcessRequest(Operation: ProcessOperation.SetStatus, PCB: PCB, Status: ProgramStatus.Ready));
        }


    }
}