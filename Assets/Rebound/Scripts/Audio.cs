using System;
using UnityEngine;

namespace Rebound
{
    /// <summary>Plays the baked music and sound-effect clips loaded from Resources.</summary>
    public static class Audio
    {
        static AudioSource _music;
        static AudioSource[] _sfxPool;
        static int _sfxIndex;
        static AudioClip _menuMusic, _gameMusic;
        static AudioClip _bounce, _perfect, _orb, _death, _complete, _click, _pulse, _whoosh;
        static bool _paused;

        public static void Init()
        {
            if (_music != null) return;

            // All audio sources are baked into the scene.
            var host = GameObject.Find("Audio");
            var sources = host != null ? host.GetComponents<AudioSource>() : new AudioSource[0];
            if (sources.Length > 0)
            {
                _music = sources[0];
                _music.loop = true;
                _music.playOnAwake = false;
                _music.spatialBlend = 0f;
                _sfxPool = new AudioSource[Mathf.Min(8, sources.Length - 1)];
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    _sfxPool[i] = sources[i + 1];
                    _sfxPool[i].playOnAwake = false;
                    _sfxPool[i].spatialBlend = 0f;
                }
            }
            else Debug.LogError("RE:BOUND · Missing baked Audio object in scene.");

            _menuMusic = Resources.Load<AudioClip>("ReboundAudio/menu_music");
            _gameMusic = Resources.Load<AudioClip>("ReboundAudio/game_music");
            _bounce = Resources.Load<AudioClip>("ReboundAudio/bounce");
            _perfect = Resources.Load<AudioClip>("ReboundAudio/perfect");
            _orb = Resources.Load<AudioClip>("ReboundAudio/orb");
            _death = Resources.Load<AudioClip>("ReboundAudio/death");
            _complete = Resources.Load<AudioClip>("ReboundAudio/complete");
            _click = Resources.Load<AudioClip>("ReboundAudio/click");
            _pulse = Resources.Load<AudioClip>("ReboundAudio/pulse");
            _whoosh = Resources.Load<AudioClip>("ReboundAudio/whoosh");

            ApplyVolumes();
        }

        public static void ApplyVolumes()
        {
            AudioListener.volume = Mathf.Clamp01(Save.MasterVolume);
            if (_music != null)
            {
                _music.volume = Mathf.Clamp01(Save.MusicVolume) * (_paused ? 0.3f : 1f);
            }
            if (_sfxPool != null)
            {
                foreach (var s in _sfxPool)
                    if (s != null) s.volume = Mathf.Clamp01(Save.SfxVolume);
            }
        }

        public static void PlayMenuMusic()
        {
            if (_music == null) { Init(); if (_music == null) return; }
            if (_music.clip != _menuMusic)
            {
                _music.clip = _menuMusic;
                _music.Play();
            }
            else if (!_music.isPlaying) _music.Play();
        }

        public static void PlayGameMusic()
        {
            if (_music == null) { Init(); if (_music == null) return; }
            if (_music.clip != _gameMusic)
            {
                _music.clip = _gameMusic;
                _music.Play();
            }
            else if (!_music.isPlaying) _music.Play();
        }

        public static void SetPaused(bool paused)
        {
            _paused = paused;
            ApplyVolumes();
        }

        public static void Bounce(float pitch = 1f) { Play(_bounce, 0.85f, pitch); }
        public static void Perfect() { Play(_perfect, 1f, 1f); }
        public static void Orb() { Play(_orb, 0.8f, UnityEngine.Random.Range(0.96f, 1.06f)); }
        public static void Death() { Play(_death, 1f, 1f); }
        public static void Complete() { Play(_complete, 1f, 1f); }
        public static void Click() { Play(_click, 0.55f, UnityEngine.Random.Range(0.96f, 1.05f)); }
        public static void Pulse() { Play(_pulse, 0.85f, 1f); }
        public static void Whoosh() { Play(_whoosh, 0.7f, UnityEngine.Random.Range(0.9f, 1.1f)); }

        static void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0) return;
            var src = _sfxPool[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Length;
            if (src == null) return;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }
    }
}
