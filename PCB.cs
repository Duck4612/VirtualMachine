namespace VM {
    public class PCB //ProcessControlBlock
    {
        public PCB(int PID, int bSize, int PC, int loaderAddress, bool verbose)
        {
            this.PID = PID;
            status = ProgramStatus.New;
            this.verbose = verbose;
            lowerMemoryLimit = loaderAddress;
            upperMemoryLimit = loaderAddress + bSize - 1;
            registers[(int)Reg.PC] = PC + loaderAddress;
        }

        public int PID; // 1 int
        public ProgramStatus status; // 1 int
        public bool verbose;
        public int? PIDQueuePointer = null; // 1 int
        public int lowerMemoryLimit, upperMemoryLimit; // 2 ints (maybe could be bytes?)
        public int[] registers = new int[11]; //R1, R2, R3, R4, R5, SP, FP, SL, Z, SB, PC 11 ints
    }
}
