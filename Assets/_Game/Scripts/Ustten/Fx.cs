using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Parçacıklar ve kısa sesler. Dosya gerekmez, ikisi de kodla üretilir.
    public static class Fx
    {
        static ParticleSystem ps;

        static ParticleSystem System()
        {
            if (ps != null) return ps;
            var g = new GameObject("Efektler");
            ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 600; m.startSpeed = 0f; m.playOnAwake = false; m.loop = true;
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            r.sortingOrder = 4996;
            ps.Play();
            return ps;
        }

        public static void Add(Vector2 at, Vector2 v, Color c, float size, float life)
        {
            System().Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startColor = c, startSize = size, startLifetime = life }, 1);
        }

        /// Noktadan her yana saçılır.
        public static void Burst(Vector2 at, int n, Color c, float speed, float size, float life, float up = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f, s = speed * Random.Range(0.4f, 1f);
                Add(at + Random.insideUnitCircle * 0.15f, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s * 0.7f + up), Color.Lerp(c, Color.white, Random.value * 0.15f), size * Random.Range(0.6f, 1.2f), life * Random.Range(0.6f, 1f));
            }
        }

        // --- Sesler ---
        public enum Sound { Blip, VoiceBlip, Dive, Surface, Throw, Splat, Key, Gate, Caught, Seen, Boom, Snuff, Door }
        static readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();
        static AudioSource source;

        public static void Play(Sound s, float volume = 0.5f, float pitch = 1f)
        {
            if (source == null) source = new GameObject("Efekt sesleri").AddComponent<AudioSource>();
            source.pitch = pitch;
            source.PlayOneShot(Clip(s), volume);
        }

        static AudioClip Clip(Sound s)
        {
            AudioClip clip;
            if (clips.TryGetValue(s, out clip) && clip != null) return clip;
            const int rate = 22050;
            float len = s == Sound.Boom ? 1.4f : s == Sound.Key ? 0.55f : s == Sound.Caught || s == Sound.Door ? 0.6f : s == Sound.Gate ? 0.45f : s == Sound.Blip || s == Sound.VoiceBlip ? 0.05f : 0.28f;
            var d = new float[(int)(rate * len)];
            float phase = 0f, low = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / rate, k = t / len, noise = Random.value * 2f - 1f, hz = 0f, mix = 0f, amp = 1f - k;
                switch (s)
                {
                    case Sound.Blip: hz = 520f; amp *= 0.35f; break;
                    case Sound.VoiceBlip: hz = 210f + 60f * k; amp *= 0.5f; break;
                    case Sound.Dive: hz = Mathf.Lerp(420f, 90f, k); mix = 0.35f; break;
                    case Sound.Surface: hz = Mathf.Lerp(110f, 460f, k); mix = 0.35f; break;
                    case Sound.Throw: mix = 0.9f; amp *= k * 2.2f; break;
                    case Sound.Splat: hz = 120f; mix = 0.75f; amp *= amp; break;
                    case Sound.Key: hz = k < 0.25f ? 660f : k < 0.5f ? 880f : 1320f; amp *= 0.55f; break;
                    case Sound.Gate: hz = 70f + 25f * Mathf.Sin(t * 90f); mix = 0.5f; break;
                    case Sound.Door: hz = 62f; mix = 0.45f; amp *= amp; break;
                    case Sound.Caught: hz = Mathf.Lerp(330f, 70f, k); mix = 0.2f; break;
                    case Sound.Seen: hz = k < 0.5f ? 740f : 990f; amp *= 0.6f; break;
                    case Sound.Boom: hz = Mathf.Lerp(75f, 32f, k); mix = 0.3f; amp *= amp; break;
                    case Sound.Snuff: mix = 1f; amp *= amp * 0.8f; break;
                }
                phase += hz / rate;
                low = Mathf.Lerp(low, noise, 0.22f);
                float tone = Mathf.Sin(phase * Mathf.PI * 2f) * 0.75f + (Mathf.Repeat(phase, 1f) < 0.5f ? 0.2f : -0.2f);
                d[i] = Mathf.Clamp((hz > 0f ? tone * (1f - mix) : 0f) + low * 1.6f * mix, -1f, 1f) * amp * Mathf.Clamp01(t * 200f);
            }
            clip = AudioClip.Create(s.ToString(), d.Length, 1, rate, false);
            clip.SetData(d, 0);
            clips[s] = clip;
            return clip;
        }
    }
}
