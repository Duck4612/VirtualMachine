namespace VM
{
    public enum ErrorCode
    {
        //Runtime faults
        DivisionByZero,
        SegmentationFault,           // memory access outside bounds
        IllegalInstruction,          // unknown opcode
        StackOverflow,
        StackUnderflow,

        //Memory errors
        InvalidMemoryAccess,
        MemoryUnderflow,
        MemoryOverflow,
        InvalidMemoryRange,
        MemoryOverlap,
        ProtectedMemory,
        PermissionDenied,

        //Loader Errors
        InvalidProgramHeader,
        InvalidFileFormat,
        InvalidHeader,
        InvalidLoadInfo,
        FileNotFound,

        //Process Errors
        InvalidStateTransition,
        InvalidPreempt,

        //Trap Errors
        InvalidTrap,
        UnauthorizedTrap,
        UnknownInterrupt,

        //Kernel Errors
        InvalidPID,
        ProcessNotFound,
        QueueCorruption,

        //IPC Errors
        UnavailableIPCKey,

    }
}