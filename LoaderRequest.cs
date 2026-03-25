namespace VM
{
    public record LoaderRequest(
        LoaderOperation Operation,
        object? Payload = null
    ) : KernelRequest;
}