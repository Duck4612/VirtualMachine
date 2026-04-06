namespace VM
{
    public enum PCBOffset
    {
        //Basic info
        PID = 0,
        Status = PID + 1,
        QueuePointer = Status + 1,

        //Fork info
        ParentPID = QueuePointer + 1,
        FirstChildPID = ParentPID + 1,
        NextSiblingPID = FirstChildPID + 1,
        ExitCode = NextSiblingPID + 1,

        //Schedling info
        QueueLevel = ExitCode + 1,
        TimeSlicesUsed = QueueLevel + 1,
        PreemptedTimeSlices = TimeSlicesUsed + 1,

        //Registers
        RegistersStart = PreemptedTimeSlices + 1,

        //Scheduling stats
        ArrivalTime = RegistersStart + Reg.Length + 1,
        StartTime = ArrivalTime + 1,
        CompletionTime = StartTime + 1,
        TotalRunTime = CompletionTime + 1,
        TotalWaitTime = TotalRunTime + 1,
        LastReadyTime = TotalWaitTime + 1,
        LastStartRunTime = LastReadyTime + 1,
        WakeupTime = LastStartRunTime + 1,
    }
}