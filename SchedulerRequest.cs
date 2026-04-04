namespace VM
{
    public abstract record SchedulerRequest : IKernelRequest
    {
        public int RequestingPID { get; init; } = 0;
        public record SetSchedulingAlgorithm(ISchedulingAlgorithm Algorithm) : SchedulerRequest;

        public record ProcessFinishedTimeslice(PCB PCB) : SchedulerRequest;

        public record ScheduleDetails() : SchedulerRequest;
    }
}