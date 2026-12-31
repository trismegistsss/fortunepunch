using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.Modules.SoundModule
{
    /// <summary>
    /// Плейлист клипов с привязкой к сцене-владельцу.
    ///
    /// Плейлист один на всю игру, а сцены грузятся аддитивно и накладываются друг на друга
    /// (уровень + комната, а на переходах ещё и Preloader). Поэтому у разных сцен спокойно
    /// могут быть свои клипы под одним и тем же именем — например своя "name_2" на каждом
    /// уровне. Правила разрешения имени:
    ///
    /// 1. Поиск идёт от самой свежей регистрации к самой старой, значит клип только что
    ///    загруженной сцены перекрывает одноимённый клип предыдущей.
    /// 2. Клипы сцены уходят из плейлиста вместе с ней — и по OnDisable своего
    ///    SoundController, и по sceneUnloaded в SoundManager (страховка на случай, если
    ///    контроллер уже был выключен или уничтожен раньше сцены).
    ///
    /// Одна и та же AudioClip может быть зарегистрирована несколькими сценами: записи
    /// раздельные, и выгрузка одной сцены не забирает клип у другой, которая ещё жива.
    ///
    /// Записи без владельца (общие банки <see cref="SoundBank"/>, Load Once, регистрация из
    /// кода) образуют нижний слой: их смотрят только если ни одна загруженная сцена не принесла
    /// клип с таким именем. Поэтому общий банк — это запасной вариант, а не то, что перебивает
    /// звук сцены, в каком бы порядке они ни зарегистрировались.
    /// </summary>
    public class PlayList : IPlaylist
    {
        private readonly struct Entry
        {
            public readonly AudioClip Clip;
            public readonly Scene Owner;

            /// <summary>Клип пришёл от сцены (а не из кода) — значит уйдёт вместе с ней.</summary>
            public bool SceneScoped => Owner.IsValid();

            public Entry(AudioClip clip, Scene owner)
            {
                Clip = clip;
                Owner = owner;
            }

            public bool Matches(AudioClip clip, Scene owner) =>
                Clip == clip && Owner == owner;
        }

        // Порядок = порядок регистрации. Хвост списка — самое свежее.
        private readonly List<Entry> _entries = new List<Entry>();

        public int Count => _entries.Count;

        public PlayList() { }

        public PlayList(IEnumerable<AudioClip> clips)
        {
            if (clips == null) throw new System.ArgumentNullException(nameof(clips));

            foreach (AudioClip clip in clips)
                Add(clip);
        }

        public void Add(AudioClip clip) => Add(clip, default);

        public void Add(AudioClip clip, Scene owner)
        {
            if (clip == null) return;

            // Повторная регистрация той же парой (клип, сцена) не плодит запись, а обновляет
            // её свежесть: перезаход в комнату должен снова выигрывать разрешение имени.
            RemoveEntry(clip, owner);

            _entries.Add(new Entry(clip, owner));
        }

        public bool Remove(AudioClip clip)
        {
            if (clip == null) return false;

            int removed = _entries.RemoveAll(e => e.Clip == clip);
            return removed > 0;
        }

        public bool Remove(AudioClip clip, Scene owner)
        {
            if (clip == null) return false;
            return RemoveEntry(clip, owner);
        }

        public int RemoveScene(Scene owner)
        {
            if (!owner.IsValid()) return 0;
            return _entries.RemoveAll(e => e.SceneScoped && e.Owner == owner);
        }

        public bool Contains(AudioClip clip)
        {
            if (clip == null) return false;

            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Clip == clip) return true;

            return false;
        }

        public AudioClip FindByName(string clipName)
        {
            if (clipName == null)
            {
                Debug.LogError("[PlayList] Clip name must not be null.");
                return null;
            }

            // Сначала клипы сцен, и только потом общие (SoundBank, Load Once, регистрация из
            // кода): звук загруженной сцены всегда перекрывает одноимённый общий.
            return FindExact(clipName, sceneScoped: true)
                   ?? FindExact(clipName, sceneScoped: false);
        }

        public AudioClip FindClosestByName(string clipName)
        {
            if (clipName == null) return null;

            return FindClosest(clipName, sceneScoped: true)
                   ?? FindClosest(clipName, sceneScoped: false);
        }

        /// <summary>Точное совпадение среди записей одного слоя, с конца — свежие первыми.</summary>
        private AudioClip FindExact(string clipName, bool sceneScoped)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].SceneScoped != sceneScoped) continue;

                AudioClip clip = _entries[i].Clip;
                if (clip != null && clip.name == clipName)
                    return clip;
            }

            return null;
        }

        private AudioClip FindClosest(string clipName, bool sceneScoped)
        {
            AudioClip best = null;
            int bestDistance = int.MaxValue;

            // Тоже с конца: при равном расстоянии выигрывает клип свежей сцены.
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].SceneScoped != sceneScoped) continue;

                AudioClip clip = _entries[i].Clip;
                if (clip == null) continue;

                int distance = LevenshteinDistance(clip.name, clipName);
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                best = clip;
            }

            return best;
        }

        private bool RemoveEntry(AudioClip clip, Scene owner)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (!_entries[i].Matches(clip, owner)) continue;

                _entries.RemoveAt(i);
                return true;
            }

            return false;
        }

        private static int LevenshteinDistance(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Mathf.Min(
                        d[i - 1, j] + 1,
                        d[i, j - 1] + 1,
                        d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }
    }
}
