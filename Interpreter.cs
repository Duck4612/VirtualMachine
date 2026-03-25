namespace VM
{
    public class Interpreter
    {
        private readonly CPU cpu;
        private readonly Func<int, Byte> Read;  //read and write functions are passed in already being conversions from physical to logical addressing
        private readonly Action<int, byte> Write;
        public const int InstructionSize = 6; //all instructions are 6 bytes long

        public Interpreter(CPU cpu, Func<int, Byte> Read, Action<int, byte> Write)
        {
            this.cpu = cpu;
            this.Read = Read;
            this.Write = Write;
        }

        private int PC(int offset) => cpu.GetRegister((int)Reg.PC) + offset;
        private static byte[] ToBytes(int value) => BitConverter.GetBytes(value);
        private int ToInt32(int register, int offset) 
            => BitConverter.ToInt32([
                Read(register + offset),
                Read(register + offset + 1),
                Read(register + offset + 2),
                Read(register + offset + 3)], 0
            );

        private int ToInt32(int offset) 
            => BitConverter.ToInt32([
                Read(PC(offset)),
                Read(PC(offset + 1)),
                Read(PC(offset + 2)),
                Read(PC(offset + 3))], 0
            );


        public ExecutionResult Interpret()
        {
            var Byte = (INSTR)Read(PC(0)); //fetch
            switch (Byte) //decode
            {
                case INSTR.ADR: //execute
                    return ADR();
                case INSTR.MOV:
                    return MOV();
                case INSTR.STR:
                    return STR();
                case INSTR.STRB:
                    return STRB();
                case INSTR.LDR:
                    return LDR();
                case INSTR.LDRB:
                    return LDRB();
                case INSTR.BX:
                    return BX();
                case INSTR.B:
                    return B();
                case INSTR.BNE:
                    return BNE();
                case INSTR.BGT:
                    return BGT();
                case INSTR.BLT:
                    return BLT();
                case INSTR.BEQ:
                    return BEQ();
                case INSTR.CMP:
                    return CMP();
                case INSTR.AND:
                    return AND();
                case INSTR.ORR:
                    return ORR();
                case INSTR.EOR:
                    return EOR();
                case INSTR.ADD:
                    return ADD();
                case INSTR.SUB:
                    return SUB();
                case INSTR.MUL:
                    return MUL();
                case INSTR.DIV:
                    return DIV();
                case INSTR.SWI:
                    return SWI();
                case INSTR.BL:
                    return BL();
                case INSTR.MVI:
                    return MVI();
                default:
                    return new ExecutionResult.Fault(ErrorCode.IllegalInstruction);
            }
        }

        private ExecutionResult ADR()
        {
            var register = Read(PC(1));
            var value = ToInt32(2);
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult MOV()
        {
            var register = Read(PC(1));
            var value = cpu.GetRegister(Read(PC(2)));
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult STR()
        {
            var location = cpu.GetRegister(Read(PC(2)));
            var value = cpu.GetRegister(Read(PC(1)));
            byte[] bytes = ToBytes(value);
            for (int i = 0; i < 4; i++)
            {
                Write(location + i, bytes[i]);
            }
            return new ExecutionResult.Continue();
        }

        private ExecutionResult STRB()
        {
            var location = cpu.GetRegister(Read(PC(2)));
            var value = (byte)cpu.GetRegister(Read(PC(1)));
            Write(location, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult LDR()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var value = ToInt32(r2, 0);
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult LDRB()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var value = Read(r2);
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult BX()
        {
            var value = cpu.GetRegister(Read(PC(1))) - InstructionSize;
            cpu.SetRegister((int)Reg.PC, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult B()
        {
            var value = ToInt32(1) - InstructionSize;
            cpu.SetRegister((int)Reg.PC, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult BNE()
        {
            if (cpu.GetRegister((int)Reg.Z) != 0)
            {
                return B();
            }
            return new ExecutionResult.Continue();
        }

        private ExecutionResult BGT()
        {
            if (cpu.GetRegister((int)Reg.Z) > 0)
            {
                return B();
            }
            return new ExecutionResult.Continue();
        }

        private ExecutionResult BLT()
        {
            if (cpu.GetRegister((int)Reg.Z) < 0)
            {
                return B();
            }
            return new ExecutionResult.Continue();
        }

        private ExecutionResult BEQ()
        {
            if (cpu.GetRegister((int)Reg.Z) == 0)
            {
                return B();
            }
            return new ExecutionResult.Continue();
        }

        private ExecutionResult CMP()
        {
            var register = (int)Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 - r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult AND()
        {
            var register = (int)Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 & r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult ORR()
        {
            var register = (int)Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 | r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult EOR()
        {
            var register = (int)Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 ^ r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult ADD()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 + r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult SUB()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 - r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult MUL()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 * r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult DIV()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            if (r3 == 0)
            {
                return new ExecutionResult.Fault(ErrorCode.DivisionByZero);
            }
            var value = r2 / r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }

        private ExecutionResult SWI()
        {
            return new ExecutionResult.Trap((INTRPT)Read(PC(1)));
        }

        private ExecutionResult BL()
        {
            cpu.SetRegister((int)Reg.R5, PC(InstructionSize));
            B();
            return new ExecutionResult.Continue();
        }

        private ExecutionResult MVI()
        {
            var register = Read(PC(1));
            var value = ToInt32(2);
            cpu.SetRegister(register, value);
            return new ExecutionResult.Continue();
        }
    }
}