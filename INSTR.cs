using System;

namespace VM
{
    public enum INSTR
    {
        ADR = 0,
        MOV = 1,
        STR = 2,
        STRB = 3,
        LDR = 4,
        LDRB = 5,
        BX = 6,
        B = 7,
        BNE = 8,
        BGT = 9,
        BLT = 10,
        BEQ = 11,
        CMP = 12,
        AND = 13,
        ORR = 14,
        EOR = 15,
        ADD = 16,
        SUB = 17,
        MUL = 18,
        DIV = 19,
        SWI = 20,
        BL = 21,
        MVI = 22
    }
}
