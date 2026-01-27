using System;

namespace VM
{
    public class Scheduler(Loader loader, Interpreter interpreter, MainMemory memory)
    {


        private readonly Loader loader = loader;
        private readonly Interpreter interpreter = interpreter;
        private readonly MainMemory memory = memory;
        
        private int? runningPID = null;
        public void Tick()
        {
            // 1. Run loader daemon (kernel task)
            //if loader.ProgramStatus == ProgramStatus.Ready
            //  loader.Step(0)
            bool loaderActive = loader.Step(0);

            // 2. If no process is running, select one
            if (runningPID == null)
            {
                runningPID = SelectNextReadyProcess();
                if (runningPID == null)
                    return; // idle tick
            }

            // 3. Execute one instruction
            interpreter.Step(runningPID.Value);

            // 4. Check process state after execution
            var pcb = memory.GetPCB(runningPID.Value);
            if (pcb == null)
            {
                runningPID = null;
                return;
            }

            switch (pcb.status)
            {
                case ProgramStatus.Terminated:
                    runningPID = null;
                    break;

                case ProgramStatus.Waiting:
                    runningPID = null;
                    break;

                case ProgramStatus.Running:
                    // cooperative yield (for now)
                    memory.SetProgramStatus(runningPID.Value, ProgramStatus.Ready);
                    runningPID = null;
                    break;
            }
        }

        private int? SelectNextReadyProcess()
        {
            // VERY rough: just grab the head of ready queue
            // Later this becomes priority / time slicing logic
            return memory.ReadyQueueHead();
        }
    }
}
