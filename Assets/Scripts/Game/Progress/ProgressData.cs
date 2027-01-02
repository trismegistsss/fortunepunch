using System;
using System.Collections.Generic;

namespace com.FortunePunch.Progress
{
    [Serializable]
    public sealed class TaskState
    {
        public string key;      // period:type:need - строка Challenges.csv
        public int progress;
        public bool claimed;
    }

    // Сохранение этапа наград: задания, бонус за вход, показанный уровень.
    [Serializable]
    public sealed class ProgressData
    {
        public int seenLevel = 1;       // до какого уровня игрока уже поздравили

        public string bonusDate;        // день последнего бонуса за вход (UTC)
        public int bonusDay;            // сколько дней цикла получено: 1..7

        public string dailyDate;
        public List<TaskState> daily = new();
        public int rerolls;
        public bool dailyRewardClaimed;

        public string weekDate;         // понедельник недели
        public List<TaskState> weekly = new();
        public bool weeklyRewardClaimed;

        public int winStreak;
        public List<string> weekHeroes = new();
    }
}
