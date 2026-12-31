using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.Modules.SoundModule
{
    public interface IPlaylist
    {
        int Count { get; }

        /// <summary>Добавить клип без привязки к сцене — он живёт до конца сессии.</summary>
        void Add(AudioClip clip);

        /// <summary>
        /// Добавить клип от имени сцены. Такой клип уходит из плейлиста вместе с выгрузкой
        /// сцены и перекрывает одноимённые клипы, зарегистрированные раньше.
        /// </summary>
        void Add(AudioClip clip, Scene owner);

        /// <summary>Убрать клип целиком (все его регистрации, от кого бы они ни пришли).</summary>
        bool Remove(AudioClip clip);

        /// <summary>Убрать регистрацию клипа, сделанную конкретной сценой.</summary>
        bool Remove(AudioClip clip, Scene owner);

        /// <summary>Убрать все клипы, зарегистрированные сценой. Возвращает сколько убрано.</summary>
        int RemoveScene(Scene owner);

        bool Contains(AudioClip clip);

        /// <summary>
        /// Точное совпадение имени. Из нескольких одноимённых клипов возвращается тот, что
        /// зарегистрирован последним, — то есть клип самой свежей загруженной сцены.
        /// </summary>
        AudioClip FindByName(string clipName);

        AudioClip FindClosestByName(string clipName);
    }
}
