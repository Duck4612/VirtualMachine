namespace VM
{
    [Flags]
    public enum VerboseFlags
    {
        None = 0,
        Scheduler = 1 << 0,
        Process = 1 << 1,
        Memory = 1 << 2,
        Trap = 1 << 3,
        CPU = 1 << 4,
        Queue = 1 << 5,
        Error = 1 << 6,
        IPC = 1 << 7,
        All = int.MaxValue
    }
}