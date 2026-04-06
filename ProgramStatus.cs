public enum ProgramStatus
{
    New,        //A process that has been created but has not yet been admitted to the ready queue
    Ready,      //A process that is ready to be executed by the CPU but is not currently running
    Running,    //A process that is currently being executed by the CPU
    Waiting,    //A process that is waiting for some event to occur (e.g., I/O completion, a signal from another process) and cannot proceed until that event occurs
    Terminated, //A process that has completed execution and has been removed from the ready queue but still has an entry in the process table for bookkeeping purposes
    Zombie      //A process that has completed execution but still has an entry in the process table because its parent has not yet collected its exit code
}