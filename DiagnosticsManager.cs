using System;
using System.Security.Cryptography;
using static System.Runtime.InteropServices.JavaScript.JSType;

public class DiagnosticsManager
{
    private readonly Kernel kernel;
    private readonly Dictionary<int, List<ErrorCode>> errors;

    //[MEMORY] PID=3 Allocated[1000 - 1200]
    //[SCHED] Switching 3 -> 4
    //[PROC] PID=5 exited with code 0
    //[QUEUE] ReadyQueue: 3 -> 4 -> 5
    public VerboseLevel Level { get; set; } = VerboseLevel.Info;
    public VerboseFlags Verbose { get; set; } = VerboseFlags.None;


    public DiagnosticsManager(Kernel kernel)
	{
        this.kernel = kernel;
        errors = new();
        errors[0] = new();
    }


    private readonly string[] RegisterNames = {"R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC"};

    public void LogError(ErrorCode errorCode, int PID = 0)
    {
        if (!errors.ContainsKey(PID))
            errors[PID] = new();
        errors[PID].Add(errorCode);
    }

    public void VerboseLog(string message)
    {
        Console.WriteLine(message);
    }

    public void PrintTime()
    {
        VerboseLog("Current system time: " + kernel.TickCount() + "ticks");
    }

    public void CoreDump(PCB PCB)
    {
        if (PCB == PCB.Null)
            return;

        VerboseLog("Core dump for program: " + PCB.PID);
        for (int i = PCB.addressLowerBound; i <= PCB.addressUpperBound; i++)
        {
            VerboseLog("Memory Location: " + i + " | " + "Loaded Byte: " + kernel.ReadFromMemory(i));
        }
        VerboseLog(RegisterDump(PCB));
    }

    private string RegisterDump(PCB PCB)
    {
        string dump = "";
        for (int i = 0; i < PCB.registers.reg.Length; i++)
        {
            dump += RegisterNames[i] + ": " + PCB.registers.reg[i] + " | ";
        }
        return dump;
    }

    public void ErrorDump(PCB PCB)
    {
        if (PCB == PCB.Null)
        {
            var errorsOfZero = errors[0];
            for (int i = 0; i < errorsOfZero.Count; i++)
            {
                VerboseLog("PID: " + 0 + " | Error Code: " + errorsOfZero[i]);
            }
            return;
        }
            
        VerboseLog("Error dump for PID: " + PCB.PID + " | Program Name: " + PCB.path);
        var errorsOfPID = errors.TryGetValue(PCB.PID, out List<ErrorCode>? value) ? value : new List<ErrorCode>();
        for (int i = 0; i < errorsOfPID.Count; i++)
        {
            VerboseLog("PID: " + PCB.PID + " | Error Code: " + errorsOfPID[i]);
        }
    }

    public void ErrorDump()
    {
        ErrorDump(PCB.Null);
    }
}
