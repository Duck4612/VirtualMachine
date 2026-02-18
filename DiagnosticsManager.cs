using System;
using System.Security.Cryptography;
using static System.Runtime.InteropServices.JavaScript.JSType;

public class DiagnosticsManager
{
    private readonly Kernel kernel;
    public DiagnosticsManager(Kernel kernel)
	{
        this.kernel = kernel;
    }

    private readonly Dictionary<int, List<ErrorCode>> errors = new();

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

    public void DebugLog()
    {
        var processes = kernel.PCBList();
        if (processes.Count() == 0)
        {
            Console.WriteLine("No processes in the system.");
            return;
        }

        foreach (var process in processes)
        {
            Console.WriteLine("PID: {0} | Name: {1} | Status: {2} | PC: {3} | Address Range: [{4}, {5}]",
                process.PID, Path.GetFileName(kernel.PathFromPID(process.PID)), process.status, process.registers.reg[(int)Reg.PC], process.addressLowerBound, process.addressUpperBound);
            Console.WriteLine("Program Name: {0} | Program Path: {1}", Path.GetFileName(kernel.PathFromPID(process.PID)), kernel.PathFromPID(process.PID));
        }
    }

    public void PrintTime()
    {
        Console.WriteLine("Current system time: {0} ticks", kernel.TickCount());
    }

    public void CoreDump(string? programName)
    {
        programName = Path.GetFileName(programName);
        if (programName is null)
        {
            foreach (var PCB in kernel.PCBList())
            {
                CoreDump(PCB.path);
            }
        }

        var requestedPCB = kernel.PCBFromProgramName(programName!);
        if (requestedPCB.PID == -1)
            return;

        Console.WriteLine("Core dump for program: " + requestedPCB.PID);
        for (int i = requestedPCB.addressLowerBound; i <= requestedPCB.addressUpperBound; i++)
        {
            Console.WriteLine("Memory Location: " + i + " | " + "Loaded Byte: " + kernel.ReadFromMemory(i));
        }
        kernel.VerboseLog(RegisterDump(requestedPCB));

        Console.WriteLine();
    }

    private string RegisterDump(PCB PCB)
    {
        string dump = "";
        for (int i = 0; i < PCB.registers.reg.Length; i++)
        {
            dump += "Reg[" + i + "]: " + PCB.registers.reg[i] + " | ";
        }
        return dump;
    }

    public void ErrorDump(string? programName)
    {
        programName = Path.GetFileName(programName);
        if (programName is null)
        {
            foreach (var PCB in kernel.PCBList())
            {
                ErrorDump(PCB.path);
            }
            ErrorDump(0);
        }
        var requestedPCB = kernel.PCBFromProgramName(programName!);
        ErrorDump(requestedPCB.PID);
    }

    private void ErrorDump(int PID)
    {
        if (PID == -1)
            return;
        Console.WriteLine("Error dump for PID: " + PID);
        var errorsOfPID = errors.TryGetValue(PID, out List<ErrorCode>? value) ? value : new List<ErrorCode>();
        for (int i = 0; i < errorsOfPID.Count; i++)
        {
            Console.WriteLine("PID: " + PID + " | " + "Error Code: " + errorsOfPID[i]);
        }
    }
}
