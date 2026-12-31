using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace com.Modules.SoundModule
{
    [Serializable]
    public class SoundAudioPool
    {
        private List<AudioSource> _pool;

        /// <summary>Every pooled source, busy or not (a busy one has an active GameObject).</summary>
        public IReadOnlyList<AudioSource> Sources => _pool;

        public virtual void FillPool(int poolSize, Transform parent)
        {
            if (_pool == null)
                _pool = new List<AudioSource>();

            if (poolSize <= 0 || _pool.Count >= poolSize)
                return;

            foreach (AudioSource s in _pool)
                UnityEngine.Object.Destroy(s.gameObject);
            _pool.Clear();

            for (int i = 0; i < poolSize; i++)
                AddToPool(i, parent, false);
        }

        public virtual AudioSource GetAvailable(bool canExpand, Transform parent)
        {
            foreach (AudioSource source in _pool)
            {
                if (!source.gameObject.activeInHierarchy)
                {
                    source.gameObject.SetActive(true);
                    return source;
                }
            }

            if (canExpand)
                return AddToPool(_pool.Count, parent, true);

            return null;
        }

        public virtual bool FreeSound(AudioSource source)
        {
            foreach (AudioSource pooled in _pool)
            {
                if (pooled == source)
                {
                    source.Stop();
                    source.clip = null;
                    source.gameObject.SetActive(false);
                    return true;
                }
            }
            return false;
        }

        public virtual IEnumerator AutoRecycle(float duration, AudioSource source, AudioClip clip, Action onRecycled)
        {
            // wait until clip actually starts (handles scheduling delay)
            if (clip != null)
            {
                while (source.time == 0f && source.isPlaying)
                    yield return null;
            }

            yield return new WaitForSecondsRealtime(duration);

            // guard: source was already recycled or reassigned
            if (clip != null && source.clip != clip)
                yield break;

            source.Stop();
            source.clip = null;
            source.gameObject.SetActive(false);
            onRecycled?.Invoke();
        }

        private AudioSource AddToPool(int index, Transform parent, bool active)
        {
            var go = new GameObject("SoundPool_" + index);
            go.transform.SetParent(parent);
            go.SetActive(active);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            _pool.Add(source);
            return source;
        }
    }
}
