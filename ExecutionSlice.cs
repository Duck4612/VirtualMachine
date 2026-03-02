namespace VM
{
    public record ExecutionSlice(int PID, int Start, int End, int CPUIndex = 0);
}
