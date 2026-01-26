using System;

namespace VM
{
    public class Scheduler
    {
        public Scheduler()
        {

        }



        public void Schedule(int PID)
        {
            if (PID == loaderPID)
            {
                memory.SetProgramStatus(PID, ProgramStatus.Running);
                if (loader.Step(PID))
                {
                    memory.SetProgramStatus(PID, ProgramStatus.Ready);
                }
                else
                {
                    memory.SetProgramStatus(PID, ProgramStatus.Waiting);
                }
                return;
            }
        }
    }
}
