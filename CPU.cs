using System;

namespace VM
{
    public class CPU(MainMemory memory)
    {
        private readonly MainMemory memory = memory; 
        public enum REG_ID
        {
            R0 = 0,
            R1 = 1,
            R2 = 2,
            R3 = 3,
            R4 = 4,
            R5 = 5,
            SP = 6,
            FP = 7,
            SL = 8,
            Z = 9,
            SB = 10,
            PC = 11
        }

        static string[] REG_NAME = { "R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC" };
        string[] IREG_NAME = { "[R0]", "[R1]", "[R2]", "[R3]", "[R4]", "[R5]", "[SP]", "[FP]", "[SL]", "[Z]", "[SB]", "[PC]" };

        int[] REG = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        public int ModeBit { get; set; } = 1; //1 = user mode, 0 = kernel mode

        public void SetRegister(int regID, int value)
        {
            REG[regID] = value;
        }

        public void SetRegister(REG_ID regID, int value)
        {
            REG[(int)regID] = value;
        }

        public int GetRegister(int regID)
        {
            return REG[regID];
        }

        public int GetRegister(REG_ID regID)
        {
            return REG[(int)regID];
        }
    }
}