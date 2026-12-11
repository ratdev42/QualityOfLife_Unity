using System.Collections.Generic;
using UnityEngine;

namespace RD42.Audio
{
    /// <summary>Hands out and takes back pooled voices. Stealing decisions belong to the registry.</summary>
    public sealed class AudioSourcePool
    {
        private readonly Transform parent;
        private readonly Stack<Voice> free = new();
        private int nextId = MusicChannel.VoiceId + 1;

        public AudioSourcePool(Transform parent, int poolSize, int maxVoices)
        {
            this.parent = parent;
            MaxVoices = Mathf.Max(1, maxVoices);

            int prewarm = Mathf.Clamp(poolSize, 0, MaxVoices);
            for (int i = 0; i < prewarm; i++) free.Push(Create());
        }

        public int TotalCount { get; private set; }

        public int FreeCount => free.Count;

        public int MaxVoices { get; }

        /// <summary>A free voice, or a new one while under MaxVoices; null when the pool is exhausted.</summary>
        internal Voice TryTake()
        {
            Voice voice;
            if (free.Count > 0) voice = free.Pop();
            else if (TotalCount < MaxVoices) voice = Create();
            else return null;

            voice.InUse = true;
            return voice;
        }

        internal void Return(Voice voice)
        {
            if (voice.Source != null) // may already be destroyed during scene unload or quit
            {
                voice.Source.Stop();
                voice.Source.clip = null;
            }
            voice.Track = null;
            voice.Tags = AudioTag.None;
            voice.Follow = null;
            voice.HasFollow = false;
            voice.Paused = false;
            voice.UserVolume = 1f;
            voice.Fade = null;
            voice.StopWhenFadeEnds = false;
            voice.Generation++;
            voice.InUse = false;
            free.Push(voice);
        }

        private Voice Create()
        {
            int id = nextId++;
            GameObject go = new($"Voice_{id:00}");
            go.transform.SetParent(parent, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            TotalCount++;
            return new Voice(id, source);
        }
    }
}
