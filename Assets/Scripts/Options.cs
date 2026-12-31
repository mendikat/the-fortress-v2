using UnityEngine;

/// <summary>Lo que se elige en los menús y el récord; se recuerda de una vez para otra (FORT.CFG y FORT.REC en el juego de DOS).</summary>
public static class Options
{
    public const int MaxVol = 10, MaxSens = 20, DefSens = 10;
    public static int Effects = MaxVol, Music = MaxVol;     // 0..MaxVol
    public static int Sens = DefSens;                       // 1..MaxSens; DefSens es la velocidad normal del ratón
    public static bool Classic;                             // las teclas del juego de DOS
    public static int Record;
    public static bool Persist = true;                      // la prueba automática no toca las del jugador

    public static float MouseScale => Sens / (float)DefSens;

    public static void Load()
    {
        Effects = Mathf.Clamp(PlayerPrefs.GetInt("efectos", MaxVol), 0, MaxVol); Music = Mathf.Clamp(PlayerPrefs.GetInt("musica", MaxVol), 0, MaxVol);
        Sens = Mathf.Clamp(PlayerPrefs.GetInt("sensibilidad", DefSens), 1, MaxSens); Classic = PlayerPrefs.GetInt("clasicas", 0) != 0;
        Record = PlayerPrefs.GetInt("record", 0);
    }

    public static void Save()
    {
        if (!Persist) return;
        PlayerPrefs.SetInt("efectos", Effects); PlayerPrefs.SetInt("musica", Music); PlayerPrefs.SetInt("sensibilidad", Sens);
        PlayerPrefs.SetInt("clasicas", Classic ? 1 : 0); PlayerPrefs.SetInt("record", Record); PlayerPrefs.Save();
    }
}
