using System;
using System.Text;

namespace VM
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("--Initializing Virtual Machine--");
            var vm = new VirtualMachine();
            vm.Initialize();
        }
    }
}
