namespace VM
{
    public abstract record LoaderRequest : IKernelRequest
    {
        public record SubmitPrograms(List<(string path, int arrival)> Programs) : LoaderRequest, IKernelRequest;

        public record AdmitArrivals(int TickCount) : LoaderRequest, IKernelRequest;

        public record LoadJobQueue() : LoaderRequest, IKernelRequest;

        public record ScheduleArrival(string Path, int Arrival) : LoaderRequest, IKernelRequest;
    }
}