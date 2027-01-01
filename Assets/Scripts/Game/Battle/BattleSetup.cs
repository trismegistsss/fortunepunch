using com.FortunePunch.Characters;
using UnityEngine;

namespace com.FortunePunch.Battle
{
    // Соперник, выбранный в окне поиска, переезжает в сцену боя. Пусто - сцену Battle запустили напрямую.
    public static class BattleSetup
    {
        public static bool HasOpponent => Opponent != null;
        public static CharacterConfig Opponent { get; private set; }
        public static string OpponentName { get; private set; }
        public static int OpponentCups { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Opponent = null;

        public static void Set(CharacterConfig opponent, string name, int cups)
        {
            Opponent = opponent;
            OpponentName = name;
            OpponentCups = cups;
        }
    }
}
