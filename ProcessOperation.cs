namespace VM
{
    public enum ProcessOperation
    {
        Fork,
        Exit,
        Wait,
        Terminate,
        RegisterPCB,
        GetNextJob,
        GetNextReady,
        SetStatus,
        QueueDump
    }
}