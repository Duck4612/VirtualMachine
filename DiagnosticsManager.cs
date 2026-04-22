using System.Text;
namespace VM
{
    public class DiagnosticsManager
    {
        private readonly DiagnosticsStore store;
        private readonly DiagnosticsFormatter formatter;
        private readonly DiagnosticsConfig config;
        private readonly IDiagnosticsOutput output;
        private readonly Kernel kernel;

        public DiagnosticsManager(Kernel kernel)
        {
            this.kernel = kernel;
            store = new();
            formatter = new();
            config = new();
            output = new ConsoleDiagnosticsOutput();
        }

        public bool TrackTickInfo { get; set; } = true;

        public IKernelResult HandleRequest(DiagnosticsRequest request)
        {
            switch (request)
            {
                case DiagnosticsRequest.Log r:
                    Log(r.LogInfo);
                    return KernelResult.Ok();

                case DiagnosticsRequest.LogError r:
                    store.RecordError(r.ErrorInfo);
                    Log(new LogInfo(formatter.FormatErrorLog(r.ErrorInfo), VerboseLevel.Info, VerboseFlags.Error));
                    return KernelResult.Ok();

                case DiagnosticsRequest.MemoryDump r:
                    Log(new LogInfo(formatter.MemoryDumpBlock(r.PCB, ReadMem), VerboseLevel.Detailed, VerboseFlags.Memory));
                    return KernelResult.Ok();

                case DiagnosticsRequest.CoreDump r:
                    formatter.CoreDump(r.PCB, ReadMem);
                    Log(new LogInfo(formatter.CoreDump(r.PCB, ReadMem), VerboseLevel.Detailed, VerboseFlags.Process));
                    return KernelResult.Ok();

                case DiagnosticsRequest.ErrorDump r:
                    Log(new LogInfo(formatter.ErrorDumpBlock(r.PCB, store.Errors), VerboseLevel.Info, VerboseFlags.Error));
                    return KernelResult.Ok();

                case DiagnosticsRequest.DebugDump r:
                    DebugDump();
                    return KernelResult.Ok();

                case DiagnosticsRequest.IPCDump r:
                    var waitables = kernel.Request(new IPCRequest.GetState()).Data;
                    var linked = kernel.Request(new IPCRequest.GetLinked()).Data;
                    var shm = kernel.Request(new MemoryRequest.GetSharedMem()).Data;
                    output.Write(formatter.IPCDumpBlock(waitables, linked, shm));
                    return KernelResult.Ok();

                case DiagnosticsRequest.GetSchedulingStats r:
                    return KernelResult<Dictionary<int, SchedulingStats>>.Ok(new Dictionary<int, SchedulingStats>(store.SchedulingStats));

                case DiagnosticsRequest.RecordSchedulingStats r:
                    store.RecordScheduling(r.PCB);
                    return KernelResult.Ok();

                case DiagnosticsRequest.PrintSchedulingStats:
                    output.Write(formatter.SchedulingStatsBlock(store.SchedulingStats));
                    return KernelResult.Ok();

                case DiagnosticsRequest.ClearSchedulingRecords:
                    store.ClearScheduling();
                    return KernelResult.Ok();

                case DiagnosticsRequest.PrintGanttChart:
                    output.Write(formatter.GanttChartBlock(store.TickInfo));
                    return KernelResult.Ok();

                case DiagnosticsRequest.ClearGanttRecords:
                    store.ClearTicks();
                    return KernelResult.Ok();

                case DiagnosticsRequest.SetVerboseLevel r:
                    config.Level = r.Level;
                    output.Write($"Verbose level set to {r.Level}");
                    return KernelResult.Ok();

                case DiagnosticsRequest.EnableVerboseFlag r:
                    config.EnableFlag(r.Flag);
                    output.Write($"Enabled {r.Flag} verbose flag" +
                                 $"\nCurrent verbose flags : {config.Flags}");
                    return KernelResult.Ok();

                case DiagnosticsRequest.DisableVerboseFlag r:
                    config.DisableFlag(r.Flag);
                    output.Write($"Disabled {r.Flag} verbose flag" +
                                 $"\nCurrent verbose flags : {config.Flags}");
                    return KernelResult.Ok();

                case DiagnosticsRequest.DisplayVerboseSettings r:
                    output.Write(config.ToString());
                    return KernelResult.Ok();

                default:
                    return KernelResult.Fail();
            }
        }

        public void Log(LogInfo logInfo)
        {
            if (!config.ShouldLog(logInfo))
                return;
            var logMessage = formatter.FormatLog(logInfo, kernel.TickCount());
            output.Write(logMessage);
        }


        private byte ReadMem(int pid, int address)
        {
            var result = kernel.Request(new MemoryRequest.Read(pid, address));
            return result.Success ? result.Data : (byte)0xFF;
        }
        public void RecordTickInfo(TickInfo info) => store.RecordTickInfo(info);

        public void DebugDump()
        {
            var sb = new StringBuilder();

            var queues = kernel.Request(new ProcessRequest.QueueDump()).Data;
            sb.Append($"=== Queues ===\n");
            foreach (var queue in queues)
            {
                sb.Append($"{queue}\n");
            }
            output.Write(sb.ToString());
        }
    }
}
