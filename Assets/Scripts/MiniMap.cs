using UnityEngine;

/// <summary>El plano del nivel para el minimapa: un píxel por celda. El norte, arriba.</summary>
public sealed class MiniMap
{
    public const int Half = 30,
        Size = Half * 2 + 1; // celdas que se ven a cada lado del jugador
    public static readonly Color32 Frame = new Color32(120, 104, 70, 255);
    readonly World w;
    readonly Color32[] px;
    Texture2D tex;
    static Texture2D arrow;
    public int ExitX,
        ExitY; // la sala de salida, en celdas
    public readonly RectInt Area; // las celdas dibujadas, con una de margen

    public MiniMap(World world)
    {
        w = world;
        px = new Color32[w.W * w.H];
        int n = 0;
        float x = 0,
            y = 0;
        int x0 = w.W,
            y0 = w.H,
            x1 = 0,
            y1 = 0;
        for (int i = 0; i < px.Length; i++)
        {
            int cx = i % w.W,
                cy = i / w.W,
                k = w.CellSect(cx, cy);
            if (k < 0)
                continue;
            var s = w.Sectors[k];
            if (s.Lotag == 3)
            {
                x += cx;
                y += cy;
                n++;
            }
            // los pasos secretos no se delatan
            if (s.Lotag == 4 || s.Lotag == 5)
                continue;
            Color32 c =
                s.Depth > 0 ? new Color32(34, 84, 150, 235)
                : s.Lotag == 1 ? new Color32(168, 112, 48, 235)
                : s.Lotag == 2 || s.Lotag == 3 ? new Color32(214, 92, 30, 235)
                : s.Sky ? new Color32(52, 92, 58, 235)
                : new Color32(104, 98, 92, 235);
            bool edge = false;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int o = w.CellSect(cx + dx, cy + dy);
                edge |= o < 0 || Mathf.Abs(w.Sectors[o].Floor - s.Floor) > 200 * 16 && w.Sectors[o].Depth == 0 && s.Depth == 0;
            }
            if (edge && s.Lotag == 0)
                c = new Color32((byte)(c.r + 50), (byte)(c.g + 50), (byte)(c.b + 50), 245);
            px[i] = c;
            x0 = Mathf.Min(x0, cx);
            y0 = Mathf.Min(y0, cy);
            x1 = Mathf.Max(x1, cx);
            y1 = Mathf.Max(y1, cy);
        }
        Area = new RectInt(x0 - 1, y0 - 1, x1 - x0 + 3, y1 - y0 + 3);
        if (n > 0)
        {
            ExitX = (int)(x / n);
            ExitY = (int)(y / n);
        }
    }

    /// <summary>El plano entero, como textura.</summary>
    public Texture2D Tex
    {
        get
        {
            if (tex != null)
                return tex;
            var t = new Color32[px.Length];
            for (int y = 0; y < w.H; y++)
                System.Array.Copy(px, y * w.W, t, (w.H - 1 - y) * w.W, w.W);
            tex = new Texture2D(w.W, w.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(t);
            tex.Apply(false, true);
            return tex;
        }
    }

    static Texture2D pin;

    /// <summary>El rombo del destino, con el centro claro.</summary>
    public static Texture2D Pin
    {
        get
        {
            if (pin != null)
                return pin;
            const int N = 32;
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Mathf.Abs(x + 0.5f - N / 2) + Mathf.Abs(y + 0.5f - N / 2);
                p[y * N + x] =
                    d < 5 ? new Color32(255, 255, 255, 255)
                    : d < 12 ? new Color32(40, 225, 205, 255)
                    : d < 16 ? new Color32(10, 30, 34, 255)
                    : new Color32(0, 0, 0, 0);
            }
            pin = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            pin.SetPixels32(p);
            pin.Apply();
            return pin;
        }
    }

    /// <summary>La punta de flecha del jugador, que mira a la derecha.</summary>
    public static Texture2D Arrow
    {
        get
        {
            if (arrow != null)
                return arrow;
            const int N = 32;
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N,
                    v = Mathf.Abs((y + 0.5f) / N - 0.5f),
                    body = 0.46f * (1 - u);
                bool inside = v < body && u > 0.05f + 0.35f * (1 - v / 0.46f) * (v < 0.3f ? 1 : 0.6f) - 0.1f,
                    rim = v > body - 0.09f || u < 0.16f;
                p[y * N + x] = inside
                    ? rim
                        ? new Color32(20, 20, 24, 255)
                        : new Color32(255, 255, 255, 255)
                    : new Color32(0, 0, 0, 0);
            }
            arrow = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            arrow.SetPixels32(p);
            arrow.Apply();
            return arrow;
        }
    }

    public void Dispose()
    {
        if (tex != null)
            Object.Destroy(tex);
        tex = null;
    }
}
