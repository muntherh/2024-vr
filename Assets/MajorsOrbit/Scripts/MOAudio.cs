using UnityEngine;

namespace CIS.MajorsOrbit
{
    public enum MOAmbience { None, Space, Lab, Wind, Maze }

    /// <summary>Synthesized sound: short interface cues and two quiet ambience loops. No audio files, so nothing can be missing.</summary>
    public class MOAudio : MonoBehaviour
    {
        AudioSource _src, _amb, _music;
        AudioClip _good, _bad, _click, _whoosh, _win, _tick, _space, _lab, _wind, _power;
        AudioClip _zap, _hit, _shield, _down, _hurt, _unlock, _pickup, _telegraph, _pad, _maze;
        readonly AudioSource[] _spatial = new AudioSource[6];
        int _nextSpatial;
        const float AmbienceBase = 0.22f, MusicBase = 0.16f;
        MOAmbience _current = MOAmbience.None;
        bool _muted;

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _amb = gameObject.AddComponent<AudioSource>();
            _amb.playOnAwake = false;
            _amb.spatialBlend = 0f;
            _amb.loop = true;
            _amb.volume = AmbienceBase;
            _good = Tone("good", new[] { 660f, 990f }, 0.18f, 0.3f);
            _bad = Tone("bad", new[] { 220f, 160f }, 0.25f, 0.28f, true);
            _click = Tone("click", new[] { 1200f }, 0.05f, 0.2f);
            _whoosh = Noise("whoosh", 0.9f);
            _win = Tone("win", new[] { 523f, 659f, 784f, 1047f }, 0.6f, 0.3f);
            _tick = Tone("tick", new[] { 880f }, 0.04f, 0.1f);
            _space = Drone("space", new[] { 55f, 82.5f, 110.3333f, 165f }, new[] { 0.5f, 0.35f, 0.22f, 0.08f }, 0f);
            _lab = Drone("lab", new[] { 100f, 200f, 50f }, new[] { 0.12f, 0.05f, 0.1f }, 0.5f);
            _power = Sweep("power", 55f, 220f, 1.8f, 0.32f);
            _wind = Drone("wind", new[] { 41.6667f, 62.5f }, new[] { 0.14f, 0.08f }, 1.4f);
            _maze = Drone("maze", new[] { 46.6667f, 70f, 140f }, new[] { 0.16f, 0.07f, 0.03f }, 0.35f);

            // combat and puzzle cues: short, soft, never harsh
            _zap = Sweep("zap", 1400f, 420f, 0.14f, 0.22f);
            _hit = Tone("hit", new[] { 520f, 780f }, 0.09f, 0.18f);
            _shield = Tone("shield", new[] { 300f }, 0.08f, 0.12f, true);
            _down = Sweep("down", 600f, 90f, 0.5f, 0.24f);
            _hurt = Tone("hurt", new[] { 180f, 140f }, 0.18f, 0.22f);
            _unlock = Sweep("unlock", 80f, 420f, 1.2f, 0.3f);
            _pickup = Tone("pickup", new[] { 880f, 1320f, 1760f }, 0.24f, 0.22f);
            _telegraph = Sweep("telegraph", 160f, 360f, 0.6f, 0.18f);

            // a slow, quiet pad for the menus (music): three chords that each complete whole cycles
            _pad = Drone("pad", new[] { 110f, 138.6667f, 165f, 220f }, new[] { 0.12f, 0.09f, 0.08f, 0.05f }, 0f);
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.clip = _pad;

            for (int i = 0; i < _spatial.Length; i++)
            {
                var go = new GameObject("Spatial voice " + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.minDistance = 1.5f;
                s.maxDistance = 25f;
                s.rolloffMode = AudioRolloffMode.Linear;
                _spatial[i] = s;
            }
            MOSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy() { MOSettings.Changed -= ApplyVolumes; }

        /// <summary>Music, effects and ambience follow their own settings.</summary>
        public void ApplyVolumes()
        {
            if (_src == null) return;
            _src.volume = MOSettings.Effects;
            _amb.volume = AmbienceBase * MOSettings.Ambience;
            _music.volume = MusicBase * MOSettings.Music;
            foreach (var s in _spatial) if (s != null) s.volume = MOSettings.Effects;
            if (MOSettings.Music > 0f && !_music.isPlaying) _music.Play();
            if (MOSettings.Music <= 0f && _music.isPlaying) _music.Stop();
        }

        public void Zap() { _src.PlayOneShot(_zap); }
        public void Hurt() { _src.PlayOneShot(_hurt); }
        public void Unlock() { _src.PlayOneShot(_unlock); }
        public void Pickup() { _src.PlayOneShot(_pickup); }
        public void HitAt(Vector3 p) { At(_hit, p); }
        public void ShieldAt(Vector3 p) { At(_shield, p); }
        public void DownAt(Vector3 p) { At(_down, p); }
        public void TelegraphAt(Vector3 p) { At(_telegraph, p); }

        /// <summary>A cue placed in the world (enemies), from a small pool of 3D voices.</summary>
        void At(AudioClip clip, Vector3 p)
        {
            var s = _spatial[_nextSpatial];
            _nextSpatial = (_nextSpatial + 1) % _spatial.Length;
            s.transform.position = p;
            s.PlayOneShot(clip);
        }

        public void Good() { _src.PlayOneShot(_good); }
        public void Bad() { _src.PlayOneShot(_bad); }
        public void Click() { _src.PlayOneShot(_click); }
        public void Whoosh() { _src.PlayOneShot(_whoosh); }
        public void Win() { _src.PlayOneShot(_win); }
        public void Tick() { _src.PlayOneShot(_tick); }
        /// <summary>A low rising hum: the room's systems coming on.</summary>
        public void PowerUp() { _src.PlayOneShot(_power); }

        public bool Muted
        {
            get { return _muted; }
            set { _muted = value; AudioListener.volume = value ? 0f : 1f; }
        }

        public void Ambience(MOAmbience kind)
        {
            if (kind == _current) return;
            _current = kind;
            _amb.Stop();
            if (kind == MOAmbience.None) return;
            _amb.clip = kind == MOAmbience.Space ? _space : kind == MOAmbience.Wind ? _wind : kind == MOAmbience.Maze ? _maze : _lab;
            _amb.Play();
        }

        static AudioClip Tone(string name, float[] freqs, float seconds, float volume, bool square = false)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            int seg = n / freqs.Length;
            for (int i = 0; i < n; i++)
            {
                float f = freqs[Mathf.Min(i / Mathf.Max(seg, 1), freqs.Length - 1)];
                float t = (float)i / rate;
                float s = Mathf.Sin(2f * Mathf.PI * f * t);
                if (square) s = Mathf.Sign(s) * 0.6f;
                float env = Mathf.Clamp01(i / 200f) * (1f - (float)i / n);
                data[i] = s * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Sweep(string name, float from, float to, float seconds, float volume)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            double phase = 0;
            var rnd = new System.Random(5);
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                float f = Mathf.Lerp(from, to, k * k);
                phase += 2.0 * System.Math.PI * f / rate;
                last += ((float)rnd.NextDouble() * 2f - 1f - last) * 0.05f;
                float env = Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 3f);
                data[i] = ((float)System.Math.Sin(phase) * 0.7f + (float)System.Math.Sin(phase * 2.0) * 0.2f + last * 0.6f) * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(string name, float seconds)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rnd = new System.Random(7);
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                float cutoff = Mathf.Lerp(0.01f, 0.12f, Mathf.Sin(k * Mathf.PI));
                last += ((float)rnd.NextDouble() * 2f - 1f - last) * cutoff;
                data[i] = last * Mathf.Sin(k * Mathf.PI) * 0.55f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A six-second loop. Every tone completes whole cycles in six seconds, so the loop has no click.</summary>
        static AudioClip Drone(string name, float[] freqs, float[] amps, float air)
        {
            const int rate = 22050;
            const float seconds = 6f;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rnd = new System.Random(11);
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float s = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t * (f + 1) / seconds);
                    s += Mathf.Sin(2f * Mathf.PI * freqs[f] * t) * amps[f] * swell;
                }
                last += ((float)rnd.NextDouble() * 2f - 1f - last) * 0.08f;
                data[i] = s * 0.5f + last * air;
            }
            // blend the noise across the loop point
            int blend = rate / 4;
            for (int i = 0; i < blend; i++)
            {
                float k = (float)i / blend;
                data[i] = Mathf.Lerp(data[n - blend + i], data[i], k);
            }
            var clip = AudioClip.Create(name, n - blend, 1, rate, false);
            var trimmed = new float[n - blend];
            System.Array.Copy(data, trimmed, n - blend);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
