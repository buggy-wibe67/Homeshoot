// HomeShoot — sons générés par le code au démarrage (aucun fichier audio, aucun asset payant).
// ProceduralAudio est de la logique pure (testée) ; GameAudio crée les AudioClip et un petit pool de sources 3D.
using System;
using System.Collections.Generic;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public enum Sfx
    {
        Shot, Hit, Explosion, EnemyCharge, EnemyShot, PlayerHurt, Overheat, Recovered,
        WaveStart, WaveCleared, Victory, Defeat, UiClick, Portal, Spawn, ProjectilePop,
    }

    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;

        /// <summary>Échantillons mono dans [-1, 1].</summary>
        public static float[] Generate(Sfx s)
        {
            switch (s)
            {
                case Sfx.Shot: return Sweep(0.12f, 1500f, 320f, Wave.Square, 0.35f, 30f);
                case Sfx.Hit: return Noise(0.07f, 0.5f, 45f, 1);
                case Sfx.Explosion: return Noise(0.65f, 0.8f, 6f, 6);
                case Sfx.EnemyCharge: return Sweep(0.5f, 280f, 900f, Wave.Sine, 0.35f, 0f, fadeIn: true);
                case Sfx.EnemyShot: return Sweep(0.2f, 650f, 180f, Wave.Triangle, 0.5f, 12f);
                case Sfx.PlayerHurt: return Sweep(0.32f, 170f, 90f, Wave.Square, 0.45f, 6f, vibrato: 18f);
                case Sfx.Overheat: return Mix(Noise(0.45f, 0.3f, 5f, 2), Sweep(0.45f, 900f, 200f, Wave.Sine, 0.3f, 4f));
                case Sfx.Recovered: return Notes(new[] { 660f, 990f }, 0.07f, 0.3f);
                case Sfx.WaveStart: return Notes(new[] { 440f, 554f, 659f }, 0.11f, 0.35f);
                case Sfx.WaveCleared: return Notes(new[] { 523f, 659f, 784f, 1046f }, 0.1f, 0.35f);
                case Sfx.Victory: return Notes(new[] { 523f, 659f, 784f, 1046f, 784f, 1046f }, 0.14f, 0.4f);
                case Sfx.Defeat: return Notes(new[] { 392f, 330f, 262f, 196f }, 0.2f, 0.4f);
                case Sfx.UiClick: return Sweep(0.035f, 1800f, 1200f, Wave.Sine, 0.25f, 60f);
                case Sfx.Portal: return Sweep(0.9f, 120f, 480f, Wave.Sine, 0.4f, 1.5f, vibrato: 9f, fadeIn: true);
                case Sfx.Spawn: return Sweep(0.45f, 300f, 700f, Wave.Triangle, 0.3f, 3f, fadeIn: true);
                case Sfx.ProjectilePop: return Sweep(0.08f, 1200f, 2400f, Wave.Sine, 0.35f, 35f);
                default: return new float[1];
            }
        }

        enum Wave { Sine, Square, Triangle }

        static float Osc(Wave w, float phase)
        {
            float x = phase - Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Square: return x < 0.5f ? 0.8f : -0.8f;
                case Wave.Triangle: return 4f * Mathf.Abs(x - 0.5f) - 1f;
                default: return Mathf.Sin(2f * Mathf.PI * x);
            }
        }

        static float[] Sweep(float seconds, float f0, float f1, Wave w, float gain, float decay, float vibrato = 0f, bool fadeIn = false)
        {
            int n = Mathf.Max(1, (int)(seconds * SampleRate));
            var d = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float k = i / (float)n;
                float f = Mathf.Lerp(f0, f1, k) * (vibrato > 0f ? 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * vibrato * t) : 1f);
                phase += f / SampleRate;
                float env = decay > 0f ? Mathf.Exp(-decay * t) : 1f;
                if (fadeIn) env *= Mathf.Clamp01(k * 4f);
                env *= Mathf.Clamp01((1f - k) * 20f); // pas de clic en fin de son
                d[i] = Mathf.Clamp(Osc(w, phase) * env * gain, -1f, 1f);
            }
            return d;
        }

        static float[] Noise(float seconds, float gain, float decay, int smoothing)
        {
            int n = Mathf.Max(1, (int)(seconds * SampleRate));
            var d = new float[n];
            var rng = new System.Random(1234 + n);
            float lp = 0f;
            float a = 1f / Mathf.Max(1, smoothing);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * a; // passe-bas simple : explosion plus sourde
                float env = Mathf.Exp(-decay * t) * Mathf.Clamp01((1f - i / (float)n) * 20f);
                d[i] = Mathf.Clamp(lp * env * gain * (smoothing > 1 ? 1.8f : 1f), -1f, 1f);
            }
            return d;
        }

        static float[] Notes(float[] freqs, float noteSeconds, float gain)
        {
            int per = (int)(noteSeconds * SampleRate);
            var d = new float[per * freqs.Length];
            for (int k = 0; k < freqs.Length; k++)
            {
                var note = Sweep(noteSeconds, freqs[k], freqs[k], Wave.Triangle, gain, 8f);
                Array.Copy(note, 0, d, k * per, Math.Min(per, note.Length));
            }
            return d;
        }

        static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < d.Length; i++)
                d[i] = Mathf.Clamp((i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f), -1f, 1f);
            return d;
        }
    }

    public sealed class GameAudio : MonoBehaviour
    {
        const int PoolSize = 10;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _player;
        int _next;

        public static GameAudio Create(Transform parent, Transform head)
        {
            var go = new GameObject("GameAudio");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<GameAudio>();
            a.Build(head);
            return a;
        }

        void Build(Transform head)
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
            {
                var data = ProceduralAudio.Generate(s);
                var clip = AudioClip.Create("hs_" + s, data.Length, 1, ProceduralAudio.SampleRate, false);
                clip.SetData(data, 0);
                _clips[s] = clip;
            }
            // Sons du joueur (arme, dégâts, interface) : non spatialisés, attachés à la tête.
            var pgo = new GameObject("PlayerAudio");
            pgo.transform.SetParent(head, false);
            _player = pgo.AddComponent<AudioSource>();
            _player.playOnAwake = false;
            _player.spatialBlend = 0f;
            // Sons du monde (ennemis, explosions) : spatialisés en 3D par le moteur audio d'Unity.
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("WorldAudio" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 0.6f;
                src.maxDistance = 10f;
                src.dopplerLevel = 0f;
                _pool.Add(src);
            }
            ApplyVolume();
        }

        public void ApplyVolume() => AudioListener.volume = GameSettings.Volume;

        public void PlayPlayer(Sfx s, float volume = 1f)
        {
            if (_clips.TryGetValue(s, out var c)) _player.PlayOneShot(c, volume);
        }

        public void PlayAt(Sfx s, Vector3 position, float volume = 1f)
        {
            if (!_clips.TryGetValue(s, out var c)) return;
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            src.transform.position = position;
            src.pitch = 1f + UnityEngine.Random.Range(-0.06f, 0.06f);
            src.PlayOneShot(c, volume);
        }
    }
}
