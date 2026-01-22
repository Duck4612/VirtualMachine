using System;
using System.Text;

namespace VM
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("--Initializing Virtual Machine--");
            var memory = new MainMemory();
            var cpu = new CPU(memory);
            var loader = new Loader(memory);
            var interpreter = new Interpreter(cpu, memory);
            var vm = new VirtualMachine(cpu, memory, loader, interpreter);

            var shell = new VM(memory, loader, interpreter);
            shell.Run();
        }
    }
}
