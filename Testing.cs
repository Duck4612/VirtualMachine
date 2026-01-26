using System;

namespace VM
{
	public class Testing(MainMemory memory, CPU cpu, Loader loader, Interpreter interpreter)
	{
		private MainMemory Memory = memory;
		private CPU Cpu = cpu;
		private Loader loader = loader;
		private Interpreter interpreter = interpreter;

        private string[] testFiles = {"adr.osx", "mov.osx", "str.osx", "strb.osx", "ldr.osx", "ldrb.osx", "bx.osx", "b.osx", "bne.osx", "bgt.osx",
        "blt.osx", "beq.osx", "cmp.osx", "and.osx", "orr.osx", "eor.osx", "add.osx", "sub.osx", "mult.osx", "div.osx", "swi1.osx", "bl.osx"};

		public bool Test()
		{
            for (int i = 0; i < testFiles.Length; i++)
            {
                loader.Load(testFiles[i], true);
            }

            for (int i = 0; i < testFiles.Length; i++)
            {
                interpreter.Execute(i, true);
            }

            for (int i = 0; i < testFiles.Length; i++)
            {
                memory.CoreDump(i, true);
            }

            for (int i = 0; i < testFiles.Length; i++)
            {
                memory.ErrorDump(i, true);
            }


            return true;
		}
	}
}
