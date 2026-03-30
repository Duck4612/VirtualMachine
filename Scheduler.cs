namespace VM
{
    public class Scheduler(Kernel kernel, int cpuLength)
    {
        private readonly Kernel kernel = kernel;    
        private ISchedulingAlgorithm Algorithm = new RoundRobin(8);
        private readonly SchedulingDecision[] lastSelected = SchedulingDecision.Array(cpuLength);
        public event Action<PCB, int>? ProcessPreempted;
        private const int slicesPerEvaluation = 5;

        public IKernelResult HandleRequest(SchedulerRequest request)
        {
            switch (request)
            {
                case SchedulerRequest.SetSchedulingAlgorithm r:
                    {
                        SetSchedulingAlgorithm(r.Algorithm);
                        return KernelResult.Ok();
                    }
                case SchedulerRequest.ProcessFinishedTimeslice r:
                    {
                        CheckQueueLevel(r.PCB);
                        return KernelResult.Ok();
                    }
                case SchedulerRequest.ScheduleDetails r:
                    {
                        ScheduleDetails();
                        return KernelResult.Ok();
                    }
                default:
                    return KernelResult.Fail($"Unknown scheduler request");
            }
        }

        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm)
        {
            Algorithm = algorithm;
            var logInfo = LogCatalog.SchedulingAlgorithmSet(algorithm);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));

        }

        public void ScheduleDetails()
        {
            Console.WriteLine(Algorithm.Details());
        }

        public PCB Select(int i)
        {
            var previousPCB = lastSelected[i].PCB;
            lastSelected[i] = Algorithm.Schedule(GetNextReady, lastSelected[i]);
            var nextPCB = lastSelected[i].PCB;
            if (previousPCB != PCB.Null && previousPCB != nextPCB)
            {
                var logInfo = LogCatalog.SchedulingDecision(i, previousPCB, nextPCB, lastSelected[i].TimeUntilPremption);
                kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
                
            }
            return lastSelected[i].PCB;
        }

        private PCB GetNextReady(int queueLevel) => kernel.Request(new ProcessRequest.GetNextReady(QueueLevel: queueLevel)).Data;
        

        public void CheckPreemption(int i)
        {
            var PCB = lastSelected[i].PCB;
            if (lastSelected[i].TimeUntilPremption == 0 && PCB.status == ProgramStatus.Running)
            {
                PreemptProcess(PCB, i);
            }
        }

        public void PreemptProcess(PCB PCB, int i)
        {
            if (PCB == PCB.Null)
                return;

            var logInfo = LogCatalog.TimeQuantumExpired(PCB, i);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
            ProcessPreempted?.Invoke(PCB, i);
        }

        public void CheckQueueLevel(PCB PCB)
        {
            if (PCB.TimeSlicesUsed < slicesPerEvaluation)
                return;

            AdjustQueueLevel(PCB);
        }

        private void AdjustQueueLevel(PCB PCB)
        {
            if (Algorithm.Name != "Multi-Level Queue")
            {
                PCB.QueueLevel = 0;
                PCB.PreemptedTimeSlices = 0;
                PCB.TimeSlicesUsed = 0;
                return;
            }

            var minimumQueueLevel = 0;
            var maximumQueueLevel = 2;
            double successRate = 1.0 - ((double)PCB.PreemptedTimeSlices / PCB.TimeSlicesUsed);
            switch (successRate) 
            {
                case 1:
                    PCB.QueueLevel = Math.Max(PCB.QueueLevel - 1, minimumQueueLevel);
                    break;
                case < .8:
                    PCB.QueueLevel = Math.Min(PCB.QueueLevel + 1, maximumQueueLevel);
                    break;
                default:
                    break;
            }
            var logInfo = LogCatalog.PCBQueueLevelAdjusted(PCB, successRate);
            kernel.Request(new DiagnosticsRequest.Log(LogInfo: logInfo));
            PCB.PreemptedTimeSlices = 0;
            PCB.TimeSlicesUsed = 0;            
        }
    }
}
