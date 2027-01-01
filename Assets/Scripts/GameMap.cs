using UnityEngine;

/// <summary>El mapa grande del menú de pausa y, en modo desarrollador, los viajes a cualquier sitio de cualquier nivel.</summary>
public sealed partial class Game
{
    /// <summary>Lo que sobra a cada lado del lienzo de 320x200 en una pantalla ancha: también se aprovecha.</summary>
    static float MapSide => Mathf.Min((Screen.width / Mathf.Min(Screen.width, Screen.height * 4 / 3f) - 1) * 160, 70);

    /// <summary>El centro del panel, a la derecha del mapa.</summary>
    public static int MapMid => (int)(320 + MapSide - 61);
    public int SeenLevel; // el nivel que se enseña
    public World SeenWorld;
    public MiniMap SeenMap;
    public float MarkX,
        MarkY; // la marca que se mueve por el mapa, en celdas
    public int TargetLevel = -1; // el nivel del destino fijado; -1: no hay
    public float TargetX,
        TargetY; // en celdas

    /// <summary>La marca está sobre el destino ya fijado: la opción lo quita.</summary>
    public bool OnTarget => TargetLevel == SeenLevel && Mathf.Abs(TargetX - MarkX) < 1 && Mathf.Abs(TargetY - MarkY) < 1;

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

    /// <summary>El hueco del mapa en el lienzo de 320x200, sin deformarlo.</summary>
    public Rect MapBox
    {
        get
        {
            float sh = Screen.height,
                wide = sh / 200 / (Mathf.Min(Screen.width, sh * 4 / 3) / 320); // lo que mide en x un punto de y
            const float H = 156;
            float x0 = 6 - MapSide,
                room = MapMid - 61 - x0;
            var a = SeenMap.Area;
            float k = Mathf.Min(H / a.height, room / (a.width * wide)),
                w = a.width * k * wide,
                h = a.height * k;
            return new Rect(x0 + (room - w) / 2, 6 + (H - h) / 2, w, h);
        }
    }

    void SeeLevel(int n)
    {
        DropSeen();
        SeenLevel = n;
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

    public void MoveMark(float dx, float dy)
    {
        var a = SeenMap.Area;
        MarkX = Mathf.Clamp(MarkX + dx, a.xMin, a.xMax - 0.01f);
        MarkY = Mathf.Clamp(MarkY + dy, a.yMin, a.yMax - 0.01f);
    }

    /// <summary>Un clic en el mapa, en el lienzo de 320x200: pone ahí la marca.</summary>
    bool MarkWith(float x, float y)
    {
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

    /// <summary>Al nivel que se está viendo, junto a la marca. Ir a otro nivel lo empieza de nuevo.</summary>
    void Teleport()
    {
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
