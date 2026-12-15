using System;
using UnityEngine;

namespace SantaSeeker
{
    public class MusicLibrary : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            [SerializeField] private string _sceneName;
            [SerializeField] private AudioClip _clip;
            [Range(0f, 1f)]
            [SerializeField] private float _volume = 0.6f;

            public string SceneName { get { return _sceneName; } }
            public AudioClip Clip { get { return _clip; } }
            public float Volume { get { return _volume; } }
        }

        [Header("Crossfade")]
        [SerializeField] private float _fadeOutSeconds = 0.8f;
        [SerializeField] private float _fadeInSeconds = 1.5f;

        [Header("Tracks")]
        [SerializeField] private Track[] _tracks = new Track[0];

        public float FadeOutSeconds { get { return _fadeOutSeconds; } }
        public float FadeInSeconds { get { return _fadeInSeconds; } }

        public bool TryGetTrack(string sceneName, out Track track)
        {
            foreach (Track candidate in _tracks)
            {
                if (candidate != null && candidate.SceneName == sceneName && candidate.Clip != null)
                {
                    track = candidate;
                    return true;
                }
            }

            track = null;
            return false;
        }
    }
}
