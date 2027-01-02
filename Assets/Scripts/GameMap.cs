using UnityEngine;

/// <summary>El mapa grande del menú de pausa y, en modo desarrollador, los viajes a cualquier sitio de cualquier nivel.</summary>
public sealed partial class Game
{
    public int SeenLevel; // el nivel que se enseña; detrás del último, la escena final
    public bool SeenEnding => SeenLevel == files.Length;
    public World SeenWorld;
    public MiniMap SeenMap;
    public float MarkX,
        MarkY; // la marca que se mueve por el mapa, en celdas
    public int TargetLevel = -1; // el nivel del destino fijado; -1: no hay
    public float TargetX,
        TargetY; // en celdas

    /// <summary>La marca está sobre el destino ya fijado: la opción lo quita.</summary>
    public bool OnTarget => !SeenEnding && TargetLevel == SeenLevel && Mathf.Abs(TargetX - MarkX) < 1 && Mathf.Abs(TargetY - MarkY) < 1;

    void SetTarget()
    {
        bool drop = OnTarget;
        TargetLevel = drop ? -1 : SeenLevel;
        TargetX = MarkX;
        TargetY = MarkY;
        sfx.Play(drop ? "WEAPON" : "PICKUP");
    }

    void CheckTarget()
    {
        if (TargetLevel != Level || Dist(X / World.Cell - TargetX, Y / World.Cell - TargetY) > 2)
            return;
        TargetLevel = -1;
        sfx.Play("PICKUP");
        Say("HAS LLEGADO AL DESTINO");
    }

    /// <summary>El plano en la pantalla, centrado en su panel y sin deformarlo.</summary>
    public Rect MapBox
    {
        get
        {
            var p = MapPane;
            var a = SeenMap.Area;
            float edge = 2 * U,
                k = Mathf.Min((p.height - 2 * edge) / a.height, (p.width - 2 * edge) / a.width),
                w = a.width * k,
                h = a.height * k;
            return new Rect(p.center.x - w / 2, p.center.y - h / 2, w, h);
        }
    }

    void SeeLevel(int n)
    {
        DropSeen();
        SeenLevel = n;
        if (SeenEnding)
        {
            previewStart = Time.unscaledTime;
            return;
        }
        SeenWorld = n == Level ? W : new World(files[n]);
        SeenMap = n == Level ? Map : new MiniMap(SeenWorld);
        // la marca empieza en el destino; si no hay, donde el jugador o, en modo desarrollador, a la entrada
        (MarkX, MarkY) =
            n == TargetLevel ? (TargetX, TargetY)
            : DevMode ? (SeenWorld.StartX / World.Cell, SeenWorld.StartY / World.Cell)
            : (X / World.Cell, Y / World.Cell);
    }

    void DropSeen()
    {
        if (SeenMap != null && SeenMap != Map)
            SeenMap.Dispose();
        SeenMap = null;
        SeenWorld = null;
    }

    static RenderTexture previewScene,
        previewShown;

    /// <summary>La escena final, en pequeño y en movimiento, para el mapa del modo desarrollador.</summary>
    public Texture EndingPreview()
    {
        if (previewScene == null)
        {
            previewScene = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };
            previewShown = new RenderTexture(960, 720, 0, RenderTextureFormat.ARGB32);
        }
        EndingView.Draw(Mathf.Repeat(Time.unscaledTime - previewStart, 60), previewScene);
        return Hd.Develop(previewScene, previewShown);
    }

    float previewStart;

    public void MoveMark(float dx, float dy)
    {
        if (SeenEnding)
            return;
        var a = SeenMap.Area;
        MarkX = Mathf.Clamp(MarkX + dx, a.xMin, a.xMax - 0.01f);
        MarkY = Mathf.Clamp(MarkY + dy, a.yMin, a.yMax - 0.01f);
    }

    /// <summary>Un clic en el mapa pone ahí la marca.</summary>
    bool MarkWith(float x, float y)
    {
        if (SeenEnding)
            return false;
        var b = MapBox;
        if (!b.Contains(new Vector2(x, y)))
            return false;
        var a = SeenMap.Area;
        MoveMark(a.x + (x - b.x) / b.width * a.width - MarkX, a.y + (y - b.y) / b.height * a.height - MarkY);
        return true;
    }

    void MarkKeys()
    {
        float d = 30 * Time.unscaledDeltaTime;
        MoveMark(
            (Input.GetKey(KeyCode.D) ? d : 0) - (Input.GetKey(KeyCode.A) ? d : 0),
            (Input.GetKey(KeyCode.S) ? d : 0) - (Input.GetKey(KeyCode.W) ? d : 0)
        );
    }

    /// <summary>La celda más cercana en la que se cabe de pie: ni roca, ni puertas, ni agua, ni muebles. Las secretas no cuentan, ni la salida, que acabaría el nivel.</summary>
    static bool Landing(World w, float mx, float my, out float x, out float y)
    {
        float best = float.MaxValue;
        x = y = 0;
        for (int cy = 0; cy < w.H; cy++)
        for (int cx = 0; cx < w.W; cx++)
        {
            float d = new Vector2(cx + 0.5f - mx, cy + 0.5f - my).sqrMagnitude;
            int k = w.CellSect(cx, cy);
            if (d >= best || k < 0)
                continue;
            var s = w.Sectors[k];
            if (s.Lotag is >= 1 and <= 5 || s.Depth > 0 || s.Floor - s.Ceil < EyeHeight + 1024)
                continue;
            float px = (cx + 0.5f) * World.Cell,
                py = (cy + 0.5f) * World.Cell;
            if (
                w.Sprites.Exists(o =>
                    (o.Cstat & 1) != 0 && !o.Dead && Mathf.Abs(px - o.X) < Half + o.BoxX && Mathf.Abs(py - o.Y) < Half + o.BoxY
                )
            )
                continue;
            best = d;
            x = px;
            y = py;
        }
        return best < float.MaxValue;
    }

    /// <summary>Al nivel que se está viendo, junto a la marca, o a la escena final. Ir a otro nivel lo empieza de nuevo.</summary>
    void Teleport()
    {
        if (SeenEnding)
        {
            StartEnding();
            return;
        }
        float mx = MarkX,
            my = MarkY,
            ang = Ang;
        if (Health <= 0)
            Health = 100;
        if (SeenLevel != Level)
        {
            StartLevel(SeenLevel);
            StopWake(); // sin la escena del ataúd
            ang = W.StartAng;
        }
        else
            Resume();
        PlacePlayer();
        if (Landing(W, mx, my, out float x, out float y))
        {
            X = oldX = x;
            Y = oldY = y;
            Sect = W.SectAt(x, y);
            Z = oldZ = Here.Floor - Eye;
            hiz = Here.Ceil;
            loz = Here.Floor;
        }
        Ang = ang;
        standOn = null;
        K = default;
        view.Dirty = true;
        sfx.Play("POWERUP");
        Say(LevelNames[Level]);
    }
}
