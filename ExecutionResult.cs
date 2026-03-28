namespace VM
{
    public record ExecutionResult(INTRPT? Interrupt = null, ErrorCode? Error = null, string? Message = null);    
}
