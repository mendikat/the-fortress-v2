using UnityEngine;

/// <summary>Los sonidos: 24 canales, planos o colocados en el mapa, más el viento, el órgano y el zumbido del tesla.</summary>
public sealed class Sfx : MonoBehaviour
{
    readonly AudioSource[] ch = new AudioSource[24];
    AudioSource wind,
        song,
        tesla,
        storm;
    AudioClip[] peals;
    int next;

    public void Init()
    {
        for (int i = 0; i < ch.Length; i++)
        {
            ch[i] = Make("canal " + i);
            ch[i].rolloffMode = AudioRolloffMode.Linear;
            ch[i].minDistance = 2;
            ch[i].maxDistance = 36;
            ch[i].dopplerLevel = 0;
        }
        wind = Make("viento");
        song = Make("canción");
        storm = Make("trueno");
        peals = new[] { Weather.Peal(1, false), Weather.Peal(2, false), Weather.Peal(3, true), Weather.Peal(4, true) };
        tesla = Make("tesla");
        wind.loop = tesla.loop = true;
    }

    AudioSource Make(string n)
    {
        var g = new GameObject(n);
        g.transform.SetParent(transform);
        var a = g.AddComponent<AudioSource>();
        a.playOnAwake = false;
        return a;
    }

    AudioSource Pick()
    {
        for (int i = 0; i < ch.Length; i++)
        {
            var a = ch[(next + i) % ch.Length];
            if (!a.isPlaying)
            {
                next = (next + i + 1) % ch.Length;
                return a;
            }
        }
        next = (next + 1) % ch.Length;
        return ch[next];
    }

    public void Play(string name, float pitch = 1, float vol = 1)
    {
        if (!BuildData.Sounds.TryGetValue(name, out var c))
        {
            Debug.LogWarning("Falta el sonido " + name);
            return;
        }
        var a = Pick();
        a.clip = c;
        a.pitch = pitch;
        a.volume = vol * FxVol;
        a.spatialBlend = 0;
        a.Play();
    }

    readonly AudioClip[] ticks = new AudioClip[2];

    /// <summary>El toque de los menús: seco al pasar de una opción a otra, más hondo al abrirla.</summary>
    public void Tick(bool open)
    {
        ref var c = ref ticks[open ? 1 : 0];
        if (c == null)
        {
            const int Rate = 44100;
            var d = new float[Rate * (open ? 260 : 60) / 1000];
            float f = open ? 196 : 620,
                fall = open ? 16 : 75;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate,
                    w = 2 * Mathf.PI * f * t;
                d[i] =
                    (Mathf.Sin(w) + 0.5f * Mathf.Sin(w * 2.76f) * Mathf.Exp(-t * fall) + 0.3f * Mathf.Sin(w * 5.4f) * Mathf.Exp(-t * fall * 2))
                    * Mathf.Exp(-t * fall)
                    * Mathf.Min(1, t * 900)
                    * Mathf.Clamp01((d.Length - i) / 200f);
            }
            c = AudioClip.Create("toque", d.Length, 1, Rate, false);
            c.SetData(d, 0);
        }
        var a = Pick();
        a.clip = c;
        a.pitch = 1;
        a.volume = (open ? 0.22f : 0.13f) * FxVol;
        a.spatialBlend = 0;
        a.Play();
    }

    public void At(string name, float x, float y, float z, float pitch = 1)
    {
        if (!BuildData.Sounds.TryGetValue(name, out var c))
        {
            Debug.LogWarning("Falta el sonido " + name);
            return;
        }
        var a = Pick();
        a.transform.position = World.Pos(x, y, z);
        a.clip = c;
        a.pitch = pitch * Random.Range(0.985f, 1.015f);
        a.volume = FxVol;
        a.spatialBlend = 1;
        a.Play();
    }

    /// <summary>pan: de qué lado viene, de -1 a 1.</summary>
    public void Thunder(float vol, bool near, float pan)
    {
        storm.panStereo = pan;
        storm.volume = FxVol;
        storm.pitch = Random.Range(0.88f, 1.06f);
        storm.PlayOneShot(peals[(near ? 2 : 0) + Random.Range(0, 2)], vol);
    }

    public bool SongOn => song.isPlaying;
    float windVol,
        songVol;

    /// <summary>El fondo de un nivel: el viento y, solo el primer minuto, el órgano, que al cargar sigue por donde iba el reloj.</summary>
    public void Level(bool outdoors, float secs)
    {
        Wind(outdoors ? 80 : 45);
        air = outdoors ? 1 : 0;
        // el órgano dura un minuto justo
        if (secs < 60)
            Song("ORGAN.RAW", 170, secs);
        else
            StopSong();
    }

    float air;

    /// <summary>El viento arrecia al salir al raso y se queda fuera al entrar. Se llama en cada movimiento.</summary>
    public void Air(bool sky)
    {
        float a = Mathf.MoveTowards(air, sky ? 1 : 0, 0.02f);
        if (a == air)
            return;
        air = a;
        windVol = Mathf.Lerp(30, 90, air) / 255;
        Volumes();
    }

    public void Title()
    {
        StopLevel();
        Wind(80);
        Song("ORGAN.RAW", 170);
        song.loop = true;
    }

    public void Ending()
    {
        StopLevel();
        Song("MEMORY.RAW", 255);
    }

    void Wind(float vol)
    {
        wind.clip = BuildData.Sounds["WIND"];
        windVol = vol / 255;
        Volumes();
        wind.Play();
    }

    public void Song(string file, float vol, float secs = 0)
    {
        song.clip = BuildData.Song(file);
        song.loop = false;
        songVol = vol / 255;
        Volumes();
        song.Play();
        song.time = Mathf.Min(secs, song.clip.length - 0.1f);
    }

    public void StopSong() => song.Stop();

    public void StopLevel()
    {
        wind.Stop();
        song.Stop();
        tesla.Stop();
        storm.Stop();
    }

    static float FxVol => Options.Effects / (float)Options.MaxVol;

    /// <summary>Pone a lo que ya está sonando de fondo el volumen elegido; el viento cuenta como música.</summary>
    public void Volumes()
    {
        float m = Options.Music / (float)Options.MaxVol;
        wind.volume = windVol * m;
        song.volume = songVol * m;
        tesla.volume = 220 / 255f * FxVol;
    }

    public void Tesla(bool on)
    {
        if (on == tesla.isPlaying)
            return;
        if (on)
        {
            tesla.clip = BuildData.Sounds["TESLA"];
            Volumes();
            tesla.Play();
        }
        else
            tesla.Stop();
    }
}
