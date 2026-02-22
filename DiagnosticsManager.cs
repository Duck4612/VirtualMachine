using System;
using System.Diagnostics;
using System.Reflection.Emit;
using System.Text;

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


    public DiagnosticsManager(Kernel kernel)
	{
        this.kernel = kernel;
        errors = new();
        CurrentLevel = VerboseLevel.Info;
        EnabledFlags = VerboseFlags.Process;
    }

    private readonly List<ExecutionSlice> timeline = new();

    private readonly string[] RegisterNames = {"R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC"};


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

    public void LogError(ErrorCode errorCode, int PID = 0)
    {
        if (!errors.ContainsKey(PID))
            errors[PID] = new();

        errors[PID].Add(errorCode);

        Log(VerboseFlags.Process, VerboseLevel.Info,
            $"ERROR PID={PID} Code={errorCode}");
    }

    public void Log(VerboseFlags flag, VerboseLevel level, string message)
    {
        if ((EnabledFlags & flag) == 0)
            return;

        if (level > CurrentLevel)
            return;

        Console.WriteLine(Format(flag, level, message));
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

    private string Format(VerboseFlags flag, VerboseLevel level, string message)
    {
        return $"[{kernel.TickCount(),4}] [{FlagLabel(flag),-6}] [{level,-8}] {message}";
    }


    public void RecordTimeslice(PCB PCB, int cpuIndex)
    {
        int now = kernel.TickCount();
        timeline.Add(new ExecutionSlice(PCB.PID, PCB.LastStartRunTime, now, cpuIndex));
    }


    public void PrintGanttChartold()
    {
        Console.WriteLine("\n===== GANTT CHART =====");

        foreach (var slice in timeline.OrderBy(s => s.Start))
        {
            Console.WriteLine($"PID {slice.PID,-3} | {slice.Start,3} -> {slice.End,3}");
        }

        Console.WriteLine("=======================\n");
    }

    public void GanttChart() => PrintGanttChart(timeline.OrderBy(s => s.Start).ToList());
    public void PrintGanttChart(List<ExecutionSlice> records)
    {
        
        if (records == null || records.Count == 0)
        {
            Console.WriteLine("No execution data.");
            return;
        }

        int globalStart = records.Min(r => r.Start);
        int globalEnd = records.Max(r => r.End);

        Console.WriteLine("\n===== GANTT CHART =====\n");

        // Timeline header
        Console.Write($"{globalStart} ");
        Console.Write(new string('-', (globalEnd - globalStart + 1)));
        Console.WriteLine($" {globalEnd}\n");

        foreach (var r in records.OrderBy(r => r.PID))
        {
            Console.Write($"PID {r.PID,-3} | ");

            // Spaces before this process starts
            int offset = r.Start - globalStart;
            Console.Write(new string(' ', offset));

            // Blocks for execution (inclusive interval!)
            int duration = r.End - r.Start + 1;
            Console.Write(new string('█', duration));

            Console.WriteLine();
        }

        Console.WriteLine("\n=======================\n");
    }



    public void PrintSchedulingStats(IEnumerable<PCB> processes)
    {
        Console.WriteLine("\n===== SCHEDULING STATS =====");

        foreach (var pcb in processes)
        {
            int turnaround = pcb.CompletionTime - pcb.ArrivalTime;
            int response = pcb.StartTime - pcb.ArrivalTime;
           
            Console.WriteLine(
                $"PID {pcb.PID,-3} | " +
                $"Arrival: {pcb.ArrivalTime,-3} | " +
                $"Start: {pcb.StartTime,-3} | " +
                $"Completion: {pcb.CompletionTime,-3} | " +
                $"Run: {pcb.TotalRunTime,-3} | " +
                $"Wait: {pcb.TotalWaitTime,-3} | " +
                $"Response: {response,-3} | " +
                $"Turnaround: {turnaround,-3}");
        }

        Console.WriteLine("============================\n");
    }


    public void CoreDump(PCB PCB, VerboseLevel level = VerboseLevel.Detailed)
    {
        if (PCB == PCB.Null)
            return;

        Log(VerboseFlags.Process, level,
            FormatCoreDumpHeader(PCB));

        Log(VerboseFlags.Memory, level,
            FormatMemoryDump(PCB));

        Log(VerboseFlags.Process, level,
            FormatRegisterDump(PCB));
    }

    private string FormatCoreDumpHeader(PCB PCB)
    {
        return $"===== CORE DUMP PID {PCB.PID} =====";
    }

    private string FormatMemoryDump(PCB PCB)
    {
        int lower = PCB.addressLowerBound;
        int upper = PCB.addressUpperBound;
        return FormatMemoryDump(lower, upper);
    }

    public string FormatMemoryDump(int lower, int upper)
    { 
        var sb = new StringBuilder();
        sb.AppendLine("---- Memory Dump ----");



        int bytesPerLine = 6;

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

        sb.AppendLine("---------------------");

        return sb.ToString();
    }


    private string FormatRegisterDump(PCB PCB)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < PCB.registers.reg.Length; i++)
            sb.Append($"{RegisterNames[i]}:{PCB.registers.reg[i]} ");

        return sb.ToString();
    }

    public void ErrorDump() => ErrorDump(PCB.Null);
    public void ErrorDump(PCB PCB)
    {
        var pid = PCB.PID;
        if (PCB == PCB.Null)
        {
            pid = 0;
        }
        Log(VerboseFlags.Process, VerboseLevel.Info,
            $"======== ERROR DUMP PID: {pid} ({PCB.path}) ========");

        if (!errors.TryGetValue(pid, out var list) || list.Count == 0)
        {
            Log(VerboseFlags.Process, VerboseLevel.Info,
                $"No recorded errors.");
            Log(VerboseFlags.Process, VerboseLevel.Info,
                $"=============================================");
            return;
        }

        foreach (var error in list)
        {
            Log(VerboseFlags.Process, VerboseLevel.Info,
                $"ERROR: {error}");
        }

        Log(VerboseFlags.Process, VerboseLevel.Info,
            $"=============================================");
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
