namespace VM
{
    public record DiagnosticsRequest(
        DiagnosticsOperation Operation,
        PCB? PCB = null,
        object? Payload = null
    ) : KernelRequest;
}