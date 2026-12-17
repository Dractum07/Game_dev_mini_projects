using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// All the "juice": trauma-based camera shake, spark bursts, floating text, drifting background
/// bubbles and a screen tint. It only draws; it never touches the game rules.
/// Everything runs on unscaled time so it keeps moving whatever the game is doing.
/// </summary>
public class Fx : MonoBehaviour
{
    public float shakeStrength = 1f;     // 0 turns the camera shake off (accessibility)

    Camera cam;
    Vector3 camBase;
    float trauma, shakeT;

    class Spark { public Transform t; public SpriteRenderer sr; public Vector2 v; public float life, max, size; public Color col; }
    class Pop { public TextMeshPro tx; public float life, max; public Vector3 start; public Color col; }
    class Bubble { public Transform t; public SpriteRenderer sr; public float speed, phase, baseX, size; }

    readonly List<Spark> sparks = new List<Spark>();
    readonly Stack<Spark> pool = new Stack<Spark>();
    readonly List<Pop> pops = new List<Pop>();
    readonly List<Bubble> bubbles = new List<Bubble>();

    Transform root;
    SpriteRenderer tint;
    float tintTarget;
    Color tintColor;

    public void Init(Camera camera, Transform parent)
    {
        cam = camera;
        camBase = cam.transform.position;
        root = parent;

        tint = UiKit.Rect(root, "Tint", Vector2.zero, new Vector2(90f, 60f), new Color(0.2f, 0.5f, 1f, 0f), 5);
        tintColor = new Color(0.25f, 0.55f, 1f, 1f);

        for (int i = 0; i < 32; i++)
        {
            var b = new Bubble();
            b.size = Random.Range(0.25f, 1.1f);
            b.speed = Random.Range(0.35f, 1.3f);
            b.phase = Random.Range(0f, 6.28f);
            b.baseX = Random.Range(-18f, 18f);
            b.sr = UiKit.Dot(root, "Bubble", new Vector2(b.baseX, Random.Range(-14f, 14f)), b.size,
                             new Color(0.7f, 0.95f, 1f, Random.Range(0.04f, 0.13f)), -50);
            b.t = b.sr.transform;
            bubbles.Add(b);
        }
    }

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    public void SetTint(float alpha)
    {
        tintTarget = alpha;
    }

    public void Burst(Vector3 pos, Color color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Spark s = pool.Count > 0 ? pool.Pop() : NewSpark();
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float sp = Random.Range(0.4f, 1f) * speed;
            s.v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp + Vector2.up * speed * 0.3f;
            s.max = s.life = Random.Range(0.35f, 0.7f);
            s.size = Random.Range(0.12f, 0.28f);
            s.col = color;
            s.t.position = pos;
            s.t.gameObject.SetActive(true);
            sparks.Add(s);
        }
    }

    Spark NewSpark()
    {
        var s = new Spark();
        s.sr = UiKit.Rect(root, "Spark", Vector2.zero, Vector2.one, Color.white, 30);
        s.t = s.sr.transform;
        return s;
    }

    public void Popup(Vector3 pos, string text, Color color, float size)
    {
        var p = new Pop();
        p.tx = UiKit.Label(root, "Popup", Vector2.zero, text, size, color, TextAlignmentOptions.Center, 35);
        p.tx.transform.position = pos;
        p.start = pos;
        p.max = p.life = 1.15f;
        p.col = color;
        pops.Add(p);
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateShake(dt);
        UpdateSparks(dt);
        UpdatePops(dt);
        UpdateBubbles(dt);

        Color c = tintColor;
        float a = Mathf.MoveTowards(tint.color.a, tintTarget, 0.9f * dt);
        c.a = a;
        tint.color = c;
    }

    // Shake = trauma squared, summed sines at unrelated rates (smooth, not random static).
    void UpdateShake(float dt)
    {
        if (cam == null) return;
        if (trauma <= 0f)
        {
            cam.transform.position = camBase;
            return;
        }
        trauma = Mathf.Max(0f, trauma - 1.4f * dt);
        float s = trauma * trauma * shakeStrength;
        shakeT += dt * 35f;
        cam.transform.position = camBase + new Vector3(Mathf.Sin(shakeT * 1.7f) * 0.55f * s,
                                                       Mathf.Sin(shakeT * 2.3f) * 0.45f * s, 0f);
    }

    void UpdateSparks(float dt)
    {
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark s = sparks[i];
            s.life -= dt;
            if (s.life <= 0f)
            {
                s.t.gameObject.SetActive(false);
                pool.Push(s);
                sparks.RemoveAt(i);
                continue;
            }
            s.v.y -= 16f * dt;
            s.t.position += (Vector3)(s.v * dt);
            float k = s.life / s.max;
            s.t.localScale = Vector3.one * s.size * (0.4f + 0.6f * k);
            Color c = s.col; c.a = k;
            s.sr.color = c;
        }
    }

    void UpdatePops(float dt)
    {
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            Pop p = pops[i];
            p.life -= dt;
            if (p.life <= 0f)
            {
                Destroy(p.tx.gameObject);
                pops.RemoveAt(i);
                continue;
            }
            float age = 1f - p.life / p.max;                       // 0 -> 1
            float rise = 1f - (1f - age) * (1f - age);             // ease-out
            p.tx.transform.position = p.start + Vector3.up * (rise * 1.8f);
            float pop = age < 0.15f ? Mathf.Lerp(1.5f, 1f, age / 0.15f) : 1f;   // quick pop-in
            p.tx.transform.localScale = Vector3.one * pop;
            Color c = p.col; c.a = age < 0.6f ? 1f : 1f - (age - 0.6f) / 0.4f;
            p.tx.color = c;
        }
    }

    void UpdateBubbles(float dt)
    {
        for (int i = 0; i < bubbles.Count; i++)
        {
            Bubble b = bubbles[i];
            Vector3 p = b.t.position;
            p.y += b.speed * dt;
            p.x = b.baseX + Mathf.Sin(Time.unscaledTime * 0.6f + b.phase) * 0.6f;
            if (p.y > 15f)
            {
                p.y = -15f;
                b.baseX = Random.Range(-18f, 18f);
            }
            b.t.position = p;
        }
    }
}
