namespace VM
{
    public class KernelFacade(Kernel kernel)
    {
        private readonly Kernel kernel = kernel;

        public void LS() => Kernel.LS();
        public void DebugDump() => kernel.Request(new DiagnosticsRequest.DebugDump());
        public void Reboot() => kernel.Reboot();
        public void SetSchedulingAlgorithm(ISchedulingAlgorithm algorithm) => kernel.Request(new SchedulerRequest.SetSchedulingAlgorithm(Algorithm: algorithm));
        public void ScheduleDetails() => kernel.Request(new SchedulerRequest.ScheduleDetails());
        public void PrintGanttChart() => kernel.Request(new DiagnosticsRequest.PrintGanttChart());
        public void ClearGanttRecords() => kernel.Request(new DiagnosticsRequest.ClearGanttRecords());
        public void PrintSchedulingStats() => kernel.Request(new DiagnosticsRequest.PrintSchedulingStats());
        public void ClearSchedulingRecords() => kernel.Request(new DiagnosticsRequest.ClearSchedulingRecords());
        public void EnableVerboseFlag(VerboseFlags flag) => kernel.Request(new DiagnosticsRequest.EnableVerboseFlag(Flag: flag));
        public void DisableVerboseFlag(VerboseFlags flag) => kernel.Request(new DiagnosticsRequest.DisableVerboseFlag(Flag: flag));
        public void SetVerboseLevel(VerboseLevel level) => kernel.Request(new DiagnosticsRequest.SetVerboseLevel(Level: level));
        public void DisplayVerboseSettings() => kernel.Request(new DiagnosticsRequest.DisplayVerboseSettings());
        public void SubmitPrograms(List<(string path, int arrival)> programs) => kernel.Request(new LoaderRequest.SubmitPrograms(Programs: programs));
        public void ErrorDump() => kernel.Request(new DiagnosticsRequest.ErrorDump(PCB: PCB.Null));
        public void IPCDump() => kernel.Request(new DiagnosticsRequest.IPCDump());
        public void Halt() => kernel.Halt();
        public void Kill(int PID) => kernel.Kill(PID);
    }
}