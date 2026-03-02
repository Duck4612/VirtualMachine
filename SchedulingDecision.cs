
namespace VM
{
	public record SchedulingDecision
	{
		public PCB PCB;
		public int TimeUntilPremption;

		public SchedulingDecision(PCB PCB, int timeUntilPremption = -1)
		{
			this.PCB = PCB;
			this.TimeUntilPremption = timeUntilPremption;
        }

        public static SchedulingDecision[] Array(int size)
        {
            var array = new SchedulingDecision[size];
            for (int i = 0; i < size; i++)
            {
                array[i] = new SchedulingDecision(PCB.Null, -1);
            }
            return array;
        }
    }
}
