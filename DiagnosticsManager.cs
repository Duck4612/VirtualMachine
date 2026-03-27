using System.Security.Cryptography;
using System.Text;
namespace VM
{
    public class DiagnosticsManager(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;
        private readonly Dictionary<int, List<ErrorInfo>> errors = [];
        private readonly Dictionary<int, SchedulingStats> schedulingStats = [];

        private readonly List<TickInfo> tickInfo = [];


        public bool TrackTickInfo { get; set; } = true;

        private const char runningChar = '█';
        private const char waitingChar = '░';
        private const char readyChar = '▒';
        private const char idleChar = ' ';
        private const char errorChar = 'X';
        private const char arrivalChar = '[';
        private const char completionChar = ']';
        private const char timelinePostChar = '|';
        private const char timelineFillerChar = '-';

        public VerboseLevel CurrentLevel { get; set; } = VerboseLevel.Info;
        public VerboseFlags EnabledFlags { get; set; } = VerboseFlags.Process;

        private static BasicResult Ok() => new(true);
        private static BasicResult Fail(string error) => new(false, error);

        public KernelResult HandleRequest(DiagnosticsRequest request)
        {
            switch (request.Operation)
            {
                case DiagnosticsOperation.Log:
                    if (request.LogInfo == null)
                        return Fail("LogInfo is required");
                    Log(request.LogInfo);
                    return Ok();

                case DiagnosticsOperation.LogError:
                    if (request.ErrorInfo == null)
                        return Fail("ErrorInfo is required");
                    LogError(request.ErrorInfo);
                    return Ok();

                case DiagnosticsOperation.MemoryDump:
                    if (request.PCB == null)
                        return Fail("PCB is required for MemoryDump");
                    MemoryDump(request.PCB);
                    return Ok();

                case DiagnosticsOperation.CoreDump:
                    if (request.PCB == null)
                        return Fail("PCB is required for CoreDump");
                    CoreDump(request.PCB);
                    return Ok();

                case DiagnosticsOperation.ErrorDump:
                    if (request.PCB != null)
                        ErrorDump(request.PCB);
                    else
                        ErrorDump(PCB.Null);
                    return Ok();

                case DiagnosticsOperation.DebugDump:
                    DebugDump();
                    return Ok();

                case DiagnosticsOperation.GetSchedulingStats:
                    return new BasicResult(Success: true, Data: GetSchedulingStats());

                case DiagnosticsOperation.RecordSchedulingStats:
                    if (request.PCB == null)
                        return Fail("PCB is required for RecordSchedulingStats");
                    RecordSchedulingStats(request.PCB);
                    return Ok();

                case DiagnosticsOperation.PrintSchedulingStats:
                    SchedulingStats();
                    return Ok();

                case DiagnosticsOperation.ClearSchedulingRecords:
                    ClearSchedulingRecords();
                    return Ok();

                case DiagnosticsOperation.PrintGanttChart:
                    GanttChart();
                    return Ok();

                case DiagnosticsOperation.ClearGanttRecords:
                    ClearGanttRecords();
                    return Ok();

                case DiagnosticsOperation.SetVerboseLevel:
                    SetVerboseLevel(request.Level);
                    return Ok();

                case DiagnosticsOperation.EnableVerboseFlag:
                    EnableFlag(request.Flag);
                    return Ok();

                case DiagnosticsOperation.DisableVerboseFlag:
                    DisableFlag(request.Flag);
                    return Ok();

                case DiagnosticsOperation.DisplayVerboseSettings:
                    DisplayVerboseSettings();
                    return Ok();

                default:
                    return Fail($"Unknown operation: {request.Operation}");
            }
        }


        //================= Verbose Functions =============================
        public void DisplayVerboseSettings()
        {
            Console.WriteLine("=== Verbose Settings ===");
            Console.WriteLine($"Level : {CurrentLevel}");
            Console.WriteLine($"Flags : {EnabledFlags}");
        }

        public void EnableFlag(VerboseFlags flag)
        {
            EnabledFlags |= flag;
            Console.WriteLine("Enabled " + flag + " verbose flag");
            Console.WriteLine($"Current verbose flags : {EnabledFlags}");
        }

        public void DisableFlag(VerboseFlags flag)
        {
            if (flag == VerboseFlags.All)
            {
                EnabledFlags = VerboseFlags.None;
                Console.WriteLine("All verbose flags disabled");
                return;
            }

            if (EnabledFlags == VerboseFlags.All)
            {
                EnabledFlags = VerboseFlags.Scheduler | VerboseFlags.Process | VerboseFlags.Memory | VerboseFlags.Trap
                                                      | VerboseFlags.CPU | VerboseFlags.Queue | VerboseFlags.Error;
            }

            EnabledFlags &= ~flag;
            Console.WriteLine("Disabled " + flag + " verbose flag");
            Console.WriteLine($"Current verbose flags : {EnabledFlags}");
        }

        public void SetVerboseLevel(VerboseLevel level)
        {
            CurrentLevel = level;
            Console.WriteLine($"Verbose level set to {level}");
        }

        //================================================================


        //============== Log Message Functions ===========================
        public void Log(LogInfo logInfo)
        {
            if ((EnabledFlags & logInfo.Flag) == 0)
                return;

            if (logInfo.Level > CurrentLevel)
                return;
            var logMessage = FormatLogMessage(logInfo);
            Console.WriteLine(logMessage);
        }
        private string FormatLogMessage(LogInfo logInfo)
        {
            return $"[{kernel.TickCount(),4}] [{FlagLabel(logInfo.Flag),-6}] [{logInfo.Level,-8}] {logInfo.Message}";
        }

        private string FlagLabel(VerboseFlags flag)
        {
            return flag switch
            {
                VerboseFlags.Process => "PROC",
                VerboseFlags.Memory => "MEM",
                VerboseFlags.Scheduler => "SCHED",
                VerboseFlags.Queue => "QUEUE",
                VerboseFlags.Trap => "TRAP",
                VerboseFlags.CPU => "CPU",

                _ => flag.ToString().ToUpper()
            };
        }

        //===================================================================

        //================== Block Message Functions ========================
        private static string FormatBlockMessage(string title, string body, char bufferChar = '=')
        {
            var sb = new StringBuilder();
            sb.Append(FormatBlockMessageHeader(title, bufferChar));
            sb.Append(body);
            sb.Append(FormatBlockMessageFooter(title, bufferChar));

            return sb.ToString();
        }

        private static string FormatBlockMessageHeader(string Title, char bufferChar = '=')
        {
            int totalLengthMinimum = 50;
            int bufferLength = (totalLengthMinimum - Title.Length) / 2;
            string sideString = new(bufferChar, bufferLength);
            return $"\n{sideString} {Title} {sideString}\n";
        }

        private static string FormatBlockMessageFooter(string Title, char bufferChar = '=')
        {
            var header = FormatBlockMessageHeader(Title);
            var footer = new string(bufferChar, header.Length - 2);
            return $"\n{footer}";
        }

        //============================================================================

        //==================== Block Message Body Functions ==========================

        public void GanttChart() => Console.WriteLine(GanttChartBlock());
        public string GanttChartBlock()
        {
            var title = "GANTT CHART";
            var queueBody = QueueLevelBody();
            var ganttBody = GanttChartBody();
            var message = FormatBlockMessage(title, ganttBody);
            message += "\n" + queueBody;
            return message;
        }
        private string QueueLevelBody()
        {
            var sb = new StringBuilder();

            var queueLevelDicts = tickInfo.Select(info => info.QueueLevels);

            var PIDs = queueLevelDicts.SelectMany(dict => dict.Keys).Distinct();

            var queueLevelsByPID = new Dictionary<int, int[]>();
            foreach (var PID in PIDs)
            {
                queueLevelsByPID[PID] = [0, 0, 0];
            }

            foreach (var dict in queueLevelDicts)
            {
                foreach (var PID in dict.Keys)
                {
                    queueLevelsByPID[PID][dict[PID]] += 1;
                }
            }
            
            foreach (var PID in queueLevelsByPID)
            {
                sb.Append($"PID {PID.Key} Total Ticks: {PID.Value.Sum()} | Per queue level: 0|{PID.Value[0]}, 1|{PID.Value[1]}, 2|{PID.Value[2]}\n");
            }
            
            return sb.ToString();
        }

        private string GanttChartBody()
        {
            if (tickInfo.Count == 0)
                return "No execution data.";

            int globalStart = tickInfo.Min(r => r.TickCount);
            int globalEnd = tickInfo.Max(r => r.TickCount);
            int totalWidth = globalEnd - globalStart + 1;
            int segmentWidth = 140;
            int baseTimelineMarkerFrequency = 10;
            int frequencyMultiplier = 1;
            while (baseTimelineMarkerFrequency * frequencyMultiplier < globalEnd.ToString().Length + 2)
            {
                frequencyMultiplier += 1;
            }

            var timelineMarkerFrequency = baseTimelineMarkerFrequency * frequencyMultiplier;

            var sb = new StringBuilder();

            int totalTicks = tickInfo.Count;

            var PIDS = tickInfo
                .SelectMany(t => t.ProcessStates.Keys)
                .Distinct()
                .OrderBy(pid => pid)
                .ToList();

            var timeline = new Dictionary<int, char[]>();

            foreach (var PID in PIDS)
            {
                timeline[PID] = [.. Enumerable.Repeat(' ', totalTicks)];
            }

            for (int t = 0; t < totalTicks; t++)
            {
                var tick = tickInfo[t];

                foreach (var PID in tick.ProcessStates.Keys)
                {
                    switch (tick.ProcessStates[PID])
                    {
                        case ProgramStatus.Ready:
                            timeline[PID][t] = readyChar;
                            break;
                        case ProgramStatus.Running:
                            timeline[PID][t] = runningChar;
                            break;
                        case ProgramStatus.Waiting:
                            timeline[PID][t] = waitingChar;
                            break;
                    }
                }

                foreach (var kvp in tick.arrivals)
                {
                    if (tick.TickCount == kvp.Value)
                        timeline[kvp.Key][t] = arrivalChar;
                }

                foreach (var kvp in tick.completions)
                {
                    if (tick.TickCount == kvp.Value)
                        timeline[kvp.Key][t] = completionChar;
                }
            }

            char[] timelineTimestamps = [.. Enumerable.Repeat(' ', totalTicks)];
            char[] timelineMarkers = [.. Enumerable.Repeat(timelineFillerChar, totalTicks)];

            for (int i = 0; i < timelineMarkers.Length; i++)
            {
                if ((i % timelineMarkerFrequency) == 0)
                {
                    int tickValue = globalStart + i;
                    string label = tickValue.ToString();

                    timelineMarkers[i] = timelinePostChar;

                    for (int j = 0; j < label.Length && (i + j) < timelineTimestamps.Length; j++)
                    {
                        timelineTimestamps[i + j] = label[j];
                    }
                }
            }


            sb.Append($"Legend: {arrivalChar} Arrival | {readyChar} Ready | {runningChar} Running | {waitingChar} Waiting | {completionChar} Completion\n");

            for (int start = 0; start < totalTicks; start += segmentWidth)
            {
                int end = Math.Min(start + segmentWidth, totalTicks);

                sb.Append("         ");
                for (int t = start; t < end; t++)
                {
                    sb.Append(timelineTimestamps[t]);
                }
                sb.Append('\n');

                sb.Append("         ");
                for (int t = start; t < end; t++)
                {
                    sb.Append(timelineMarkers[t]);
                }
                sb.Append('\n');

                //sb.Append($"\n{tickInfo[start].TickCount} ----- {tickInfo[end-1].TickCount}\n");

                foreach (var PID in PIDS)
                {
                    sb.Append($"PID {PID,-3}| ");

                    for (int t = start; t < end; t++)
                    {
                        sb.Append(timeline[PID][t]);
                    }
                    sb.Append('\n');
                }
            }
            return sb.ToString();
        }

        public Dictionary<int, SchedulingStats> GetSchedulingStats() => schedulingStats;
        public void SchedulingStats() => Console.WriteLine(SchedulingStatsBlock(schedulingStats));
        private string SchedulingStatsBlock(Dictionary<int, SchedulingStats> stats)
        {
            var title = "SCHEDULING STATS";
            var body = SchedulingStatsBody(stats);
            var message = FormatBlockMessage(title, body);
            return message;
        }

        private string SchedulingStatsBody(Dictionary<int, SchedulingStats> stats)
        {
            var schedulingStats = "";
            foreach (var PID in stats.Keys)
            {
                var stat = stats[PID];

                schedulingStats +=
                    $"PID {PID,-3} | " +
                    $"Arrival: {stat.Arrival,-3} | " +
                    $"Start: {stat.Start,-3} | " +
                    $"Completion: {stat.Completion,-3} | " +
                    $"Run: {stat.Run,-3} | " +
                    $"Wait: {stat.Wait,-3} | " +
                    $"Response: {stat.Response,-3} | " +
                    $"Turnaround: {stat.Turnaround,-3}\n";
            }
            return schedulingStats;
        }
        public void MemoryDump(PCB PCB) => Log(new LogInfo(MemoryDumpBlock(PCB), VerboseLevel.Detailed, VerboseFlags.Memory));
        private string MemoryDumpBlock(PCB PCB)
        {
            var title = PCB == PCB.Null ? "Memory Dump PID: 0" : $"Memory Dump PID: {PCB.PID} ({PCB.path})";
            var body = MemoryDumpBody(PCB);
            var message = FormatBlockMessage(title, body, bufferChar: '-');
            return message;
        }

        private string MemoryDumpBody(PCB PCB)
        {
            var sb = new StringBuilder();
            int lowerPhyscial = PCB.registers.BR;
            int instrPhysical = PCB.registers.BR + PCB.registers.IR;
            int upperPhysical = PCB.registers.BR + PCB.registers.SL - 1;
            sb.Append(DumpMemoryRange(lowerPhyscial, instrPhysical - 1, 4));
            sb.Append(DumpMemoryRange(instrPhysical, upperPhysical));
            return sb.ToString();
        }

        public string DumpMemoryRange(int lower, int upper, int bytesPerLine = 6)
        {
            var sb = new StringBuilder();
            for (int addr = lower; addr <= upper; addr += bytesPerLine)
            {
                sb.Append($"    [{addr,5}] ");
                for (int offset = 0; offset < bytesPerLine && addr + offset <= upper; offset++)
                {
                    MemoryResult result = (MemoryResult)kernel.Request(new MemoryRequest(Operation: MemoryOperation.Read, PCB: PCB.Null, Address: addr + offset));
                    byte value = (byte)result.Value!;
                    sb.Append($"{value,3} ");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public void ErrorDump(PCB PCB) => Log(new LogInfo(ErrorDumpBlock(PCB), VerboseLevel.Info, VerboseFlags.Error));
        private string ErrorDumpBlock(PCB PCB)
        {
            var title = PCB == PCB.Null ? "ERROR DUMP" : $"ERROR DUMP PID: {PCB.PID} ({PCB.path})";
            var body = ErrorDumpBody(PCB);
            var message = FormatBlockMessage(title, body, bufferChar: '=');
            return message;
        }
        public string ErrorDumpBody(PCB PCB)
        {
            var pid = PCB.PID;
            if (PCB == PCB.Null)
            {
                pid = 0;
            }

            if (!errors.TryGetValue(pid, out var list) || list.Count == 0)
            {
                return $"No recorded errors.";
            }

            var errorDumpMessage = "";

            foreach (var errorInfo in list)
            {
                errorDumpMessage += $"[{errorInfo.Timestamp}]: {errorInfo.ErrorCode}";
                if (errorInfo.Message != string.Empty && (EnabledFlags & VerboseFlags.Error) != 0)
                {
                    errorDumpMessage += errorInfo.Message;
                }
                errorDumpMessage += "\n";
            }

            return errorDumpMessage;
        }

        //============================================================================


        //====================== Record Keeping =======================================
        public void LogError(ErrorInfo errorInfo)
        {
            if (!errors.ContainsKey(errorInfo.PID))
                errors[errorInfo.PID] = [];
            errors[errorInfo.PID].Add(errorInfo);

            var errorMessage = $"[{errorInfo.Timestamp}]: {errorInfo.ErrorCode}";
            if (errorInfo.Message != null && (EnabledFlags & VerboseFlags.Error) != 0)
            {
                errorMessage += errorInfo.Message;
            }
            errorMessage += "\n";

            Log(new LogInfo(errorMessage, VerboseLevel.Info, VerboseFlags.Error));
        }

        public void RecordTickInfo(TickInfo info)
        {
            if (info.arrivals.Count == 0 && info.completions.Count == 0 && info.ProcessStates.Count == 0)
                return;

            if (!TrackTickInfo)
                return;
            
            tickInfo.Add(info);
        }

        public void RecordSchedulingStats(PCB PCB)
        {
            schedulingStats[PCB.PID] = new SchedulingStats(
                PCB.ArrivalTime,
                PCB.StartTime,
                PCB.CompletionTime,
                PCB.TotalRunTime,
                PCB.TotalWaitTime
            );
        }

        public void ClearGanttRecords() => tickInfo.Clear();
        
        public void ClearSchedulingRecords() => schedulingStats.Clear();
        

        //==================================================================================

        public void CoreDump(PCB PCB)
        {
            if (PCB == PCB.Null)
                return;
            var message = MemoryDumpBlock(PCB);
            message += "\n";
            message += RegisterDumpBlock(PCB);
            Log(new LogInfo(FormatBlockMessage($"CORE DUMP PID {PCB.PID}", message, '*'), VerboseLevel.Detailed, VerboseFlags.Process));
        }

        private string RegisterDumpBlock(PCB PCB)
        {
            var sb = new StringBuilder();
            sb.Append(FormatBlockMessageHeader("Register Dump", '-'));
            sb.Append(PCB.registers.ToString());
            return sb.ToString();
        }

        public void DebugDump()
        {
            var sb = new StringBuilder();

            var queues = (ProcessQueue[])kernel.Request(new ProcessRequest(Operation: ProcessOperation.QueueDump, PCB: PCB.Null)).Data!;
            sb.Append($"=== Queues ===\n");
            foreach (var queue in queues)
            {
                sb.Append($"{queue}\n");
            }
            Console.WriteLine(sb.ToString());
        }
    }
}
