using System.Text;

namespace VM
{
    public class DiagnosticsFormatter()
    {

        private const char runningChar = '█';
        private const char waitingChar = '░';
        private const char readyChar = '▒';
        private const char idleChar = ' ';
        private const char errorChar = 'X';
        private const char arrivalChar = '[';
        private const char completionChar = ']';
        private const char timelinePostChar = '|';
        private const char timelineFillerChar = '-';

        public string FormatLog(LogInfo logInfo, int tick)
        {
            return $"[{tick,4}] [{FlagLabel(logInfo.Flag),-6}] [{logInfo.Level,-8}] {logInfo.Message}";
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
        
        public string CoreDump(PCB PCB, Func<int, int, byte> Read)
        {
            if (PCB == PCB.Null)
                return "";
            var message = MemoryDumpBlock(PCB, Read);
            message += "\n";
            message += RegisterDumpBlock(PCB);
            return FormatBlockMessage($"CORE DUMP PID {PCB.PID}", message, '*');
        }


        private string RegisterDumpBlock(PCB PCB)
        {
            var sb = new StringBuilder();
            sb.Append(FormatBlockMessageHeader("Register Dump", '-'));
            sb.Append(PCB.registers.ToString());
            return sb.ToString();
        }
        public string MemoryDumpBlock(PCB PCB, Func<int, int, byte> Read)
        {
            var title = PCB == PCB.Null ? "Memory Dump PID: 0" : $"Memory Dump PID: {PCB.PID}";
            var body = MemoryDumpBody(PCB, Read);
            var message = FormatBlockMessage(title, body, bufferChar: '-');
            return message;
        }
        private string MemoryDumpBody(PCB pcb, Func<int, int, byte> Read)
        {
            if (pcb == PCB.Null)
                return "No memory.";

            var sb = new StringBuilder();

            int pid = pcb.PID;
            int size = pcb.registers.SL;
            int pc = pcb.registers.IR;

            sb.AppendLine($"PID {pid} | Size: {size} bytes | PC: {pc}");

            // -------- DATA SECTION (before PC) --------
            if (pc > 0)
            {
                sb.AppendLine("\n--- Data Section ---");
                sb.Append(DumpVirtualRange(pid, 0, pc - 1, bytesPerLine: 4, Read));
            }

            // -------- INSTRUCTION SECTION --------
            if (pc < size)
            {
                sb.AppendLine("\n--- Instruction Section ---");
                sb.Append(DumpVirtualRange(pid, pc, size - 1, bytesPerLine: 6, Read));
            }

            return sb.ToString();
        }
        private string DumpVirtualRange(int pid, int startVA, int endVA, int bytesPerLine, Func<int, int, byte> Read)
        {
            var sb = new StringBuilder();

            for (int addr = startVA; addr <= endVA; addr += bytesPerLine)
            {
                sb.Append($"    [VA {addr,4}] ");

                for (int offset = 0; offset < bytesPerLine && addr + offset <= endVA; offset++)
                {
                    var value = Read(pid, addr + offset);
                    sb.Append($"{value,3} ");
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }
        public string FormatErrorLog(ErrorInfo errorInfo)
        {
            return $"[{errorInfo.Timestamp}]: {errorInfo.ErrorCode}";
        }
        public string ErrorDumpBlock(PCB PCB, Dictionary<int, List<ErrorInfo>> errors)
        {
            var title = PCB == PCB.Null ? "ERROR DUMP" : $"ERROR DUMP PID: {PCB.PID}";
            var body = ErrorDumpBody(PCB, errors);
            var message = FormatBlockMessage(title, body, bufferChar: '=');
            return message;
        }
        public string ErrorDumpBody(PCB PCB, Dictionary<int, List<ErrorInfo>> errors)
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
                errorDumpMessage += $"[{errorInfo.Timestamp}]: {errorInfo.ErrorCode}\n";
                errorDumpMessage += $"{errorInfo.Message}\n";
            }

            return errorDumpMessage;
        }

        public string SchedulingStatsBlock(Dictionary<int, SchedulingStats> stats)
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

        public string GanttChartBlock(List<TickInfo> tickInfo)
        {
            var title = "GANTT CHART";
            var queueBody = QueueLevelBody(tickInfo);
            var ganttBody = GanttChartBody(tickInfo);
            var message = FormatBlockMessage(title, ganttBody);
            message += "\n" + queueBody;
            return message;
        }
        private string QueueLevelBody(List<TickInfo> tickinfo)
        {
            return "";
            var sb = new StringBuilder();

            var queueLevelDicts = tickinfo.Select(info => info.QueueLevels);

            var PIDs = new List<int>(queueLevelDicts.SelectMany(dict => dict.Keys).Distinct());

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
        private string GanttChartBody(List<TickInfo> tickinfo)
        {
            if (tickinfo.Count == 0)
                return "No execution data.";

            int globalStart = tickinfo.Min(r => r.TickCount);
            int globalEnd = tickinfo.Max(r => r.TickCount);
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

            int totalTicks = tickinfo.Count;

            var PIDS = tickinfo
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
                var tick = tickinfo[t];

                foreach (var PID in tick.ProcessStates.Keys)
                {
                    timeline[PID][t] = tick.ProcessStates[PID] switch
                    {
                        ProgramStatus.Ready => readyChar,
                        ProgramStatus.Running => runningChar,
                        ProgramStatus.Waiting => waitingChar,
                        ProgramStatus.Terminated => completionChar
                    };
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

        public string IPCDumpBlock(Dictionary<string, IWaitable> waitables, Dictionary<string, HashSet<int>> linked, Dictionary<string, SharedMemoryRegion> shm)
        {
            var title = "IPC OBJECTS";
            var body = IPCDumpBody(waitables, linked, shm);
            return FormatBlockMessage(title, body);
        }

        private string IPCDumpBody(Dictionary<string, IWaitable> waitables, Dictionary<string, HashSet<int>> linked, Dictionary<string, SharedMemoryRegion> shm)
        {
            if (waitables.Count == 0 && shm.Count == 0)
                return "No IPC objects.";

            var sb = new StringBuilder();

            foreach (var (key, waitable) in waitables)
            {
                switch (waitable)
                {
                    case KernelSemaphore sem:
                        sb.AppendLine($"Semaphore | Key: {key,-10} | Count: {sem.Count} | Linked: {string.Join(" ", linked[key])}");
                        break;

                    case KernelMutex mutex:
                        var state = mutex.IsLocked ? "Locked" : "Unlocked";
                        var owner = mutex.IsLocked ? $" by {mutex.OwnerPID}" : "";
                        sb.AppendLine($"Mutex     | Key: {key,-10} | {state}{owner} | Linked: {string.Join(" ",linked[key])}");
                        break;

                    default:
                        sb.AppendLine($"Unknown   | Key: {key,-10}");
                        break;
                }
            }

            foreach (var (key, region) in shm)
            {
                sb.AppendLine($"SharedRegion | Key: {key,-10} | Count: {region.RefCount} | Linked: {region.AttachedString()}");
            }

            return sb.ToString();
        }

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

    }
}