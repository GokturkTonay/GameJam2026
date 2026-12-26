using System;
using UnityEngine;

/// Ses yayar: nöbetçilere haber verir, halka çizer, geçici bir ses çalar.
public class Noise : MonoBehaviour
{
    public static event Action<Vector2, float> Heard;
    static readonly AudioClip[] clips = new AudioClip[5];

    LineRenderer line;
    float radius, age;
    const float Life = 0.35f;

    public static void Emit(Vector2 pos, float radius, Surface.Kind kind, Material material)
    {
        if (radius <= 0f) return;
        var g = new GameObject("Ses halkasi");
        g.transform.position = pos;
        var n = g.AddComponent<Noise>();
        n.radius = radius;
        n.line = g.AddComponent<LineRenderer>();
        n.line.sharedMaterial = material;
        n.line.useWorldSpace = false;
        n.line.loop = true;
        n.line.positionCount = 40;
        n.line.sortingOrder = 10;
        n.Draw();
        Play(kind, pos, Mathf.Clamp01(radius / 12f));
        if (Heard != null) Heard(pos, radius);
    }

    public static void Play(Surface.Kind kind, Vector2 pos, float volume)
    {
        AudioSource.PlayClipAtPoint(Clip(kind), Camera.main != null ? Camera.main.transform.position : (Vector3)pos, volume);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Life) Destroy(gameObject); else Draw();
    }

    void Draw()
    {
        float t = Mathf.Clamp01(age / Life), r = radius * Mathf.Lerp(0.2f, 1f, t);
        for (int i = 0; i < line.positionCount; i++)
        {
            float a = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }
        line.startWidth = line.endWidth = 0.06f;
        line.startColor = line.endColor = new Color(1f, 1f, 1f, 0.5f * (1f - t));
    }

    // Gerçek ses dosyaları gelene kadar zemine göre kısa bir tıkırtı üretir.
    static AudioClip Clip(Surface.Kind kind)
    {
        int k = (int)kind;
        if (clips[k] != null) return clips[k];
        const int rate = 22050;
        float[] tone = { 140f, 60f, 220f, 320f, 900f }, noise = { 0.5f, 0.9f, 0.3f, 0.8f, 0.4f }, length = { .06f, .08f, .10f, .16f, .14f };
        var data = new float[(int)(rate * length[k])];
        var rnd = new System.Random(7 + k);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate, fade = 1f - (float)i / data.Length;
            data[i] = fade * fade * 0.5f * (Mathf.Sin(2f * Mathf.PI * tone[k] * t) * (1f - noise[k]) + ((float)rnd.NextDouble() * 2f - 1f) * noise[k]);
        }
        clips[k] = AudioClip.Create("Adim " + kind, data.Length, 1, rate, false);
        clips[k].SetData(data, 0);
        return clips[k];
    }
}
