using System;
using UnityEngine;

/// <summary>
/// La partida: la misma lógica que game/FORT.C, a 40 movimientos por segundo y en unidades de Build.
/// Este trozo lleva el nivel, las puertas, los objetos y la cámara; el jugador, las armas y los enemigos van aparte.
/// </summary>
public sealed partial class Game : MonoBehaviour
{
    public const int Tps = 40;

    public enum Mode
    {
        Title,
        Play,
        Pause,
        Complete,
        Over,
        Ending,
    }

    static readonly string[] files =
    {
        "DUNGEON.MAP",
        "YARD.MAP",
        "KEEP.MAP",
        "WALLS.MAP",
        "CRYPTS.MAP",
        "GRAVES.MAP",
        "MINES.MAP",
        "LORD.MAP",
    };
    public static readonly string[] LevelNames =
    {
        "NIVEL 1: LAS MAZMORRAS",
        "NIVEL 2: EL PATIO DE ARMAS",
        "NIVEL 3: LA TORRE DEL HOMENAJE",
        "NIVEL 4: LAS MURALLAS",
        "NIVEL 5: LAS CATACUMBAS",
        "NIVEL 6: EL CEMENTERIO",
        "NIVEL 7: LAS MINAS DE HIERRO",
        "NIVEL 8: EL SALÓN DEL SEÑOR",
    };

    // cada nivel encadena varias zonas; el mapa lleva el número de cada una (tools/maps/Zones.cs) y se anuncia al entrar
    static readonly string[] ZoneNames =
    {
        "",
        "LAS MAZMORRAS",
        "EL PATIO DE ARMAS",
        "LA TORRE DEL HOMENAJE",
        "LAS MURALLAS",
        "LAS CATACUMBAS",
        "EL CEMENTERIO",
        "LAS MINAS DE HIERRO",
        "EL SALÓN DEL SEÑOR",
        "LAS ALCANTARILLAS",
        "LA TORRE",
        "LA MANSIÓN",
        "EL CUARTEL",
        "EL MONASTERIO",
        "LA ALDEA",
        "LOS JARDINES",
        "LA ABADÍA EN RUINAS",
        "EL FOSO",
        "LA CANTERA",
        "LAS CAVERNAS",
        "EL LABERINTO DE CRIPTAS",
        "EL PALACIO",
        "LA CÁRCEL REDONDA",
        "EL POZO EN ESPIRAL",
        "EL BOSQUE",
        "LA ARENA",
        "LA GRAN BIBLIOTECA",
        "EL PUERTO",
        "EL GRAN PUENTE",
        "LA CISTERNA",
        "EL ZIGURAT",
        "LA CIÉNAGA",
        "LA CATEDRAL",
        "LA FUNDICIÓN",
        "EL SALÓN DEL AJEDREZ",
        "LA CÁMARA ACORAZADA",
    };

    /// <summary>Las medallas que abren el portón, una en cada cofre del nivel. En el último no hay: lo abre la muerte del jefe.</summary>
    public int NumPieces { get; private set; }

    /// <summary>Por debajo de este tiempo, en segundos, hay puntos extra.</summary>
    public const int ParTime = 1200;
    public const int Cemetery = 5;

    public Mode State = Mode.Title;
    public World W;
    public int Level;
    public MiniMap Map;
    int zone = -1;
    LevelView view;
    Sfx sfx;
    Hud hud;
    Camera cam;

    /// <summary>El castillo de la presentación, que también queda detrás del menú y de los resultados.</summary>
    public TitleStage Stage { get; private set; }

    readonly System.Random rng = new System.Random();
    float acc;
    string broken; // por qué no se puede jugar en este equipo; null si se puede

    public int Lives,
        Score,
        Pieces,
        Kills,
        NumEnemies,
        Secrets,
        NumSecrets,
        LevelClock;
    int nextLife;
    int[] doorTime;
    float[] doorGoal,
        doorVel;
    public string Message = "";
    public float MessageUntil;
    public static long Clock => (long)(Time.time * 280);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Game>() == null)
            new GameObject("The Fortress").AddComponent<Game>();
    }

    void Awake()
    {
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 1;
        QualitySettings.antiAliasing = 0;
        BuildData.Load();
        Options.Load();
        cam = Camera.main;
        if (cam == null)
            cam = new GameObject("Cámara", typeof(AudioListener)) { tag = "MainCamera" }.AddComponent<Camera>();
        if (cam.GetComponent<AudioListener>() == null)
            cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.04f;
        cam.farClipPlane = 200;
        bool test = Array.IndexOf(Environment.GetCommandLineArgs(), "-prueba") >= 0;
        broken = Hd.Load();
        if (broken != null)
        {
            Debug.LogError(broken);
            if (test)
                Application.Quit(1);
            return;
        }
        sfx = gameObject.AddComponent<Sfx>();
        sfx.Init();
        hud = new Hud(this);
        Stage = new TitleStage { Thunder = (vol, pan) => sfx.Thunder(vol, false, pan) };
        if (test)
            gameObject.AddComponent<AutoTest>();
        sfx.Title();
    }

    int R(int n) => rng.Next(n);

    static float Cos(float a) => Mathf.Cos(a * Mathf.PI / 1024);

    static float Sin(float a) => Mathf.Sin(a * Mathf.PI / 1024);

    static float AngleTo(float dx, float dy) => Mathf.Repeat(Mathf.Atan2(dy, dx) * 1024 / Mathf.PI, 2048);

    static float AngDiff(float a) => Mathf.Repeat(a + 1024, 2048) - 1024;

    static float Dist(float dx, float dy) => Mathf.Sqrt(dx * dx + dy * dy);

    public void Say(string s)
    {
        Message = s;
        MessageUntil = Time.time + 3;
    }

    void AddScore(int n)
    {
        Score += n;
        while (Score >= nextLife)
        {
            nextLife += 10000;
            if (Lives < 9 && !UsedMouse)
            {
                Lives++;
                Say("¡VIDA EXTRA!");
            }
        }
    }

    // ------------------------------------------------------------------ partida y niveles
    public void NewGame(int level = 0)
    {
        Lives = 3;
        Score = 0;
        nextLife = 10000;
        TargetLevel = -1;
        Health = 100;
        Armor = 0;
        ResetWeapons();
        if (DevMode)
            AllWeapons();
        StartLevel(level);
    }

    void LoadMap(int n)
    {
        Level = n;
        if (TargetLevel != n)
            TargetLevel = -1;
        Suspended = false;
        StopWake();
        casket = null;
        W = new World(files[n]);
        NumPieces = W.Sprites.FindAll(s => s.Stat == Stat.Chest).Count;
        view?.Dispose();
        view = new LevelView(W);
        Map?.Dispose();
        Map = new MiniMap(W);
        doorTime = new int[W.Sectors.Length];
        doorGoal = new float[W.Sectors.Length];
        doorVel = new float[W.Sectors.Length];
    }

    void BeginPlay()
    {
        CloseMenu();
        scored = false;
        sfx.StopLevel();
        sfx.Level(Here.Sky, LevelClock / (float)Tps);
        zone = -1;
        State = Mode.Play;
        acc = 0;
        Shake = Kick = 0;
        ZapHit = false;
        waitFire = true;
        Lock(true);
    }

    public void StartLevel(int n)
    {
        LoadMap(n);
        Pieces = Kills = NumEnemies = Secrets = NumSecrets = LevelClock = 0;
        DoubleTime = CloakTime = MirrorTime = 0;
        UsedMouse = false;
        mouseMoved = 0;
        foreach (var s in W.Sectors)
            if (s.Lotag == 5)
                NumSecrets++;
        if (n == 0)
            PlaceCasket();
        InitEnemies();
        PlacePlayer();
        Say(LevelNames[n]);
        BeginPlay();
        if (!Scripted)
            Wake();
    }

    public static void Lock(bool on)
    {
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }

    void Update()
    {
        if (broken != null)
        {
            if (Enter() || Down(KeyCode.Escape))
                Application.Quit();
            return;
        }
        switch (State)
        {
            case Mode.Title:
                if (Menu != Page.None)
                {
                    MenuInput();
                    break;
                }
                if (Scripted)
                    break;
                if (Enter() || Input.GetMouseButtonDown(0))
                {
                    Stage.Skip();
                    Open(Page.Main);
                }
                else if (Down(KeyCode.C))
                {
                    Stage.Skip();
                    Open(Page.Load);
                }
                else if (Down(KeyCode.Escape))
                    Application.Quit();
                break;
            case Mode.Play:
                if (Waking)
                {
                    WakeTick();
                    break;
                }
                if (!Scripted && Input.GetKeyDown(KeyCode.Escape))
                {
                    PauseGame();
                    break;
                }
                FrameInput();
                acc = Mathf.Min(acc + Time.deltaTime * Tps, 6);
                while (acc >= 1 && State == Mode.Play)
                {
                    acc--;
                    Tick();
                }
                break;
            case Mode.Pause:
                MenuInput();
                break;
            case Mode.Complete:
                if (!Enter())
                    break;
                if (Level + 1 < files.Length)
                    StartLevel(Level + 1);
                else
                    StartEnding();
                break;
            case Mode.Over:
                if (Enter())
                    ToTitle();
                break;
            case Mode.Ending:
                if (EndingTime >= EndingLength || (EndingTime > 1 && (Enter() || Down(KeyCode.Escape) || Down(KeyCode.Space))))
                    ToTitle();
                break;
        }
    }

    static bool Enter() => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

    void ToTitle()
    {
        if (State != Mode.Title)
            SaveRecord();
        Suspended = State == Mode.Pause && Health > 0;
        CloseMenu();
        State = Mode.Title;
        Lock(false);
        sfx.Title();
        Stage.Skip();
        Open(Page.Main);
    }

    public bool NewRecord,
        Suspended; // Suspended: la partida abandonada sigue ahí y aún se puede guardar
    bool scored; // los puntos ya están en la tabla

    void SaveRecord()
    {
        if (!scored)
        {
            scored = true;
            Options.AddRecord(Score, Level);
        }
    }

    // el final: una barca se aleja en la noche mientras suena MEMORY.RAW (180 s) y pasan los créditos
    public const float EndingLength = 179;
    public float EndingStart; // la prueba automática lo atrasa para saltar adelante
    public float EndingTime => Time.time - EndingStart;
    EndingScene ending;
    EndingScene EndingView => ending ??= new EndingScene();

    public void StartEnding()
    {
        CloseMenu();
        Suspended = false;
        State = Mode.Ending;
        EndingStart = Time.time;
        Lock(true);
        sfx.Ending();
    }

    /// <summary>La escena va a una imagen aparte, en HDR, que luego revela el marcador.</summary>
    void Target(bool show)
    {
        // debajo va la barra de estado
        cam.allowHDR = cam.allowMSAA = show;
        cam.targetTexture = show ? Hd.Scene(Screen.width, Screen.height * 168 / 200) : null;
    }

    public Weather Weather => view?.Hd?.Weather;

    /// <summary>Un trueno; bajo techo se oye apagado.</summary>
    public void Thunder(float vol, bool near, float pan) => sfx.Thunder(vol * (Here.Sky ? 1 : 0.4f) * (Underwater ? 0.4f : 1), near, pan);

    public Color HandLight => view?.Hd != null ? view.Hd.Hand : Color.white;

    /// <summary>El reloj del nivel, sin escalones entre un movimiento y otro.</summary>
    public float SmoothClock => LevelClock + (State == Mode.Play ? Mathf.Clamp01(acc) : 0);

    void LateUpdate()
    {
        if (broken != null)
            return;
        bool show = (State == Mode.Play || State == Mode.Pause) && W != null;
        cam.enabled = true;
        cam.cullingMask = show ? ~0 : 0;
        Target(show);
        if (State == Mode.Ending)
        {
            // por encima de 1440 líneas no se nota y cuesta mucho
            float fit = Mathf.Min(1, 1440f / Screen.height);
            EndingView.Draw(EndingTime, Hd.Scene(Mathf.RoundToInt(Screen.width * fit), Mathf.RoundToInt(Screen.height * fit)));
            Shader.SetGlobalFloat("_FUnder", 0);
            Shader.SetGlobalFloat("_FClock", EndingTime);
        }
        else if (!show)
            Stage.Draw(Time.unscaledDeltaTime);
        if (!show)
            return;
        // la cámara va entre el movimiento anterior y el actual, para que no dé tirones
        float k = State == Mode.Play ? Mathf.Clamp01(acc) : 1,
            a = Ang,
            p = Pitch;
        if (Underwater)
        {
            a += Sin(Clock * 3) * 8;
            p += Sin(Clock * 4 + 600) * 1.2f;
        }
        cam.transform.position = World.Pos(Mathf.Lerp(oldX, X, k), Mathf.Lerp(oldY, Y, k), Mathf.Lerp(oldZ, Z, k));
        float yaw = 90 + a * 360 / 2048;
        if (Shake > 0 && State == Mode.Play) // la sacudida mueve la vista, no la puntería
        {
            float N(float seed) => Mathf.PerlinNoise(Time.time * 24, seed) * 2 - 1;
            p += N(1) * 3.2f * Shake;
            yaw += N(5) * 2.6f * Shake;
            cam.transform.position += new Vector3(N(9), N(13), N(17)) * (0.05f * Shake);
        }
        float back = SmoothKick;
        p += back * back * 4; // el retroceso, igual: al volver a disparar ya se ha pasado
        cam.transform.rotation = Quaternion.Euler(-p, yaw, 0);
        cam.fieldOfView = 60;
        if (Waking)
            yaw = WakeView(cam);
        view.Draw(this, cam, yaw, Clock, k);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (broken == null)
        {
            hud.Draw();
            return;
        }
        // sin los dibujos no hay letras del juego: el aviso va con las de Unity
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontSize = Mathf.Max(Screen.height / 28, 12),
        };
        GUI.Label(new Rect(Screen.width * 0.1f, 0, Screen.width * 0.8f, Screen.height), broken + "\n\nPulsa Esc para salir.", style);
    }

    void Tick()
    {
        LevelClock++;
        foreach (var s in W.Sprites)
        {
            s.OldX = s.X;
            s.OldY = s.Y;
            s.OldZ = s.Z;
            s.Seen = true;
        }
        PlayerTick();
        Doors();
        Covers();
        EnemiesTick();
        Projectiles();
        Effects();
        Pickups();
        ReloadTick();
        if (Health > 0)
        {
            CheckSecret();
            CheckZone();
            CheckTarget();
        }
        W.Sprites.RemoveAll(s => s.Dead);
        if (DevMode)
            ammoMax.CopyTo(Ammo, 0);
        if (FireTime > 0)
            FireTime--;
        if (Raise > 0)
            Raise--;
        if (PainFlash > 0)
            PainFlash--;
        Shake = Shake < 0.01f ? 0 : Shake * 0.9f;
        Kick = Kick < 0.01f ? 0 : Kick * KickFade;
        if (DoubleTime > 0 && --DoubleTime == 0)
            Say("SE ACABÓ EL DOBLADOR");
        if (CloakTime > 0 && --CloakTime == 0)
            Say("VUELVES A SER VISIBLE");
        if (MirrorTime > 0 && --MirrorTime == 0)
            Say("YA NO REBOTAN LAS BALAS");
        if (Health <= 0 && ++deadTime > Tps * 2)
        {
            if (--Lives <= 0)
            {
                NewRecord = Score > Options.Record;
                SaveRecord();
                State = Mode.Over;
                sfx.StopLevel();
                Lock(false);
                return;
            }
            Respawn();
        }
        if (Health > 0 && Here.Lotag == 3)
            Complete();
    }

    public int Bonus,
        KillBonus;

    void Complete()
    {
        Bonus = Mathf.Max(0, (ParTime - LevelClock / Tps) * 2);
        KillBonus = Kills >= NumEnemies ? 500 : 0;
        AddScore(Bonus + KillBonus);
        sfx.StopLevel();
        State = Mode.Complete;
        Lock(false);
    }

    public string ExitText =>
        new[]
        {
            "¡HAS SALIDO DE LAS MAZMORRAS!",
            "¡HAS CRUZADO EL PATIO DE ARMAS!",
            "¡HAS SUBIDO A LO ALTO DE LA TORRE!",
            "¡HAS CRUZADO LAS MURALLAS!",
            "¡HAS SALIDO DE LAS CATACUMBAS!",
            "¡HAS DEJADO ATRÁS EL CEMENTERIO!",
            "¡HAS ATRAVESADO LAS MINAS!",
            "¡HAS VENCIDO AL SEÑOR DE LA FORTALEZA!",
        }[Level];

    // ------------------------------------------------------------------ puertas, cofres y secretos
    void MoveDoor(int k, float goal, float vel)
    {
        doorGoal[k] = goal;
        doorVel[k] = vel;
    }

    void Doors()
    {
        for (int k = 0; k < W.Sectors.Length; k++)
        {
            var s = W.Sectors[k];
            if (doorVel[k] > 0)
            {
                s.Ceil = Mathf.MoveTowards(s.Ceil, doorGoal[k], doorVel[k]);
                view.Dirty = true;
                if (s.Ceil == doorGoal[k])
                    doorVel[k] = 0;
            }
            if (s.Lotag != 1 || doorTime[k] <= 0 || --doorTime[k] > 0)
                continue;
            if (Sect == k || W.Sprites.Exists(o => o.Sect == k && !o.Dead))
            {
                doorTime[k] = Tps;
                continue;
            }
            var w = W.Walls[s.Wall0];
            sfx.At("DOOR", w.X, w.Y, s.Floor);
            MoveDoor(k, s.Floor, 192);
        }
    }

    void Use()
    {
        Spr best = null;
        float bd = 460;
        foreach (var s in W.Sprites)
        {
            if (s.Stat != Stat.Chest || s.Dead)
                continue;
            float d = Dist(s.X - X, s.Y - Y);
            if (d < bd && Mathf.Abs(AngDiff(AngleTo(s.X - X, s.Y - Y) - Ang)) < 360 && Mathf.Abs(s.Z - (Z + Eye)) < 384 * 16)
            {
                best = s;
                bd = d;
            }
        }
        if (best != null)
        {
            OpenChest(best);
            return;
        }
        for (float d = 24; d <= 512; d += 24) // la primera puerta que haya delante, a dos pasos
        {
            int k = W.SectAt(X + Cos(Ang) * d, Y + Sin(Ang) * d);
            if (k < 0)
                return;
            var s = W.Sectors[k];
            float open = s.Floor - s.Hitag * 16;
            if (s.Lotag == 1)
            {
                float goal = doorVel[k] > 0 ? doorGoal[k] : s.Ceil; // abierta o abriéndose: insistir no repite el sonido
                if (goal != open)
                {
                    sfx.Play("DOOR");
                    MoveDoor(k, open, 256);
                }
                doorTime[k] = Tps * 4;
                return;
            }
            if (s.Lotag == 2)
            {
                if (Pieces < NumPieces)
                {
                    sfx.Play("LOCKED");
                    Say(
                        NumPieces - Pieces == 1
                            ? "EL PORTÓN ESTÁ SELLADO: FALTA 1 MEDALLA"
                            : $"EL PORTÓN ESTÁ SELLADO: FALTAN {NumPieces - Pieces} MEDALLAS"
                    );
                }
                else if (Boss != null && !BossDead)
                {
                    sfx.Play("LOCKED");
                    Say("EL SEÑOR DE LA FORTALEZA TE CIERRA EL PASO");
                }
                else if (s.Ceil == s.Floor)
                {
                    sfx.Play("PORTON");
                    MoveDoor(k, open, 128);
                }
                return;
            }
            if (s.Lotag == 4)
            {
                sfx.Play("SECRETDR");
                Uncover(k);
                MoveDoor(k, open, 96);
                s.Lotag = 0;
                return;
            }
        }
    }

    // Lotag de lo que tapa un paso secreto (tools/maps/Secrets.cs): se aparta a un lado o al otro, o se hunde en el suelo
    public const int CoverLeft = 9,
        CoverRight = 10,
        CoverSink = 11;
    const int CoverStep = 6; // unidades por movimiento, lo mismo que sube la pared

    public static bool Covering(Spr s) => s.Stat == Stat.Decor && s.Lotag >= CoverLeft && s.Lotag <= CoverSink;

    /// <summary>Lo que tapa el paso k. Mira hacia la sala: a su espalda está el paso.</summary>
    public Spr CoverOf(int k) => W.Sprites.Find(s => Covering(s) && W.SectAt(s.X - Cos(s.Ang) * 128, s.Y - Sin(s.Ang) * 128) == k);

    public void Uncover(int k)
    {
        var s = CoverOf(k);
        if (s == null)
            return;
        s.State = 1;
        s.Cstat &= ~257;
        if (s.Lotag == CoverSink)
        {
            s.Timer = (int)(s.Height / 16) + 16;
            return;
        }
        float bx = s.X - Cos(s.Ang) * 128,
            by = s.Y - Sin(s.Ang) * 128,
            half = 0; // media anchura del paso
        while (W.SectAt(bx - Sin(s.Ang) * (half + 8), by + Cos(s.Ang) * (half + 8)) == k)
            half += 16;
        s.Timer = (int)(s.HalfWidth + half);
    }

    public void Covers()
    {
        foreach (var s in W.Sprites)
        {
            if (s.Timer <= 0 || !Covering(s))
                continue;
            int d = Math.Min(CoverStep, s.Timer);
            s.Timer -= d;
            if (s.Lotag == CoverSink)
            {
                s.Z += d * 16;
                continue;
            }
            if (s.Lotag == CoverLeft)
                d = -d;
            s.X -= Sin(s.Ang) * d;
            s.Y += Cos(s.Ang) * d;
            if (s.Timer > 0)
                continue;
            s.State = 0; // en su nuevo sitio vuelve a estorbar
            s.Cstat |= 257;
            W.Index();
        }
    }

    void OpenChest(Spr s)
    {
        s.Pic = T.CHEST_OPEN;
        s.Lotag = 0;
        s.Stat = Stat.Decor;
        sfx.Play("CHEST");
        Pieces++;
        int a = wAmmo[Weapon] >= 0 ? wAmmo[Weapon] : 0;
        Ammo[a] = Math.Min(Ammo[a] + 12, ammoMax[a]);
        AddScore(250);
        if (Pieces >= NumPieces)
            UnlockExit();
        else
            Say($"MEDALLA {Pieces} DE {NumPieces}  +12 {ammoName[a]}");
    }

    void UnlockExit()
    {
        sfx.Play("PIECE");
        if (Boss != null && !BossDead)
        {
            Say("¡TODAS LAS MEDALLAS! AHORA, ACABA CON EL SEÑOR DE LA FORTALEZA");
            return;
        }
        foreach (var w in W.Walls)
            if (w.Pic == T.PORTON)
                w.Pic = T.PORTON_OPEN;
        view.Dirty = true;
        Say("¡EL PORTÓN SE HA ABIERTO!");
    }

    void CheckSecret()
    {
        if (Here.Lotag != 5)
            return;
        Here.Lotag = 0;
        Secrets++;
        sfx.Play("SECRET");
        AddScore(500);
        Say($"¡ZONA SECRETA! ({Secrets} DE {NumSecrets})");
    }

    void CheckZone()
    {
        int z = Here.Moves ? 0 : Here.Hitag;
        sfx.Air(Here.Sky);
        if (z <= 0 || z == zone || z >= ZoneNames.Length)
            return;
        if (zone >= 0)
        {
            if (Time.time < MessageUntil)
                return;
            Say(ZoneNames[z]);
        }
        zone = z;
    }

    public const int PickCloak = 6,
        PickMirror = 7; // Lotag de los dos objetos en el mapa
    const int CloakSecs = 20,
        MirrorSecs = 20;

    void Pickups()
    {
        foreach (var s in W.Sprites)
        {
            if (s.Stat != Stat.Pickup || s.Dead || Dist(X - s.X, Y - s.Y) > 200 || Mathf.Abs(Z + Eye - s.Z) > 256 * 16)
                continue;
            int t = s.Lotag;
            if (t == 1 || t == 3)
            {
                if (Health >= 100)
                    continue;
                Health = Math.Min(Health + (t == 1 ? 50 : 75), 100);
                sfx.Play("HEALTH");
                Say(t == 1 ? "POCIÓN: +50 DE VIDA" : "BOTIQUÍN: +75 DE VIDA");
            }
            else if (t == 4)
            {
                if (Armor >= 100)
                    continue;
                Armor = 100;
                sfx.Play("SHIELD");
                Say("¡ESCUDO!");
            }
            else if (t == 5)
            {
                DoubleTime = Tps * 30;
                sfx.Play("POWERUP");
                Say("¡DOBLADOR! DAÑO Y CADENCIA X2");
            }
            else if (t == PickCloak)
            {
                CloakTime = Tps * CloakSecs;
                sfx.Play("POWERUP");
                Say("¡CAPA DE INVISIBILIDAD! NO TE VEN");
            }
            else if (t == PickMirror)
            {
                MirrorTime = Tps * MirrorSecs;
                sfx.Play("POWERUP");
                Say("¡ESPEJO! LAS BALAS REBOTAN");
            }
            else if (t >= 11 && t <= 19)
            {
                int a = wAmmo[t - 10];
                if (Have[t - 10] && Ammo[a] >= ammoMax[a])
                    continue;
                GiveWeapon(t - 10);
                sfx.Play("RELOAD");
            }
            else if (t >= 20 && t < 26)
            {
                int a = t - 20;
                if (Ammo[a] >= ammoMax[a])
                    continue;
                Ammo[a] = Math.Min(Ammo[a] + ammoGive[a], ammoMax[a]);
                sfx.Play("RELOAD");
                Say($"+{ammoGive[a]} {ammoName[a]}");
            }
            else
                continue;
            s.Dead = true;
        }
    }

    // ------------------------------------------------------------------ efectos
    readonly System.Collections.Generic.List<Spr> born = new System.Collections.Generic.List<Spr>();

    Spr Spawn(float x, float y, float z, int pic, Stat stat, int rep)
    {
        int k = W.SectAt(x, y);
        if (k < 0)
            return null;
        var s = new Spr
        {
            X = x,
            Y = y,
            Z = z,
            Pic = pic,
            Stat = stat,
            Rep = rep,
            Sect = k,
            Clip = 16,
            Shade = W.Sectors[k].FloorShade,
        };
        // entra en la lista en cuanto nadie la esté recorriendo
        born.Add(s);
        return s;
    }

    void Flush()
    {
        W.Sprites.AddRange(born);
        born.Clear();
    }

    void Effects()
    {
        Flush();
        foreach (var s in W.Sprites)
        {
            if (s.Stat != Stat.Effect)
                continue;
            // todavía no ha empezado
            if (s.Cool > 0)
            {
                s.Cool--;
                continue;
            }
            if (s.Pic == T.BUBBLE)
            {
                s.Z -= 160;
                s.X += R(8) - 3;
                s.Y += R(8) - 3;
                if (++s.Timer > 90 || s.Z < W.Sectors[s.Sect].WaterZ + 128 || s.Z < W.Sectors[s.Sect].Ceil)
                    s.Dead = true;
                continue;
            }
            int last =
                s.Pic >= T.EXPLO0 && s.Pic <= T.EXPLO5 ? T.EXPLO5
                : s.Pic >= T.BLOOD0 && s.Pic <= T.BLOOD3 ? T.BLOOD3
                : s.Pic >= T.ZAP0 && s.Pic <= T.ZAP3 ? T.ZAP3
                : T.PUFF3;
            if (++s.Timer >= (s.Burst > 0 ? s.Burst : 4))
            {
                s.Timer = 0;
                if (s.Pic >= last)
                {
                    s.Dead = true;
                    continue;
                }
                s.Pic++;
            }
            if (last != T.EXPLO5)
                s.Z -= 48;
        }
    }
}
