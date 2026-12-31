using System.Collections.Generic;
using UnityEngine;

namespace com.Modules.SoundModule
{
    /// <summary>
    /// Набор клипов, общих для всей игры: музыка и звуки, которые нужны не одной сцене, а
    /// везде — щелчки интерфейса, универсальные удары, сквозная тема.
    ///
    /// Банк кладётся в поле <c>Shared Banks</c> сценового <see cref="Controllers.SoundController"/>
    /// (можно в нескольких сценах сразу — повторная регистрация ничего не дублирует). Его клипы
    /// попадают в плейлист **без владельца**: они не уходят при выгрузке сцены и живут до конца
    /// сессии, в отличие от списков Sfx Clips / Music Clips того же контроллера.
    ///
    /// Приоритет при поиске по имени ниже, чем у клипов загруженной сцены: если сцена принесла
    /// свой клип с тем же именем, играть будет он, а банк остаётся запасным вариантом.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundBank", menuName = "Sound Module/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Header("Music")]
        [Tooltip("Музыка, доступная на всех сценах.")]
        [SerializeField] private List<AudioClip> _musicClips = new List<AudioClip>();

        [Header("SFX")]
        [Tooltip("Звуки, доступные на всех сценах (интерфейс, общие эффекты).")]
        [SerializeField] private List<AudioClip> _sfxClips = new List<AudioClip>();

        public IReadOnlyList<AudioClip> MusicClips => _musicClips;
        public IReadOnlyList<AudioClip> SfxClips => _sfxClips;

#if UNITY_EDITOR
        /// <summary>
        /// Клипы ищутся по имени, поэтому два одноимённых клипа в одном банке — это гарантированно
        /// недостижимый звук: до второго поиск не дойдёт никогда. Говорим об этом сразу в редакторе.
        /// </summary>
        private void OnValidate()
        {
            WarnOnDuplicateNames(_musicClips, nameof(MusicClips));
            WarnOnDuplicateNames(_sfxClips, nameof(SfxClips));
        }

        private void WarnOnDuplicateNames(List<AudioClip> clips, string listName)
        {
            if (clips == null || clips.Count < 2) return;

            var seen = new HashSet<string>();
            foreach (var clip in clips)
            {
                if (clip == null) continue;

                if (!seen.Add(clip.name))
                    Debug.LogWarning(
                        $"[SoundBank] '{name}': в списке {listName} два клипа с именем '{clip.name}' — "
                        + "до второго поиск по имени не дойдёт.", this);
            }
        }
#endif
    }
}
