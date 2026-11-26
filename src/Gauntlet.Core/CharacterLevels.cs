using System;

namespace Gauntlet.Core
{
    public static class CharacterLevels
    {
        private const int LateGrowthStartsAfter = 11;
        private const int LateGrowth = 5;

        public static long Threshold(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            // Add the sum of the extra costs for advances already completed.
            long steps = Math.Max(0, level - 1 - LateGrowthStartsAfter);
            return checked(5L * level * (level - 1) + LateGrowth * (steps * (steps + 1) / 2 * (2 * steps + 1) / 3));
        }
        public static long CostToNext(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            long steps = Math.Max(0, level - LateGrowthStartsAfter);
            return checked(10L * level + LateGrowth * steps * steps);
        }
        public static int ForExperience(int experience)
        {
            if (experience < 0) throw new ArgumentOutOfRangeException(nameof(experience));
            int low = 1, high = 2;
            while (Threshold(high) <= experience) high *= 2;
            while (high - low > 1)
            {
                int middle = low + (high - low) / 2;
                if (Threshold(middle) <= experience) low = middle;
                else high = middle;
            }
            return low;
        }
    }
}
