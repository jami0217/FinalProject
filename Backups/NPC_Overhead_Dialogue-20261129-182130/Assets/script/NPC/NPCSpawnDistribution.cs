using System;

namespace FinalProject.Gym.NPC
{
    public static class NPCSpawnDistribution
    {
        public static int[] Counts(int total, int left = 0, int center = 0, int right = 0)
        {
            int[] counts = { Math.Max(0, Math.Min(30, left)), Math.Max(0, Math.Min(30, center)), Math.Max(0, Math.Min(30, right)) };
            if (counts[0] + counts[1] + counts[2] == 0)
            {
                for (int i = 0; i < Math.Max(0, Math.Min(30, total)); i++) counts[i % 3]++;
            }
            else
            {
                int remaining = 30;
                for (int i = 0; i < 3; i++) { counts[i] = Math.Min(counts[i], remaining); remaining -= counts[i]; }
            }
            return counts;
        }

        public static int Region(float x, float minimum, float width)
        {
            if (width <= 0f || float.IsNaN(x)) return 1;
            return Math.Max(0, Math.Min(2, (int)Math.Floor((x - minimum) * 3f / width)));
        }
    }
}
