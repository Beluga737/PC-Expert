using System.Collections.Generic;
using UnityEngine;

namespace PCExpert
{
    public enum Sfx
    {
        Hover, Click, Select, Toggle, Nav, Open, Back, Maximize, Minimize, Close,
        Drop, Impact, Confirm, ConfirmSoft, BootReady, Fanfare, Error, ErrorLong, Bong,
        PowerOn, PowerOff, BootBeep, TestStart, Tick
    }

    /// <summary>2D sound effects, UI hover/click feedback and the powered-on PC / stress-test loops.
    /// Clips are CC0 assets from Kenney packs stored in Resources/Audio.</summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance;

        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private AudioSource[] _pool;
        private int _poolIndex;
        private AudioSource _fanLoop, _testLoop;
        private float _fanVol, _fanTarget, _testVol, _testTarget;
        private float _nextHoverTime;

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioDirector");
            go.AddComponent<AudioDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            LoadClips();

            _pool = new AudioSource[6];
            for (int i = 0; i < _pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0f;
                s.volume = 1f;
                s.ignoreListenerPause = true;
                _pool[i] = s;
            }

            _fanLoop = MakeLoop("fan_loop");
            _testLoop = MakeLoop("test_loop");
        }

        private AudioSource MakeLoop(string clipName)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.ignoreListenerPause = true;
            s.clip = Resources.Load<AudioClip>("Audio/" + clipName);
            return s;
        }

        private void LoadClips()
        {
            _clips.Clear();
            Add(Sfx.Hover, "hover");
            Add(Sfx.Click, "click");
            Add(Sfx.Select, "select");
            Add(Sfx.Toggle, "toggle");
            Add(Sfx.Nav, "nav");
            Add(Sfx.Open, "open");
            Add(Sfx.Back, "back");
            Add(Sfx.Maximize, "maximize");
            Add(Sfx.Minimize, "minimize");
            Add(Sfx.Close, "close");
            Add(Sfx.Drop, "drop");
            Add(Sfx.Impact, "impact");
            Add(Sfx.Confirm, "confirm");
            Add(Sfx.ConfirmSoft, "confirm_soft");
            Add(Sfx.BootReady, "boot_ready");
            Add(Sfx.Fanfare, "fanfare");
            Add(Sfx.Error, "error");
            Add(Sfx.ErrorLong, "error_long");
            Add(Sfx.Bong, "bong");
            Add(Sfx.PowerOn, "power_on");
            Add(Sfx.PowerOff, "power_off");
            Add(Sfx.BootBeep, "boot_beep");
            Add(Sfx.TestStart, "test_start");
            Add(Sfx.Tick, "tick");
        }

        private void Add(Sfx sfx, string clipName)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + clipName);
            if (clip != null) _clips[sfx] = clip;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _fanVol = Mathf.MoveTowards(_fanVol, _fanTarget, dt * 0.45f);
            if (_fanLoop != null)
            {
                _fanLoop.volume = _fanVol;
                if (_fanTarget <= 0f && _fanVol <= 0.0001f && _fanLoop.isPlaying) _fanLoop.Stop();
            }
            _testVol = Mathf.MoveTowards(_testVol, _testTarget, dt * 0.6f);
            if (_testLoop != null)
            {
                _testLoop.volume = _testVol;
                if (_testTarget <= 0f && _testVol <= 0.0001f && _testLoop.isPlaying) _testLoop.Stop();
            }
        }

        private void PlayInternal(Sfx sfx, float volume, float pitch)
        {
            AudioClip clip;
            if (!_clips.TryGetValue(sfx, out clip) || clip == null) return;
            var src = _pool[_poolIndex];
            _poolIndex = (_poolIndex + 1) % _pool.Length;
            src.Stop();
            src.pitch = pitch;
            src.volume = 1f;
            src.PlayOneShot(clip, Mathf.Clamp(volume, 0f, 1.5f));
        }

        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            Ensure();
            if (Instance != null) Instance.PlayInternal(sfx, volume, pitch);
        }

        public static void PlayHover()
        {
            Ensure();
            if (Instance == null) return;
            if (Time.unscaledTime < Instance._nextHoverTime) return;
            Instance._nextHoverTime = Time.unscaledTime + 0.055f;
            Instance.PlayInternal(Sfx.Hover, 0.3f, 1f);
        }

        public static void StartFan()
        {
            Ensure();
            if (Instance == null || Instance._fanLoop == null || Instance._fanLoop.clip == null) return;
            if (!Instance._fanLoop.isPlaying) Instance._fanLoop.Play();
            Instance._fanTarget = 0.085f;
        }

        public static void StopFan()
        {
            if (Instance != null) Instance._fanTarget = 0f;
        }

        public static void StartTestLoop()
        {
            Ensure();
            if (Instance == null || Instance._testLoop == null || Instance._testLoop.clip == null) return;
            if (!Instance._testLoop.isPlaying) Instance._testLoop.Play();
            Instance._testTarget = 0.16f;
        }

        public static void StopTestLoop()
        {
            if (Instance != null) Instance._testTarget = 0f;
        }
    }
}
