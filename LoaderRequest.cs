namespace VM
{
    public abstract record LoaderRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record SubmitPrograms(List<(string path, int arrival)> Programs) : LoaderRequest;

        public record AdmitArrivals(int TickCount) : LoaderRequest;

        public record LoadJobQueue() : LoaderRequest;

        public record ScheduleArrival(string Path, int Arrival) : LoaderRequest;
    }
}