namespace VM
{
    public enum DiagnosticsOperation
    {
        // Logging
        Log,
        LogError,

        // Dumps
        MemoryDump,
        CoreDump,
        ErrorDump,
        DebugDump,

        // Stats
        GetSchedulingStats,
        RecordSchedulingStats,
        PrintSchedulingStats,
        ClearSchedulingRecords,


        // Gantt
        PrintGanttChart,
        ClearGanttRecords,

        // Verbosity
        SetVerboseLevel,
        EnableVerboseFlag,
        DisableVerboseFlag,
        DisplayVerboseSettings
    }
}