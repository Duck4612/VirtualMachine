namespace VM
{
    public class KernelFacade(Kernel kernel)
    {
        private Kernel kernel = kernel;

        public void LS() => Kernel.LS();
        public void DebugDump() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.DebugDump));
        public void Reboot() => kernel.Reboot();
        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm) => kernel.Request(new SchedulerRequest(Operation: SchedulerOperation.SetSchedulingAlgorithm, Algorithm: algorithm));
        public void ScheduleDetails() => kernel.Request(new SchedulerRequest(Operation: SchedulerOperation.ScheduleDetails));
        public void PrintGanttChart() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.PrintGanttChart));
        public void ClearGanttRecords() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.ClearGanttRecords));
        public void PrintSchedulingStats() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.PrintSchedulingStats));
        public void ClearSchedulingRecords() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.ClearSchedulingRecords));
        public void EnableVerboseFlag(VerboseFlags flag) => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.EnableVerboseFlag, Flag: flag));
        public void DisableVerboseFlag(VerboseFlags flag) => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.DisableVerboseFlag, Flag: flag));
        public void SetVerboseLevel(VerboseLevel level) => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.SetVerboseLevel, Level: level));
        public void DisplayVerboseSettings() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.DisplayVerboseSettings));
        public void SubmitPrograms(List<(string path, int arrival)> programs) => kernel.Request(new LoaderRequest(Operation: LoaderOperation.SubmitPrograms, Programs: programs));
        public void ErrorDump() => kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.ErrorDump, PCB: PCB.Null));
    }
}