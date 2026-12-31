using System;
using UnityEngine;

/// <summary>El marcador y las pantallas, pintados píxel a píxel en un lienzo de 320x200 como en el juego original.</summary>
public sealed class Hud
{
    const string Chars = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:;!?-+/()'\"%ÑÁÉÍÓÚÜ¡¿=_<>*#";
    readonly Game g;
    readonly Color32[] px = new Color32[320 * 200];
    readonly Texture2D tex = new Texture2D(320, 200, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    readonly System.Random rng = new System.Random();
    int frame = -1;

    public Hud(Game game) { g = game; }

    void Put(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < 320 && y < 200) px[(199 - y) * 320 + x] = c; }

    void Pic(float x, float y, int pic, float zoom = 1, float bright = 1, int bottom = 200, bool center = false)
    {
        var t = BuildData.Tiles[pic]; int w = Mathf.RoundToInt(t.W * zoom), h = Mathf.RoundToInt(t.H * zoom);
        int x0 = Mathf.RoundToInt(center ? x - w / 2f : x), y0 = Mathf.RoundToInt(center ? y - h / 2f : y);
        for (int j = Math.Max(0, -y0); j < h && y0 + j < bottom; j++)
            for (int i = Math.Max(0, -x0); i < w && x0 + i < 320; i++)
            {
                int c = t.Pix[Math.Min((int)(j / zoom), t.H - 1) * t.W + Math.Min((int)(i / zoom), t.W - 1)];
                if (c == 255) continue;
                Color32 p = BuildData.Pal[c];
                if (bright != 1) p = new Color32((byte)Math.Min(p.r * bright, 255), (byte)Math.Min(p.g * bright, 255), (byte)Math.Min(p.b * bright, 255), 255);
                Put(x0 + i, y0 + j, p);
            }
    }

    void Text(float x, float y, string s, bool white, bool center)
    {
        if (center) x -= s.Length * 3;
        foreach (char ch in s.ToUpperInvariant()) { int c = Chars.IndexOf(ch); if (c > 0) Pic(x, y, (white ? T.FONTW : T.FONT) + c); x += 6; }
    }

    void Box(int x, int y, int w, int h, int color) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Put(x + i, y + j, BuildData.Pal[color]); }

    void Line(float x0, float y0, float x1, float y1, int color)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
        for (int i = 0; i <= n; i++) Put(Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n)), BuildData.Pal[color]);
    }

    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

    public void Draw()
    {
        float sw = Screen.width, sh = Screen.height, w = Mathf.Min(sw, sh * 4 / 3), viewH = sh * 168 / 200;
        if (frame != Time.frameCount) { frame = Time.frameCount; Array.Clear(px, 0, px.Length); Compose(); tex.SetPixels32(px); tex.Apply(false); }
        if (g.State == Game.Mode.Title) Fill(new Rect(0, 0, sw, sh), Color.black);
        else
        {
            if (g.Underwater) Fill(new Rect(0, 0, sw, viewH), new Color(0.05f, 0.16f, 0.42f, 0.42f));
            if (g.PainFlash > 0) Fill(new Rect(0, 0, sw, viewH), new Color(0.75f, 0, 0, 0.4f));
            if (g.State != Game.Mode.Play) Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, 0.65f));
            Fill(new Rect(0, viewH, sw, sh - viewH), new Color(0.1f, 0.1f, 0.11f));
        }
        GUI.DrawTexture(new Rect((sw - w) / 2, 0, w, sh), tex, ScaleMode.StretchToFill, true);
    }

    void Compose()
    {
        long t = Game.Clock;
        if (g.State == Game.Mode.Title)
        {
            Pic(0, 0, T.TITLE);
            Text(160, 24, "THE FORTRESS", true, true); Text(160, 36, "LA FUGA DEL CASTILLO", false, true);
            if ((t / 140 & 1) != 0) Text(160, 150, "PULSA ENTER PARA EMPEZAR", true, true);
            Text(160, 178, "(C) 2026-2027 JON URRUTIA, JAVI URRUTIA", true, true);
            Text(160, 189, "VERSIÓN DE UNITY, EN DESARROLLO", false, true);
            return;
        }
        if (g.State == Game.Mode.Play) Weapon();
        Bar(t);
        if (g.State == Game.Mode.Pause)
        {
            Text(160, 60, "PAUSA", true, true); Text(160, 84, "ENTER O ESC: CONTINUAR", false, true); Text(160, 98, "Q: ABANDONAR", false, true);
        }
        else if (g.State == Game.Mode.Over)
        {
            Text(160, 70, "FIN DE LA PARTIDA", true, true); Text(160, 96, "PUNTOS: " + g.Score, false, true); Text(160, 120, "PULSA ENTER", true, true);
        }
        else if (g.State == Game.Mode.Complete)
        {
            int s = g.LevelClock / Game.Tps;
            Text(160, 36, g.ExitText, true, true);
            Text(160, 60, $"TIEMPO: {s / 60}:{s % 60:00}   BONO: {g.Bonus}", false, true);
            Text(160, 74, $"ENEMIGOS: {g.Kills} DE {g.NumEnemies}   BONO: {g.KillBonus}", false, true);
            Text(160, 88, $"ZONAS SECRETAS: {g.Secrets} DE {g.NumSecrets}", false, true);
            Text(160, 102, "PUNTOS: " + g.Score, true, true);
            if (g.Level + 1 < Game.LevelNames.Length) Text(160, 124, "SIGUIENTE: " + Game.LevelNames[g.Level + 1], false, true);
            Text(160, 140, "PULSA ENTER", true, true);
        }
    }

    static readonly int[] wvx = { 0, T.WVX1, T.WVX2, T.WVX3, T.WVX4, T.WVX5, T.WVX6, T.WVX7, T.WVX8, T.WVX9 }, drop = { 0, 42, 18, 16, 16, 16, 16, 24, 16, 12 };

    void Weapon()
    {
        int w = g.Weapon;
        float bob = g.Moving ? Mathf.Sin(g.LevelClock * 0.24f) * 8 : 0, x = wvx[w] + bob;
        float y = 168 - BuildData.Tiles[T.WV_XBOW + (w - 1) * 2].H - 10 + drop[w] + Mathf.Abs(bob) / 2;
        if (g.ReloadTime > 0) y += g.ReloadLeft * 3;
        y += g.Raise * 6; if (g.Health <= 0) y += 80;
        bool fire = g.FireTime > 0 && g.FireTime > g.FireRate - (w == Game.MG ? 2 : 5);
        if (w == Game.XBow && g.Mag[w] == 0) fire = true;
        if (w == Game.Tnt && g.FireTime > 0) y += 60;
        if (w == Game.Tnt && g.Ammo[4] == 0) y += 200;
        if (w == Game.Bazooka && g.Mag[w] == 0 && g.ReloadTime <= 0) fire = true;
        if (w == Game.Tesla) fire = g.TeslaBolt > 0;
        if (w == Game.Knife) fire = g.FireTime > g.FireRate - 6;
        bool flash = fire && w != Game.XBow && w != Game.Knife;
        if (flash && w != Game.Tnt && w != Game.Bazooka) y += 3;
        Pic(x, y, T.WV_XBOW + (w - 1) * 2 + (fire ? 1 : 0), 1, flash ? 1.2f : 1 - g.Here.FloorShade / 80f, 168);
        if (w == Game.Tesla && fire && g.Health > 0)
            for (int j = 0; j < 2; j++)
            {
                float px0 = x + T.TESLAMX - T.WVX8, py0 = y + T.TESLAMY - T.WVY8, ax = px0, ay = py0;
                for (int k = 1; k <= 7; k++)
                {
                    float nx = Mathf.Lerp(ax, 160, k / 7f) + (k < 7 ? rng.Next(13) - 6 : 0), ny = Mathf.Lerp(ay, 84, k / 7f) + (k < 7 ? rng.Next(9) - 4 : 0);
                    for (int o = -1; o <= 1; o += 2) { Line(px0 + o, py0, nx + o, ny, 152); Line(px0, py0 + o, nx, ny + o, 152); }
                    Line(px0, py0, nx, ny, 241); px0 = nx; py0 = ny;
                }
            }
        if (g.Health > 0) Pic(160, 84, T.CROSSHAIR, 1, 1, 168, true);
    }

    void Bar(long t)
    {
        if (g.Air < Game.AirMax && g.Health > 0)
        {
            bool low = g.Air < Game.AirMax / 4; int n = 100 * g.Air / Game.AirMax;
            Text(160, 132, "OXÍGENO", !(low && (t & 32) != 0), true);
            Box(109, 142, 103, 5, 240); Box(110, 142, n, 5, low ? 90 : 152);
        }
        if (g.Boss != null && g.BossAwake && !g.BossDead)
        {
            Text(160, 143, "EL SEÑOR DE LA FORTALEZA", false, true);
            Box(69, 153, 183, 5, 240); Box(70, 153, 180 * Math.Max(g.Boss.Hp, 0) / Game.BossHp, 5, 90);
        }
        Pic(0, 168, T.STATUSBAR);
        Text(30, 180, g.Health.ToString(), true, false); Text(52, 180, "X" + g.Lives, false, false);
        for (int i = 0; i < 4; i++) Pic(82 + i * 19, 174, i < g.Pieces ? T.PIECE : T.PIECE_OFF, 0.75f);
        Text(198, 180, g.AmmoText, true, false); Text(226, 172, g.WeaponSlot.ToString(), false, false); Text(279, 180, g.Score.ToString("000000"), false, true);
        int y = 4;
        if (g.Armor > 0) { Pic(4, y, T.SHIELD, 0.37f); Text(22, y + 4, g.Armor.ToString(), true, false); y += 20; }
        if (g.DoubleTime > 0) { Pic(4, y, T.DOUBLER, 0.5f); Text(22, y + 4, "X2 " + g.DoubleTime / Game.Tps, (g.DoubleTime / 10 & 1) != 0, false); }
        int s = g.LevelClock / Game.Tps; string c = $"{s / 60}:{s % 60:00}"; Text(316 - c.Length * 6, 4, c, false, false);
        if (g.State == Game.Mode.Play && Time.time < g.MessageUntil) Text(160, 20, g.Message, true, true);
    }
}
