namespace VM
{
    public enum INTRPT
    {
        Halt = 0, //halt
        Fork = 1, //fork -> puts created childs PID in Z of parent, 0 in Z of child, -1 in Z on failure
        Wait = 2, //wait -> puts returning childs PID in R0 of parent
        Exit = 3, //Exit


        INT10 = 10,
        INT11 = 11,
        INT12 = 12,

        Sleep = 20,

        Print0 = 30,
        Print1 = 31,
        Print2 = 32,
        Print3 = 33,
        Print4 = 34,
        Print5 = 35,

        IOSimulation = 50,
        QueueLevelOutput = 51,
    }
}