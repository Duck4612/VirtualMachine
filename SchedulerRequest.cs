namespace VM
{
    public abstract record SchedulerRequest : IKernelRequest
    {
        public record SetSchedulingAlgorithm(ISchedulingAlgorithm Algorithm) : SchedulerRequest, IKernelRequest;

        public record ProcessFinishedTimeslice(PCB PCB) : SchedulerRequest, IKernelRequest;

        public record ScheduleDetails() : SchedulerRequest, IKernelRequest;
    }
}