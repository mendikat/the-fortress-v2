using UnityEngine;

/// <summary>Los sonidos: 24 canales, planos o colocados en el mapa, más el viento, el órgano y el zumbido del tesla.</summary>
public sealed class Sfx : MonoBehaviour
{
    readonly AudioSource[] ch = new AudioSource[24];
    AudioSource wind, song, tesla;
    int next;

    public void Init()
    {
        for (int i = 0; i < ch.Length; i++)
        {
            ch[i] = Make("canal " + i);
            ch[i].rolloffMode = AudioRolloffMode.Linear; ch[i].minDistance = 2; ch[i].maxDistance = 36; ch[i].dopplerLevel = 0;
        }
        wind = Make("viento"); song = Make("canción"); tesla = Make("tesla"); wind.loop = tesla.loop = true;
    }

    AudioSource Make(string n)
    {
        var g = new GameObject(n); g.transform.SetParent(transform);
        var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; return a;
    }

    AudioSource Pick()
    {
        for (int i = 0; i < ch.Length; i++) { var a = ch[(next + i) % ch.Length]; if (!a.isPlaying) { next = (next + i + 1) % ch.Length; return a; } }
        next = (next + 1) % ch.Length; return ch[next];
    }

    public void Play(string name, float pitch = 1, float vol = 1)
    {
        if (!BuildData.Sounds.TryGetValue(name, out var c)) { Debug.LogWarning("Falta el sonido " + name); return; }
        var a = Pick(); a.clip = c; a.pitch = pitch; a.volume = vol; a.spatialBlend = 0; a.Play();
    }

    public void At(string name, float x, float y, float z)
    {
        if (!BuildData.Sounds.TryGetValue(name, out var c)) { Debug.LogWarning("Falta el sonido " + name); return; }
        var a = Pick(); a.transform.position = World.Pos(x, y, z); a.clip = c; a.pitch = Random.Range(0.985f, 1.015f); a.volume = 1; a.spatialBlend = 1; a.Play();
    }

    public void Level(bool outdoors)
    {
        wind.clip = BuildData.Sounds["WIND"]; wind.volume = (outdoors ? 80 : 45) / 255f; wind.Play();
        song.clip = BuildData.Song("ORGANO.RAW"); song.volume = 170 / 255f; song.Play();       // el órgano dura un minuto justo
    }
    public void StopLevel() { wind.Stop(); song.Stop(); tesla.Stop(); }

    public void Tesla(bool on)
    {
        if (on == tesla.isPlaying) return;
        if (on) { tesla.clip = BuildData.Sounds["TESLA"]; tesla.volume = 0.85f; tesla.Play(); } else tesla.Stop();
    }
}
