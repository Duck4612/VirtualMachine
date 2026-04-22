namespace VM
{
    public class DiagnosticsConfig
    {
        public VerboseLevel Level { get; set; }
        public VerboseFlags Flags { get; set; }

        public bool ShouldLog(LogInfo info)
        {
            return (Flags & info.Flag) != 0 && info.Level <= Level;
        }

        public void EnableFlag(VerboseFlags flag)
        {
            Flags |= flag;
        }

        public void DisableFlag(VerboseFlags flag)
        {
            if (flag == VerboseFlags.All)
            {
                Flags = VerboseFlags.None;
                return;
            }

            if (Flags == VerboseFlags.All)
            {
                Flags = VerboseFlags.Scheduler | VerboseFlags.Process | VerboseFlags.Memory | VerboseFlags.Trap
                                                      | VerboseFlags.CPU | VerboseFlags.Queue | VerboseFlags.Error;
            }

            Flags &= ~flag;
        }

        public DiagnosticsConfig(VerboseLevel level = VerboseLevel.Info, VerboseFlags flag = VerboseFlags.Process) 
        {
            Level = level;
            Flags = flag;
        }

        public override string ToString()
        {
            string str = $"\n=== Verbose Settings ===" +
                         $"\nLevel : {Level}" +
                         $"\nFlags : {Flags}\n";

            return str;
        }
    }
}