using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SantaSeeker
{
    public class MusicManager : MonoBehaviour
    {
        private const string LIBRARY_ROSOURCE_NAME = "MusicLibrary";
        private const string VOLUME_KEY = "SantaSeeker.MusicVolume";

        private static MusicManager _instance;

        private MusicLibrary _library;
        private AudioSource _current;
        private AudioSource _other;
        private float _trackVolume = 1f;

        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(VOLUME_KEY, 1f); }
            set
            {
                PlayerPrefs.SetFloat(VOLUME_KEY, Mathf.Clamp01(value));
                if (_instance != null) _instance.ApplyVolume();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;

            MusicLibrary library = Resources.Load<MusicLibrary>(LIBRARY_ROSOURCE_NAME);
            if (library == null)
            {
                Debug.LogWarning("MusicManager: no MusicLibrary in a Resources folder, so there is no music. Run 'Setup Audio' on an AudioSetup component.");
                return;
            }

            var go = new GameObject("MusicManager");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MusicManager>();
            _instance.Init(library);
        }

        private void Init(MusicLibrary library)
        {
            _library = library;
            _current = CreateSource("MusicA");
            _other = CreateSource("MusicB");

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private AudioSource CreateSource(string sourceName)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);

            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f; // plain 2D music
            source.volume = 0f;
            return source;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_library.TryGetTrack(scene.name, out MusicLibrary.Track track)) return;

            PlayTrack(track);
        }

        private void PlayTrack(MusicLibrary.Track track)
        {
            _trackVolume = track.Volume;

            if (_current.isPlaying && _current.clip == track.Clip)
            {
                _current.DOKill();
                _current.DOFade(_trackVolume * MusicVolume, _library.FadeInSeconds).SetUpdate(true);
                return;
            }

            AudioSource outgoing = _current;
            AudioSource incoming = _other;
            outgoing.DOKill();
            incoming.DOKill();

            incoming.clip = track.Clip;
            incoming.volume = 0f;
            incoming.Play();
            incoming.DOFade(_trackVolume * MusicVolume, _library.FadeInSeconds).SetUpdate(true);

            if (outgoing.isPlaying)
            {
                outgoing.DOFade(0f, _library.FadeOutSeconds)
                    .SetUpdate(true)
                    .OnComplete(() => outgoing.Stop());
            }

            _current = incoming;
            _other = outgoing;
        }

        private void ApplyVolume()
        {
            _current.DOKill();
            _current.volume = _trackVolume * MusicVolume;
        }
    }
}
