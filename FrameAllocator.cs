namespace VM
{
    public class FrameAllocator
    {
        private readonly Stack<int> freeFrames = new();

        public FrameAllocator(int memorySize)
        {
            int frameCount = memorySize / MMU.PageSize;

            for (int i = frameCount - 1; i >= 0; i--)
                freeFrames.Push(i);
        }

        public int Allocate()
        {
            return freeFrames.Count > 0 ? freeFrames.Pop() : -1;
        }

        public int[] Allocate(int pagesToAllocate)
        {
            if (freeFrames.Count < pagesToAllocate)
                return [];

            int[] frames = new int[pagesToAllocate];
            for (int i = 0; i < pagesToAllocate; i++)
            {
                frames[i] = freeFrames.Pop();
            }
            return frames;
        }

        public void Free(int frame)
        {
            freeFrames.Push(frame);
        }
    }
}