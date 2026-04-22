namespace VM
{
    public enum INTRPT
    {
        Halt = 0,           //halt
        Fork = 1,           //fork -> puts created childs PID in Z of parent, 0 in Z of child, -1 in Z on failure
        Wait = 2,           //wait -> puts returning childs PID in R0 of parent
        Exit = 3,           //Exit

        //seminit
        //mutexinit
        //wait/lock
        //signal/unlock
        //destroy
        SemInit = 10,       //init a semaphore with name specified in memory at address in R0 and initial count specified in R1
        MutexInit = 11,     //init a mutex with name specified in memory at address in R0
        SyncWait = 12,      //wait on a semaphore/lock a mutex
        SyncSignal = 13,    //signal a semaphore/unlock a mutex
        SyncRelease = 14,   //allow for garbage collection of sync object

        ShmOpen = 20,       //Open a shared memory segment with name specified in memory at address in R0 and size specified in R1, returns handle in R0 or -1 on failure
        ShmAt = 21,          //Map a shared memory segment with handle specified in R0 to the process's address space, returns starting address in R0 or -1 on failure
        ShmDt = 22,          //Detach a shared memory segment with handle specified in R0 from the process's address space, returns 0 on success or -1 on failure
        ShmUnlink = 23,     //Unlink a shared memory segment with name specified in memory at address in R0, returns 0 on success or -1 on failure



        Print0 = 30,        //Print value of register 0
        Print1 = 31,        //Print value of register 1
        Print2 = 32,        //Print value of register 2
        Print3 = 33,        //Print value of register 3
        Print4 = 34,        //Print value of register 4
        Print5 = 35,        //Print value of register 5

        Sleep = 40,         //Sleep for number of ticks specified in R0

        IOSimulation = 50,  
        QueueLevelOutput = 51,      //Output the current queue level of the process
    }
}