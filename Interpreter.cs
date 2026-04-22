namespace VM
{
    public class Interpreter
    {
        private readonly CPU cpu;
        private readonly Func<int, byte> Read;  //read and write functions are passed in already being conversions from physical to logical addressing
        private readonly Action<int, byte> Write;
        public const int InstructionSize = 6; //all instructions are 6 bytes long

        public Interpreter(CPU cpu, Func<int, byte> Read, Action<int, byte> Write)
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
            cpu.LogInstruction(Byte, PC(0));
            return Byte switch //decode
            {
                //execute
                INSTR.ADR => ADR(),
                INSTR.MOV => MOV(),
                INSTR.STR => STR(),
                INSTR.STRB => STRB(),
                INSTR.LDR => LDR(),
                INSTR.LDRB => LDRB(),
                INSTR.BX => BX(),
                INSTR.B => B(),
                INSTR.BNE => BNE(),
                INSTR.BGT => BGT(),
                INSTR.BLT => BLT(),
                INSTR.BEQ => BEQ(),
                INSTR.CMP => CMP(),
                INSTR.AND => AND(),
                INSTR.ORR => ORR(),
                INSTR.EOR => EOR(),
                INSTR.ADD => ADD(),
                INSTR.SUB => SUB(),
                INSTR.MUL => MUL(),
                INSTR.DIV => DIV(),
                INSTR.SWI => SWI(),
                INSTR.BL => BL(),
                INSTR.MVI => MVI(),
                _ => new ExecutionResult(Error: ErrorCode.IllegalInstruction, Message: $"Unrecognized instruction {Byte}"),
            };
        }

        private ExecutionResult ADR()
        {
            var register = Read(PC(1));
            var value = ToInt32(2);
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult MOV()
        {
            var register = Read(PC(1));
            var value = cpu.GetRegister(Read(PC(2)));
            cpu.SetRegister(register, value);
            return new ExecutionResult();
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
            return new ExecutionResult();
        }

        private ExecutionResult STRB()
        {
            var location = cpu.GetRegister(Read(PC(2)));
            var value = (byte)cpu.GetRegister(Read(PC(1)));
            Write(location, value);
            return new ExecutionResult();
        }

        private ExecutionResult LDR()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var value = ToInt32(r2, 0);
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult LDRB()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var value = Read(r2);
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult BX()
        {
            var value = cpu.GetRegister(Read(PC(1))) - InstructionSize;
            cpu.SetRegister((int)Reg.PC, value);
            return new ExecutionResult();
        }

        private ExecutionResult B()
        {
            var value = ToInt32(1) - InstructionSize;
            cpu.SetRegister((int)Reg.PC, value);
            return new ExecutionResult();
        }

        private ExecutionResult BNE()
        {
            if (cpu.GetRegister((int)Reg.Z) != 0)
            {
                return B();
            }
            return new ExecutionResult();
        }

        private ExecutionResult BGT()
        {
            if (cpu.GetRegister((int)Reg.Z) > 0)
            {
                return B();
            }
            return new ExecutionResult();
        }

        private ExecutionResult BLT()
        {
            if (cpu.GetRegister((int)Reg.Z) < 0)
            {
                return B();
            }
            return new ExecutionResult();
        }

        private ExecutionResult BEQ()
        {
            if (cpu.GetRegister((int)Reg.Z) == 0)
            {
                return B();
            }
            return new ExecutionResult();
        }

        private ExecutionResult CMP()
        {
            var register = Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 - r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult AND()
        {
            var register = Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 & r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult ORR()
        {
            var register = Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 | r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult EOR()
        {
            var register = Reg.Z;
            var r2 = cpu.GetRegister(Read(PC(1)));
            var r3 = cpu.GetRegister(Read(PC(2)));
            var value = r2 ^ r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult ADD()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 + r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult SUB()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 - r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult MUL()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            var value = r2 * r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult DIV()
        {
            var register = Read(PC(1));
            var r2 = cpu.GetRegister(Read(PC(2)));
            var r3 = cpu.GetRegister(Read(PC(3)));
            if (r3 == 0)
            {
                return new ExecutionResult(Error: ErrorCode.DivisionByZero, Message: $"Attempt to divide by 0");
            }
            var value = r2 / r3;
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }

        private ExecutionResult SWI()
        {
            return new ExecutionResult(Interrupt: (INTRPT)Read(PC(1)));
        }

        private ExecutionResult BL()
        {
            cpu.SetRegister(Reg.R5, PC(InstructionSize));
            B();
            return new ExecutionResult();
        }

        private ExecutionResult MVI()
        {
            var register = Read(PC(1));
            var value = ToInt32(2);
            cpu.SetRegister(register, value);
            return new ExecutionResult();
        }
    }
}