namespace VM
{
    public class PCB
    {
        public static readonly PCB Null = new();
        public const int NullPID = -1;
        public const int bytesPerInt = 4;
        public static readonly int PCBSize = Enum.GetValues(typeof(PCBOffset)).Cast<int>().Max() * bytesPerInt;
        private readonly PCBMemoryAccessor mem;

        public static PCB[] Array(int size)
        {
            var array = new PCB[size];
            for (int i = 0; i < size; i++)
            {
                array[i] = Null;
            }
            return array;
        }

        public PCB()
        {
            int fakeRead(int fakeParam) => -1;
            void fakeWrite(int fakeParam1, int fakeParam2) { }
            mem = new PCBMemoryAccessor(fakeRead, fakeWrite);
            registers = new Registers(new RegisterAccess(fakeRead, fakeWrite));
        }

        public PCB(PCBMemoryAccessor mem)
        {
            this.mem = mem;
            var regAccess = new RegisterAccess(mem, (int)PCBOffset.RegistersStart);
            registers = new Registers(regAccess);
        }

        public void InitializeNew(int pid, int parentPid)
        {
            PID = pid;
            Status = ProgramStatus.New;

            QueuePointer = -1;
            ParentPID = parentPid;
            FirstChildPID = -1;
            NextSiblingPID = -1;

            ExitCode = 0;
            QueueLevel = 0;
            TimeSlicesUsed = 0;
            PreemptedTimeSlices = 0;

            var registersToSet = Enum.GetValues(typeof(Reg)).Cast<Reg>();
            foreach (var reg in registersToSet)
            {
                registers[reg] = 0;
            }

            ArrivalTime = -1;
            StartTime = -1;
            CompletionTime = -1;

            TotalRunTime = 0;
            TotalWaitTime = 0;

            LastReadyTime = -1;
            LastStartRunTime = -1;
            WakeupTime = -1;
        }

        public Registers registers;
        public int PID { get => mem.Read((int)PCBOffset.PID); set => mem.Write((int)PCBOffset.PID, value); }
        public ProgramStatus Status { get => (ProgramStatus)mem.Read((int)PCBOffset.Status); set => mem.Write((int)PCBOffset.Status, (int)value); }
        public int QueuePointer { get => mem.Read((int)PCBOffset.QueuePointer); set => mem.Write((int)PCBOffset.QueuePointer, value); } // = Null
        public int ParentPID { get => mem.Read((int)PCBOffset.ParentPID); set => mem.Write((int)PCBOffset.ParentPID, value); } // = Null
        public int FirstChildPID { get => mem.Read((int)PCBOffset.FirstChildPID); set => mem.Write((int)PCBOffset.FirstChildPID, value); } // = Null
        public int NextSiblingPID { get => mem.Read((int)PCBOffset.NextSiblingPID); set => mem.Write((int)PCBOffset.NextSiblingPID, value); } // = Null
        public int ExitCode { get => mem.Read((int)PCBOffset.ExitCode); set => mem.Write((int)PCBOffset.ExitCode, value); } // = 0;
        public int QueueLevel { get => mem.Read((int)PCBOffset.QueueLevel); set => mem.Write((int)PCBOffset.QueueLevel, value); } //= 0;
        public int TimeSlicesUsed { get => mem.Read((int)PCBOffset.TimeSlicesUsed); set => mem.Write((int)PCBOffset.TimeSlicesUsed, value); } //= 0;
        public int PreemptedTimeSlices { get => mem.Read((int)PCBOffset.PreemptedTimeSlices); set => mem.Write((int)PCBOffset.PreemptedTimeSlices, value); } //= 0; //Number of time slices where process was preempted by timeslice expiration
        public int ArrivalTime { get => mem.Read((int)PCBOffset.ArrivalTime); set => mem.Write((int)PCBOffset.ArrivalTime, value); } //= -1;      //Time when status is first set to ProgramStatus.Ready
        public int StartTime { get => mem.Read((int)PCBOffset.StartTime); set => mem.Write((int)PCBOffset.StartTime, value); } //= -1;        //Time when status is first set to ProgramStatus.Running
        public int CompletionTime { get => mem.Read((int)PCBOffset.CompletionTime); set => mem.Write((int)PCBOffset.CompletionTime, value); } //= -1;   //Time when status is set to ProgramStatus.Terminated
        public int TotalRunTime { get => mem.Read((int)PCBOffset.TotalRunTime); set => mem.Write((int)PCBOffset.TotalRunTime, value); } //= 0;      //Cumulative time status has been ProgramStatus.Running
        public int TotalWaitTime { get => mem.Read((int)PCBOffset.TotalWaitTime); set => mem.Write((int)PCBOffset.TotalWaitTime, value); } //= 0;     //Cumulative time status has been ProgramStatus.Ready or ProgramStatus.Waiting
        public int LastReadyTime { get => mem.Read((int)PCBOffset.LastReadyTime); set => mem.Write((int)PCBOffset.LastReadyTime, value); } //= -1;    //Time when status was last set to ProgramStatus.Ready
        public int LastStartRunTime { get => mem.Read((int)PCBOffset.LastStartRunTime); set => mem.Write((int)PCBOffset.LastStartRunTime, value); } //= -1; //Time when status was last set to ProgramStatus.Running
        public int WakeupTime { get => mem.Read((int)PCBOffset.WakeupTime); set => mem.Write((int)PCBOffset.WakeupTime, value); } //= -1;


        public int Size => registers[Reg.SB] - 1;

        public override string ToString()
        {
            var pcbString = $"PID: {PID} ";
            pcbString += registers.ToString();
            return pcbString;
        }

        public override bool Equals(object? obj)
        {
            if (obj is PCB other)
                return this.PID == other.PID;

            if (obj is int pid)
                return this.PID == pid;

            return false;
        }

        public override int GetHashCode()
        {
            return PID.GetHashCode();
        }

        public static bool operator ==(PCB? left, PCB? right)
        {
            if (ReferenceEquals(left, right))
                return true;

            if (left is null || right is null)
                return false;

            return left.PID == right.PID;
        }

        public static bool operator ==(int left, PCB? right)
        {
            if (right is null)
                return false;

            return left == right.PID;
        }

        public static bool operator ==(PCB? left, int right)
        {
            if (left is null)
                return false;

            return left.PID == right;
        }

        public static bool operator !=(PCB? left, PCB? right)
        {
            return !(left == right);
        }

        public static bool operator !=(int left, PCB? right)
        {
            return !(left == right);
        }

        public static bool operator !=(PCB? left, int right)
        {
            return !(left == right);
        }
    }
}