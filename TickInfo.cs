namespace VM
{
    public record TickInfo(
        int TickCount,
        Dictionary<int, int> arrivals,
        Dictionary<int, int> completions,
        Dictionary<int, ProgramStatus> ProcessStates,
        Dictionary<int, int> QueueLevels
    );
}