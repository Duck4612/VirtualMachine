namespace VM
{
    public abstract record SchedulerRequest : IKernelRequest
    {
        public record SetSchedulingAlgorithm(ISchedulingAlgorithm Algorithm) : SchedulerRequest;

        public record ProcessFinishedTimeslice(PCB PCB) : SchedulerRequest;

        public record ScheduleDetails() : SchedulerRequest;
    }
}