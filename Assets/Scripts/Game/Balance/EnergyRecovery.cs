using System;

namespace com.FortunePunch.Balance
{
    public static class EnergyRecovery
    {
        // Начисляет целые единицы за прошедшее время и сдвигает отметку ровно на начисленное,
        // поэтому остаток секунд не теряется и повторный вызов ничего не начисляет дважды.
        public static void Apply(ref int energy, ref long stampTicks, int max, int secondsPerUnit, DateTime utcNow)
        {
            if (energy >= max || stampTicks <= 0 || utcNow.Ticks < stampTicks)
            {
                // полный запас или часы переведены назад: отсчёт начинается заново
                stampTicks = utcNow.Ticks;
                return;
            }

            var unitTicks = TimeSpan.TicksPerSecond * secondsPerUnit;
            var units = (utcNow.Ticks - stampTicks) / unitTicks;
            if (units <= 0) return;

            if (units >= max - energy)
            {
                energy = max;
                stampTicks = utcNow.Ticks;
            }
            else
            {
                energy += (int)units;
                stampTicks += units * unitTicks;
            }
        }
    }
}
