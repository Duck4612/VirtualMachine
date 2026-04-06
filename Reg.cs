namespace VM
{
    public enum Reg
    {
        R0 = 0,
        R1 = 1,
        R2 = 2,
        R3 = 3,
        R4 = 4,
        R5 = 5,     
        SP = 6,     //Stack Pointer, holds the current top of the stack in this design
        FP = 7,     //Frame Pointer, used for referencing function parameters and local variables in this design
        SL = 8,     //Stack Limit, holds the maximum address of the stack segment
        Z = 9,      //Flag Register, used for comparisons
        SB = 10,    //Stack Base, holds the starting address of the stack segment in this design
        PC = 11,    //Program Counter, holds the address of the next instruction to execute
        BR = 12,    //Base Register, used for base address of code segment in this design
        IR = 13,    //Instruction Regiter, holds the initial location of PC (used for diagnostics display)




        Length = 14
    }
}