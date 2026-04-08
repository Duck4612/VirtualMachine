using System.Text;

namespace VM
{
    public class Registers
    {
        public static readonly int Length = Enum.GetValues(typeof(Reg)).Length - 1;
        private readonly string[] RegisterNames = { "R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC", "BR", "IR" };
        private readonly RegisterAccess mem;
        public Registers(RegisterAccess mem)
        {
            this.mem = mem;
        }

        public void CopyTo(Registers destination)
        {
            for (int i = 0; i < Length; i++)
            {
                destination[(Reg)i] = this[(Reg)i];
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder('\n');
            for (int i = 0; i < Length; i++)
                sb.Append($"{RegisterNames[i]}:{this[(Reg)i], -3} ");
            sb.Append('\n');
            return sb.ToString();
        }

        // Indexer
        public int this[Reg index]
        {
            get => mem.Read((int)index);
            set => mem.Write((int)index, value);
        }

        // Properties
        public int R0 { get => mem.Read((int)Reg.R0); set => mem.Write((int)Reg.R0, value); }
        public int R1 { get => mem.Read((int)Reg.R1); set => mem.Write((int)Reg.R1, value); }
        public int R2 { get => mem.Read((int)Reg.R2); set => mem.Write((int)Reg.R2, value); }
        public int R3 { get => mem.Read((int)Reg.R3); set => mem.Write((int)Reg.R3, value); }
        public int R4 { get => mem.Read((int)Reg.R4); set => mem.Write((int)Reg.R4, value); }
        public int R5 { get => mem.Read((int)Reg.R5); set => mem.Write((int)Reg.R5, value); }
        public int SP { get => mem.Read((int)Reg.SP); set => mem.Write((int)Reg.SP, value); }
        public int FP { get => mem.Read((int)Reg.FP); set => mem.Write((int)Reg.FP, value); }
        public int SL { get => mem.Read((int)Reg.SL); set => mem.Write((int)Reg.SL, value); }
        public int Z { get => mem.Read((int)Reg.Z); set => mem.Write((int)Reg.Z, value); }
        public int SB { get => mem.Read((int)Reg.SB); set => mem.Write((int)Reg.SB, value); }
        public int PC { get => mem.Read((int)Reg.PC); set => mem.Write((int)Reg.PC, value); }
        public int BR { get => mem.Read((int)Reg.BR); set => mem.Write((int)Reg.BR, value); }
        public int IR { get => mem.Read((int)Reg.IR); set => mem.Write((int)Reg.IR, value); }
    }
}