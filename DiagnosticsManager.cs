using System;
using System.Diagnostics;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

//make a "infoblock" constructor
public class DiagnosticsManager
{
    private readonly Kernel kernel;
    private readonly Dictionary<int, List<ErrorCode>> errors;

    //[MEMORY] PID=3 Allocated[1000 - 1200]
    //[SCHED] Switching 3 -> 4
    //[PROC] PID=5 exited with code 0
    //[QUEUE] ReadyQueue: 3 -> 4 -> 5
    public VerboseLevel CurrentLevel { get; set; }
    public VerboseFlags EnabledFlags { get; set; }
    private readonly List<ExecutionSlice> timeline = [];
    private readonly string[] RegisterNames = { "R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC", "BR", "IR" };

    public DiagnosticsManager(Kernel kernel)
	{
        this.kernel = kernel;
        errors = new();
        CurrentLevel = VerboseLevel.Info;
        EnabledFlags = VerboseFlags.Process;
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
            EnabledFlags = VerboseFlags.Scheduler | VerboseFlags.Process | VerboseFlags.Memory | VerboseFlags.Traps 
                                                  | VerboseFlags.CPU | VerboseFlags.Queues | VerboseFlags.Syscalls;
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
    public void Log(VerboseFlags flag, VerboseLevel level, string message)
    {
        if ((EnabledFlags & flag) == 0)
            return;

        if (level > CurrentLevel)
            return;
        var logMessage = FormatLogMessage(flag, level, message);
        Console.WriteLine(logMessage);
    }
    private string FormatLogMessage(VerboseFlags flag, VerboseLevel level, string message)
    {
        return $"[{kernel.TickCount(),4}] [{FlagLabel(flag),-6}] [{level,-8}] {message}";
    }

    private string FlagLabel(VerboseFlags flag)
    {
        return flag switch
        {
            VerboseFlags.Process => "PROC",
            VerboseFlags.Memory => "MEM",
            VerboseFlags.Scheduler => "SCHED",
            VerboseFlags.Queues => "QUEUE",
            VerboseFlags.Traps => "TRAP",
            VerboseFlags.CPU => "CPU",
            _ => flag.ToString().ToUpper()
        };
    }

    //===================================================================

    //================== Block Message Functions ========================
    private string FormatBlockMessage(string title, string body, char bufferChar = '=')
    {
        var sb = new StringBuilder();
        sb.Append(FormatBlockMessageHeader(title, bufferChar));
        sb.Append(body);
        sb.Append(FormatBlockMessageFooter(title, bufferChar));

        return sb.ToString();
    }

    private string FormatBlockMessageHeader(string Title, char bufferChar = '=')
    {
        int totalLengthMinimum = 50;
        int bufferLength = (totalLengthMinimum - Title.Length) / 2;
        string sideString = new(bufferChar, bufferLength);
        return $"\n{sideString} {Title} {sideString}\n";
    }

    private string FormatBlockMessageFooter(string Title, char bufferChar = '=')
    {
        var header = FormatBlockMessageHeader(Title);
        var footer = new string(bufferChar, header.Length - 2);
        return $"\n{footer}";
    }

    //============================================================================

    //==================== Block Message Body Functions ==========================

    public void GanttChart() => Console.WriteLine(GanttChartBlock(timeline.OrderBy(s => s.Start).ToList()));
    public string GanttChartBlock(List<ExecutionSlice> records)
    {
        var title = "GANTT CHART";
        var body = GanttChartBody(timeline.OrderBy(s => s.Start).ToList());
        var message = FormatBlockMessage(title, body);
        return message;
    }
    private string GanttChartBody(List<ExecutionSlice> records)
    {
        if (records == null || records.Count == 0)
        {
            return "No execution data.";
        }

        int globalStart = records.Min(r => r.Start);
        int globalEnd = records.Max(r => r.End);

        var ganttChartBody = $"{globalStart} ";
        ganttChartBody += new string('-', (globalEnd - globalStart + 1));
        ganttChartBody += $" {globalEnd}\n\n";

        foreach (var r in records.OrderBy(r => r.PID))
        {
            int offset = r.Start - globalStart;
            int duration = r.End - r.Start + 1;
            ganttChartBody += $"PID {r.PID,-3} | ";
            ganttChartBody += new string(' ', offset);
            ganttChartBody += new string('█', duration);
            ganttChartBody += "\n";
        }
        return ganttChartBody;
    }
    public void SchedulingStats(IEnumerable<PCB> processes) => Console.WriteLine(SchedulingStatsBlock(processes));
    private string SchedulingStatsBlock(IEnumerable<PCB> processes)
    {
        var title = "SCHEDULING STATS";
        var body = SchedulingStatsBody(processes);
        var message = FormatBlockMessage(title, body);
        return message;
    }

    private string SchedulingStatsBody(IEnumerable<PCB> processes)
    {
        var schedulingStats = "";
        foreach (var pcb in processes)
        {
            int turnaround = pcb.CompletionTime - pcb.ArrivalTime;
            int response = pcb.StartTime - pcb.ArrivalTime;

            schedulingStats +=
                $"PID {pcb.PID,-3} | " +
                $"Arrival: {pcb.ArrivalTime,-3} | " +
                $"Start: {pcb.StartTime,-3} | " +
                $"Completion: {pcb.CompletionTime,-3} | " +
                $"Run: {pcb.TotalRunTime,-3} | " +
                $"Wait: {pcb.TotalWaitTime,-3} | " +
                $"Response: {response,-3} | " +
                $"Turnaround: {turnaround,-3}\n";
        }
        return schedulingStats;
    }
    public void MemoryDump(PCB PCB) => Console.WriteLine(MemoryDumpBlock(PCB));
    private string MemoryDumpBlock(PCB PCB)
    {
        var title = $"Memory Dump PID: 0";
        if (PCB != PCB.Null)
        {
            title = $"Memory Dump PID: {PCB.PID} ({PCB.path})";
        }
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
            sb.Append($"[{addr,5}] ");
            for (int offset = 0; offset < bytesPerLine && addr + offset <= upper; offset++)
            {
                byte value = kernel.ReadFromMemory(addr + offset);
                sb.Append($"{value,3} ");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public void ErrorDump() => ErrorDump(PCB.Null);
    public void ErrorDump(PCB PCB) => Log(VerboseFlags.Process, VerboseLevel.Info, ErrorDumpBlock(PCB));
    private string ErrorDumpBlock(PCB PCB)
    {
        var title = $"ERROR DUMP PID: 0";
        if (PCB != PCB.Null)
        {
            title = $"ERROR DUMP PID: {PCB.PID} ({ PCB.path})";
        }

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

        foreach (var error in list)
        {
            errorDumpMessage += $"ERROR: {error}\n";   //refactor for errors to include the timestamp of when they happened
        }

        return errorDumpMessage;
    }

    //============================================================================


    //====================== Record Keeping =======================================
    public void LogError(ErrorCode errorCode, int PID = 0)
    {
        if (!errors.ContainsKey(PID))
            errors[PID] = new();

        errors[PID].Add(errorCode);

        Log(VerboseFlags.Process, VerboseLevel.Info,    //add and Error verboseflag
            $"ERROR PID={PID} Code={errorCode}");       //add time logging with this
    }

    public void RecordTimeslice(PCB PCB, int cpuIndex)
    {
        int now = kernel.TickCount();
        timeline.Add(new ExecutionSlice(PCB.PID, PCB.LastStartRunTime, now, cpuIndex));
    }

    //==================================================================================

    public void CoreDump(PCB PCB, VerboseLevel level = VerboseLevel.Detailed)
    {
        if (PCB == PCB.Null)
            return;

        var message = MemoryDumpBlock(PCB);
        message += "\n";
        message += RegisterDumpBlock(PCB);

        Log(VerboseFlags.Process, level,
            FormatBlockMessage($"CORE DUMP PID {PCB.PID}", message,'*'));
    }

    private string RegisterDumpBlock(PCB PCB)
    {
        var sb = new StringBuilder();
        sb.Append(FormatBlockMessageHeader("Register Dump", '-'));
        for (int i = 0; i < Registers.Length; i++)
            sb.Append($"{RegisterNames[i]}:{PCB.registers[i]} ");

        return sb.ToString();
    }

    public void DumpReadyQueue(PCB head) => DumpQueue(head, "Ready");
    public void DumpWaitQueue(PCB head) => DumpQueue(head, "Wait");
    public void DumpJobQueue(PCB head) => DumpQueue(head, "Job");

    private void DumpQueue(PCB head, string queueName)
    {
        var sb = new StringBuilder($"{queueName}Queue: ");

        var current = head;
        while (current != PCB.Null)
        {
            sb.Append(current.PID).Append(" -> ");
            current = current.QueuePointer;
        }

        sb.Append("NULL");

        Log(VerboseFlags.Queues, VerboseLevel.Debug, sb.ToString());
    }
}
