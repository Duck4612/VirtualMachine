using System.Text;

namespace VM
{
    public class Registers
    {
        private readonly int[] set;
        public const int Length = 14;
        private readonly string[] RegisterNames = { "R0", "R1", "R2", "R3", "R4", "R5", "SP", "FP", "SL", "Z", "SB", "PC", "BR", "IR" };
        public Registers()
        {
            set = new int[Length];
        }

        public Registers(Registers other)
        {
            set = new int[Length];
            Array.Copy(other.set, set, Length);
        }

        public Registers(int bSize, int pc, int loaderAddress, int stackSize)
        {
            set = new int[Length];

            int stackBase = stackSize + bSize - 1;

            set[(int)Reg.SP] = stackBase;
            set[(int)Reg.FP] = stackBase;
            set[(int)Reg.SL] = bSize;
            set[(int)Reg.SB] = stackBase;
            set[(int)Reg.PC] = pc;
            set[(int)Reg.BR] = loaderAddress;
            set[(int)Reg.IR] = pc;
        }

        public Registers(Registers other, int baseAddress)
        {
            set = new int[Length];
            Array.Copy(other.set, set, Length);

            set[(int)Reg.Z] = 0; // child fork return
            set[(int)Reg.BR] = baseAddress;
        }

        public override string ToString()
        {
            var sb = new StringBuilder('\n');
            for (int i = 0; i < Length; i++)
                sb.Append($"{RegisterNames[i]}:{set[i], -3} ");
            sb.Append('\n');
            return sb.ToString();
        }

        // Indexer
        public int this[int index]
        {
            get => set[index];
            set => this.set[index] = value;
        }

        // Properties
        public int R0 { get => set[(int)Reg.R0]; set => set[(int)Reg.R0] = value; }
        public int R1 { get => set[(int)Reg.R1]; set => set[(int)Reg.R1] = value; }
        public int R2 { get => set[(int)Reg.R2]; set => set[(int)Reg.R2] = value; }
        public int R3 { get => set[(int)Reg.R3]; set => set[(int)Reg.R3] = value; }
        public int R4 { get => set[(int)Reg.R4]; set => set[(int)Reg.R4] = value; }
        public int R5 { get => set[(int)Reg.R5]; set => set[(int)Reg.R5] = value; }
        public int SP { get => set[(int)Reg.SP]; set => set[(int)Reg.SP] = value; }
        public int FP { get => set[(int)Reg.FP]; set => set[(int)Reg.FP] = value; }
        public int SL { get => set[(int)Reg.SL]; set => set[(int)Reg.SL] = value; }
        public int Z { get => set[(int)Reg.Z]; set => set[(int)Reg.Z] = value; }
        public int SB { get => set[(int)Reg.SB]; set => set[(int)Reg.SB] = value; }
        public int PC { get => set[(int)Reg.PC]; set => set[(int)Reg.PC] = value; }
        public int BR { get => set[(int)Reg.BR]; set => set[(int)Reg.BR] = value; }
        public int IR { get => set[(int)Reg.IR]; set => set[(int)Reg.IR] = value; }
    }
}