using System;

namespace VM
{
    public class CPU(MainMemory memory)
    {
        static string[] REG_NAME = { "R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC" };

        private int[] Registers = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        public int ModeBit { get; set; } = 1; //1 = user mode, 0 = kernel mode
        private int loadedPID = -1;
        private readonly MainMemory memory = memory;

        public void SetRegister(int regID, int value) => Registers[regID] = value;
        
        public void SetRegister(Reg regID, int value) => Registers[(int)regID] = value;
        
        public int GetRegister(int regID) => Registers[regID];
        
        public int GetRegister(Reg regID) => Registers[(int)regID];

        public void IncrementPC(int value) => Registers[(int)Reg.PC] += value;

        public void LoadRegistersFromPCB(PCB pcb)
        {
            if (loadedPID == pcb.PID)
                return;

            //SaveRegistersToPCB(memory.GetPCB(loadedPID)!);
            loadedPID = pcb.PID;

            for (int i = 0; i < Registers.Length; i++)
            {
                Registers[i] = pcb.registers[i];
            }
        }

        public void SaveRegistersToPCB(PCB pcb)
        {
            for (int i = 0; i < Registers.Length; i++)
            {
                pcb.registers[i] = Registers[i];
            }
        }

        public void PrintRegisters()
        {
            Console.WriteLine("CPU Registers:");
            for (int i = 0; i < Registers.Length; i++)
            {
                Console.WriteLine($"{REG_NAME[i]}: {Registers[i]}");
            }
        }
    }
}