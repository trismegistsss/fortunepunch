using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Characters
{
    // Main передаёт выбранного героя; при прямом запуске Battle остаётся фон сцены.
    [RequireComponent(typeof(Image))]
    public sealed class CharacterArenaBackground : MonoBehaviour
    {
        private static CharacterConfig _selected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSelection() => _selected = null;

        public static void Select(CharacterConfig character) => _selected = character;

        private void OnEnable()
        {
            if (_selected != null && _selected.battleBackground != null)
                GetComponent<Image>().sprite = _selected.battleBackground;
        }
    }
}
