using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// TIDEFALL sound: every effect and the background drone is SYNTHESISED IN CODE at start-up,
/// so the project needs no audio files. Add this component once (GameController does it) and call Play().
///
/// Techniques (from the audio-design skill):
///  - a small pool of AudioSources, so many sounds can overlap and none cuts another off
///  - a little random pitch variation on repeated sounds so they never feel mechanical
///  - chain clears are played higher and higher (pitch = reward)
///  - the background drone gets louder and slightly higher as the tide timer fills (tension)
///  - the drone ducks while paused or on the game-over screen
/// Press M in game to mute / unmute (remembered between runs).
/// </summary>
public class Sfx : MonoBehaviour
{
    public enum Id
    {
        Move, Rotate, Lock, Drop, Clear1, Clear2, Clear3, Surge, Sand, Morph, Denied,
        Blast, Tide, Warn, ChronoOn, ChronoOff, Level, Start, Over, Pause
    }

    enum Wave { Sine, Tri, Square, Saw }

    struct Layer
    {
        public float[] data; public float at; public float gain;
        public Layer(float[] data, float at = 0f, float gain = 1f) { this.data = data; this.at = at; this.gain = gain; }
    }

    struct Pending { public float at; public Id id; public float vol; public float pitch; }

    const int Rate = 44100;
    const string MuteKey = "tidefall_muted";

    [Range(0f, 1f)] public float volume = 0.8f;       // all effects
    [Range(0f, 1f)] public float musicVolume = 1f;    // background drone

    AudioClip[] clips;
    AudioSource[] voices;
    AudioSource drone;
    int nextVoice;
    float tension, tensionShown, quietShown;
    bool quiet, muted;
    readonly List<Pending> pending = new List<Pending>();

    public bool Muted { get { return muted; } }

    // ================================================================ public API

    public void Play(Id id, float vol = 1f, float pitch = 1f, bool vary = true)
    {
        if (clips == null) return;
        AudioSource s = null;
        for (int i = 0; i < voices.Length; i++)
        {
            int k = (nextVoice + i) % voices.Length;
            if (!voices[k].isPlaying) { s = voices[k]; nextVoice = (k + 1) % voices.Length; break; }
        }
        if (s == null)                                  // all busy: steal the next voice
        {
            s = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
        }
        s.clip = clips[(int)id];
        s.volume = Mathf.Clamp01(vol * volume);
        s.pitch = pitch * (vary ? Random.Range(0.96f, 1.04f) : 1f);
        s.Play();
    }

    public void PlayLater(Id id, float delay, float vol = 1f, float pitch = 1f)
    {
        pending.Add(new Pending { at = Time.unscaledTime + delay, id = id, vol = vol, pitch = pitch });
    }

    /// <summary>tension 0..1 raises the drone; quiet = true lowers it (pause, game over).</summary>
    public void SetState(float tensionValue, bool quietValue)
    {
        tension = Mathf.Clamp01(tensionValue);
        quiet = quietValue;
    }

    public void ToggleMute()
    {
        muted = !muted;
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
        if (!muted) Play(Id.Pause, 0.7f, 1f, false);
    }

    // ================================================================ lifecycle

    void Awake()
    {
        BuildClips();

        voices = new AudioSource[10];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;               // plain 2D sound
        }

        drone = gameObject.AddComponent<AudioSource>();
        drone.playOnAwake = false;
        drone.spatialBlend = 0f;
        drone.loop = true;
        drone.clip = MakeClip("Drone", BuildDrone());
        drone.volume = 0.07f;
        drone.Play();

        muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        AudioListener.volume = muted ? 0f : 1f;
    }

    void Update()
    {
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime < pending[i].at) continue;
            Pending p = pending[i];
            pending.RemoveAt(i);
            Play(p.id, p.vol, p.pitch, false);
        }

        float dt = Time.unscaledDeltaTime;
        tensionShown = Mathf.MoveTowards(tensionShown, tension, dt * 0.5f);
        quietShown = Mathf.MoveTowards(quietShown, quiet ? 1f : 0f, dt * 2f);
        drone.volume = Mathf.Lerp(0.07f, 0.16f, tensionShown) * (1f - 0.75f * quietShown) * musicVolume;
        drone.pitch = 1f + tensionShown * 0.06f;
    }

    // ================================================================ the sounds

    void BuildClips()
    {
        clips = new AudioClip[System.Enum.GetValues(typeof(Id)).Length];

        // movement
        Set(Id.Move, Tone(320f, 280f, 0.035f, Wave.Tri, 0.22f, 0.002f, 2f));
        Set(Id.Rotate, Tone(420f, 760f, 0.07f, Wave.Sine, 0.45f, 0.003f, 2.5f));

        // landing: low thump plus a puff of noise. Slam is heavier.
        Set(Id.Lock, Mix(0.16f,
            new Layer(Tone(150f, 55f, 0.14f, Wave.Sine, 0.9f, 0.002f, 3f)),
            new Layer(Noise(0.05f, 0.5f, 0.35f, 0.001f, 3f, 1))));
        Set(Id.Drop, Mix(0.3f,
            new Layer(Tone(130f, 38f, 0.26f, Wave.Sine, 1f, 0.002f, 2.5f)),
            new Layer(Noise(0.14f, 0.8f, 0.2f, 0.001f, 3f, 2))));

        // line clears: rising bell-like arpeggios (C major pentatonic)
        Set(Id.Clear1, Arp(new[] { 523.25f, 659.25f }, 0.07f, 0.5f));
        Set(Id.Clear2, Arp(new[] { 523.25f, 659.25f, 783.99f }, 0.07f, 0.5f));
        Set(Id.Clear3, Arp(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f, 0.5f));
        Set(Id.Surge, Mix(1.1f,
            new Layer(Arp(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1568f }, 0.055f, 0.5f)),
            new Layer(Tone(130.8f, 130.8f, 0.9f, Wave.Sine, 0.5f, 0.01f, 1.5f), 0f),
            new Layer(Noise(0.5f, 0.35f, 0.25f, 0.01f, 2f, 3), 0f)));

        // sand falling: soft, dark rustle
        Set(Id.Sand, Noise(0.45f, 0.5f, 0.12f, 0.06f, 1.6f, 4));

        // abilities
        Set(Id.Morph, Mix(0.3f,
            new Layer(Tone(300f, 1200f, 0.26f, Wave.Sine, 0.55f, 0.01f, 1.6f, 0.02f)),
            new Layer(Tone(450f, 1800f, 0.26f, Wave.Tri, 0.25f, 0.01f, 1.8f))));
        Set(Id.Denied, Mix(0.25f,
            new Layer(Tone(170f, 165f, 0.08f, Wave.Square, 0.3f, 0.002f, 1.2f)),
            new Layer(Tone(120f, 115f, 0.12f, Wave.Square, 0.3f, 0.002f, 1.5f), 0.09f)));
        Set(Id.Blast, Mix(0.9f,
            new Layer(Noise(0.75f, 1f, 0.5f, 0.002f, 2.6f, 5)),
            new Layer(Tone(220f, 32f, 0.7f, Wave.Sine, 1f, 0.002f, 2f)),
            new Layer(Tone(90f, 30f, 0.8f, Wave.Saw, 0.25f, 0.002f, 2.5f))));
        Set(Id.ChronoOn, Tone(900f, 180f, 0.3f, Wave.Tri, 0.5f, 0.005f, 1.6f));
        Set(Id.ChronoOff, Tone(180f, 900f, 0.2f, Wave.Tri, 0.45f, 0.005f, 1.8f));

        // the tide: a swelling rumble with a few bubbles
        Set(Id.Tide, Mix(1.0f,
            new Layer(Noise(0.95f, 0.7f, 0.04f, 0.3f, 1.5f, 6)),
            new Layer(Tone(65f, 110f, 0.95f, Wave.Sine, 0.7f, 0.3f, 1.4f)),
            new Layer(Tone(600f, 950f, 0.05f, Wave.Sine, 0.3f, 0.004f, 2f), 0.45f),
            new Layer(Tone(500f, 820f, 0.05f, Wave.Sine, 0.25f, 0.004f, 2f), 0.6f),
            new Layer(Tone(700f, 1100f, 0.05f, Wave.Sine, 0.2f, 0.004f, 2f), 0.72f)));
        Set(Id.Warn, Tone(1000f, 1000f, 0.04f, Wave.Sine, 0.3f, 0.002f, 2f));

        // jingles
        Set(Id.Level, Arp(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.06f, 0.5f));
        Set(Id.Start, Mix(0.45f,
            new Layer(Tone(330f, 330f, 0.12f, Wave.Tri, 0.5f, 0.005f, 2f)),
            new Layer(Tone(495f, 495f, 0.12f, Wave.Tri, 0.5f, 0.005f, 2f), 0.1f),
            new Layer(Tone(660f, 660f, 0.28f, Wave.Tri, 0.5f, 0.005f, 2f), 0.2f)));
        Set(Id.Over, Mix(1.1f,
            new Layer(Tone(440f, 440f, 0.3f, Wave.Tri, 0.5f, 0.01f, 1.5f)),
            new Layer(Tone(349.2f, 349.2f, 0.3f, Wave.Tri, 0.5f, 0.01f, 1.5f), 0.22f),
            new Layer(Tone(293.7f, 293.7f, 0.3f, Wave.Tri, 0.5f, 0.01f, 1.5f), 0.44f),
            new Layer(Tone(220f, 110f, 0.6f, Wave.Tri, 0.55f, 0.01f, 1.4f), 0.66f)));
        Set(Id.Pause, Mix(0.15f,
            new Layer(Tone(600f, 600f, 0.05f, Wave.Sine, 0.4f, 0.002f, 2f)),
            new Layer(Tone(450f, 450f, 0.07f, Wave.Sine, 0.4f, 0.002f, 2f), 0.06f)));
    }

    void Set(Id id, float[] data)
    {
        clips[(int)id] = MakeClip(id.ToString(), data);
    }

    static AudioClip MakeClip(string name, float[] data)
    {
        AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    // A slow, seamless 8 second loop: low sea-like chord. Every frequency makes a whole number of cycles in 8 s.
    static float[] BuildDrone()
    {
        int n = Rate * 8;
        var d = new float[n];
        const double TwoPi = System.Math.PI * 2.0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Rate;
            double swell = 0.75 + 0.25 * System.Math.Sin(TwoPi * t / 8.0);
            double top = 0.5 + 0.5 * System.Math.Sin(TwoPi * t / 8.0);
            double s = 0.5 * System.Math.Sin(TwoPi * 55.0 * t)
                     + 0.3 * System.Math.Sin(TwoPi * 82.5 * t)
                     + 0.2 * System.Math.Sin(TwoPi * 110.0 * t)
                     + 0.1 * top * System.Math.Sin(TwoPi * 165.0 * t);
            d[i] = (float)(s * swell * 0.8);
        }
        return d;
    }

    // ================================================================ tiny synth

    // One pitched note. The frequency glides from f0 to f1. decay shapes the fade-out. vibrato = depth (0.02 = 2%).
    static float[] Tone(float f0, float f1, float dur, Wave w, float vol,
                        float attack = 0.004f, float decay = 3f, float vibrato = 0f)
    {
        int n = Mathf.Max(1, (int)(dur * Rate));
        var d = new float[n];
        double ph = 0.0;
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float t = i / (float)Rate;
            float f = f0 * Mathf.Pow(f1 / f0, p);
            if (vibrato > 0f) f *= 1f + vibrato * Mathf.Sin(2f * Mathf.PI * 7f * t);
            ph += f / Rate;
            float x = (float)(ph - System.Math.Floor(ph));

            float s;
            switch (w)
            {
                case Wave.Sine: s = Mathf.Sin(2f * Mathf.PI * x); break;
                case Wave.Tri: s = 4f * Mathf.Abs(x - 0.5f) - 1f; break;
                case Wave.Square: s = x < 0.5f ? 1f : -1f; break;
                default: s = 2f * x - 1f; break;
            }
            float env = Mathf.Min(1f, t / Mathf.Max(0.0005f, attack))
                      * Mathf.Pow(1f - p, decay)
                      * Mathf.Min(1f, (1f - p) / 0.03f);        // short fade at the very end, no click
            d[i] = s * env * vol;
        }
        return d;
    }

    // Filtered noise. lp near 0 = dark and soft (sand, sea), near 1 = bright (crash, puff).
    static float[] Noise(float dur, float vol, float lp, float attack, float decay, int seed)
    {
        int n = Mathf.Max(1, (int)(dur * Rate));
        var d = new float[n];
        var rng = new System.Random(seed);
        float gain = Mathf.Sqrt((2f - lp) / lp) * 0.5f;        // darker noise is quieter, so lift it
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float t = i / (float)Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            y += lp * (white - y);
            float env = Mathf.Min(1f, t / Mathf.Max(0.0005f, attack))
                      * Mathf.Pow(1f - p, decay)
                      * Mathf.Min(1f, (1f - p) / 0.03f);
            d[i] = y * gain * env * vol;
        }
        return d;
    }

    // Plays each note a little after the last: a bell-like run. A soft octave above makes it shine.
    static float[] Arp(float[] notes, float step, float vol)
    {
        var layers = new Layer[notes.Length * 2];
        for (int i = 0; i < notes.Length; i++)
        {
            layers[i * 2] = new Layer(Tone(notes[i], notes[i], 0.32f, Wave.Tri, vol, 0.003f, 2.4f), i * step);
            layers[i * 2 + 1] = new Layer(Tone(notes[i] * 2f, notes[i] * 2f, 0.2f, Wave.Sine, vol * 0.3f, 0.003f, 2.8f), i * step);
        }
        return Mix(notes.Length * step + 0.34f, layers);
    }

    // Adds layers together at their start times, then scales the result down if it would clip.
    static float[] Mix(float seconds, params Layer[] layers)
    {
        int n = Mathf.Max(1, (int)(seconds * Rate));
        for (int l = 0; l < layers.Length; l++)
            n = Mathf.Max(n, (int)(layers[l].at * Rate) + layers[l].data.Length);

        var d = new float[n];
        for (int l = 0; l < layers.Length; l++)
        {
            int start = (int)(layers[l].at * Rate);
            float[] src = layers[l].data;
            for (int i = 0; i < src.Length; i++) d[start + i] += src[i] * layers[l].gain;
        }

        float peak = 0f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        if (peak > 0.9f)
        {
            float k = 0.9f / peak;
            for (int i = 0; i < n; i++) d[i] *= k;
        }
        return d;
    }
}
