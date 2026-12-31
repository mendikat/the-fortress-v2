using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Lo que se elige en los menús y el récord; se recuerda de una vez para otra (FORT.CFG y FORT.REC en el juego de DOS).</summary>
public static class Options
{
    public const int MaxVol = 10, MaxSens = 20, DefSens = 10;
    public static int Effects = MaxVol, Music = MaxVol;     // 0..MaxVol
    public static int Sens = DefSens;                       // 1..MaxSens; DefSens es la velocidad normal del ratón
    public static bool Classic;                             // las teclas del juego de DOS
    public static bool Hd = true;                           // gráficos mejorados, o los del juego de DOS
    public const int MaxRecords = 8;
    public static readonly List<(int score, int level, string date)> Records = new List<(int, int, string)>();     // de más a menos puntos
    public static int Record => Records.Count > 0 ? Records[0].score : 0;
    public static bool Persist = true;                      // la prueba automática no toca las del jugador

    public static float MouseScale => Sens / (float)DefSens;

    public static void Load()
    {
        Effects = Mathf.Clamp(PlayerPrefs.GetInt("efectos", MaxVol), 0, MaxVol); Music = Mathf.Clamp(PlayerPrefs.GetInt("musica", MaxVol), 0, MaxVol);
        Sens = Mathf.Clamp(PlayerPrefs.GetInt("sensibilidad", DefSens), 1, MaxSens); Classic = PlayerPrefs.GetInt("clasicas", 0) != 0; Hd = PlayerPrefs.GetInt("mejorados", 1) != 0;
        Records.Clear();
        foreach (string r in PlayerPrefs.GetString("records", "").Split('|'))
        {
            var p = r.Split(';'); if (p.Length == 3 && int.TryParse(p[0], out int score) && int.TryParse(p[1], out int level)) Records.Add((score, level, p[2]));
        }
    }

    public static void Save()
    {
        if (!Persist) return;
        PlayerPrefs.SetInt("efectos", Effects); PlayerPrefs.SetInt("musica", Music); PlayerPrefs.SetInt("sensibilidad", Sens);
        PlayerPrefs.SetInt("clasicas", Classic ? 1 : 0); PlayerPrefs.SetInt("mejorados", Hd ? 1 : 0); PlayerPrefs.SetString("records", string.Join("|", Records.ConvertAll(r => $"{r.score};{r.level};{r.date}"))); PlayerPrefs.Save();
    }

    public static void AddRecord(int score, int level)
    {
        if (score <= 0) return;
        int i = Records.FindIndex(r => r.score < score); if (i < 0) i = Records.Count;
        Records.Insert(i, (score, level, DateTime.Now.ToString("dd'/'MM'/'yyyy")));
        if (Records.Count > MaxRecords) Records.RemoveAt(MaxRecords);
        Save();
    }
}
