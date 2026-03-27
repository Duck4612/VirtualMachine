

namespace VM
{
    public record DiagnosticsRequest(
        DiagnosticsOperation Operation,
        PCB? PCB = null,
        VerboseFlags Flag = VerboseFlags.None,
        VerboseLevel Level = VerboseLevel.Info,
        string? Message = null,
        LogInfo? LogInfo = null,
        ErrorInfo? ErrorInfo = null
    ) : KernelRequest;
}
//message
//VerboseFlags
//VerboseLevel
//ErrorCode PID message (encapsulate in an ErrorCatalog like LogCatalog?)
//LogInfo
//PCB
//
/*
 *         // Logging
        Log,
            public void Log(LogInfo logInfo) => diagnosticsManager.Log(logInfo);

        LogError,
            public void LogError(ErrorCode errorCode, int PID = 0, string? message = null) => diagnosticsManager.LogError(errorCode, PID, message);

        // Dumps
        MemoryDump,
            public void MemoryDump(PCB PCB) => diagnosticsManager.MemoryDump(PCB);
        CoreDump,
            public void CoreDump(PCB PCB, VerboseLevel level = VerboseLevel.Detailed) => diagnosticsManager.CoreDump(PCB, level);
        ErrorDump,
            public void ErrorDump(PCB PCB) => diagnosticsManager.ErrorDump(PCB);
            public void ErrorDump() => diagnosticsManager.ErrorDump();

        DebugDump,
            public void DebugDump() => diagnosticsManager.DebugDump();

        // Stats
        GetSchedulingStats,
            public Dictionary<int, SchedulingStats> GetSchedulingStats() => diagnosticsManager.GetSchedulingStats();
        RecordSchedulingStats,
            public void RecordSchedulingStats(PCB PCB) => diagnosticsManager.RecordSchedulingStats(PCB);
        PrintSchedulingStats,
            public void PrintSchedulingStats() => diagnosticsManager.SchedulingStats();
        ClearSchedulingStats,
            public void ClearSchedulingRecords() => diagnosticsManager.ClearSchedulingRecords();

        // Gantt
        PrintGanttChart,
            public void PrintGanttChart() => diagnosticsManager.GanttChart();
        ClearGantt,
            public void ClearGanttRecords() => diagnosticsManager.ClearGanttRecords();

        // Verbosity
        SetVerboseLevel,
            public void SetVerboseLevel(VerboseLevel level) => diagnosticsManager.SetVerboseLevel(level);
        EnableVerboseFlag,
            public void EnableVerboseFlag(VerboseFlags flag) => diagnosticsManager.EnableFlag(flag);
        DisableVerboseFlag,
            public void DisableVerboseFlag(VerboseFlags flag) => diagnosticsManager.DisableFlag(flag);
        DisplayVerboseSettings
            public void DisplayVerboseSettings() => diagnosticsManager.DisplayVerboseSettings();

 
public void DisableGantt() => diagnosticsManager.TrackTickInfo = false;
*/