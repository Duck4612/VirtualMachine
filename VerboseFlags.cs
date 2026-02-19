[Flags]
public enum VerboseFlags
{
    None = 0,
    Scheduler = 1 << 0,
    Process = 1 << 1,
    Memory = 1 << 2,
    Traps = 1 << 3,
    CPU = 1 << 4,
    Queues = 1 << 5,
    Syscalls = 1 << 6,
    All = int.MaxValue
}
