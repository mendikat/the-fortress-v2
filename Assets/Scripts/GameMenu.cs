using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Los menús: el principal, el de pausa, los volúmenes, los controles y las partidas.</summary>
public sealed partial class Game
{
    public enum Page
    {
        None,
        Main,
        Pause,
        Volume,
        Controls,
        Load,
        Save,
        Records,
        Map,
    }

    public enum Nav
    {
        Up,
        Down,
        Left,
        Right,
        Ok,
        Back,
    }

    public Page Menu;
    public int Sel;
    readonly Stack<(Page page, int sel)> back = new Stack<(Page, int)>();
    public readonly Saved[] Slots = new Saved[NumSlots]; // null: vacía
    public bool DevMode;

    // un aviso al pie del menú
    public string Notice = "";
    public float NoticeUntil;

    void Warn(string s)
    {
        Notice = s;
        NoticeUntil = Time.unscaledTime + 3;
    }

    bool dragging,
        preview,
        waitFire;

    // recién abierto un menú, el ratón quieto no elige: solo cuenta si se mueve después
    Vector3 lastMouse;
    float still;

    public string[] MenuItems => Items(Menu);

    public string[] Items(Page page) =>
        page switch
        {
            Page.Main => new[]
            {
                "NUEVA PARTIDA",
                "CARGAR PARTIDA",
                "GUARDAR PARTIDA",
                "VOLUMEN",
                "SENSIBILIDAD Y TECLAS",
                "RÉCORDS",
                "SALIR",
            },
            Page.Pause => new[]
            {
                "CONTINUAR",
                "MAPA",
                "GUARDAR PARTIDA",
                "CARGAR PARTIDA",
                "VOLUMEN",
                "SENSIBILIDAD Y TECLAS",
                "DESARROLLADOR: " + (DevMode ? "SÍ" : "NO"),
                "ABANDONAR",
            },
            Page.Volume => new[] { "EFECTOS", "MÚSICA", "VOLVER" },
            Page.Controls => new[] { "SENSIBILIDAD", "TECLAS: " + (Options.Classic ? "CLÁSICAS" : "ESTÁNDAR"), "VOLVER" },
            Page.Map => SeenEnding ? new[] { "FINAL", "TELETRANSPORTAR", "VOLVER" }
            : DevMode ? new[] { "NIVEL " + (SeenLevel + 1), "TELETRANSPORTAR", TargetItem, "VOLVER" }
            : new[] { TargetItem, "VOLVER" },
            Page.Records => new[] { "VOLVER" },
            Page.Load or Page.Save => Array.ConvertAll(Slots, s => s == null ? null : LevelNames[s.Level]),
            _ => Array.Empty<string>(),
        };
    string TargetItem => OnTarget ? "QUITAR DESTINO" : "FIJAR DESTINO";

    public string MenuTitle =>
        Menu switch
        {
            Page.Main => "THE FORTRESS",
            Page.Pause => "PAUSA",
            Page.Volume => "VOLUMEN",
            Page.Controls => "CONTROLES",
            Page.Load => "CARGAR PARTIDA",
            Page.Records => "RÉCORDS",
            Page.Map => "MAPA",
            _ => "GUARDAR PARTIDA",
        };

    /// <summary>Lo que hace la opción elegida, para el pie.</summary>
    public string Hint =>
        (Menu, Sel) switch
        {
            (Page.Main, 0) => "DESPIERTA EN LAS MAZMORRAS Y ESCAPA",
            (Page.Main, 1) or (Page.Pause, 3) => "VUELVE A UNA PARTIDA GUARDADA",
            (Page.Main, 2) => Suspended ? "GUARDA LA PARTIDA QUE HAS DEJADO" : "NO HAY NINGUNA PARTIDA EN CURSO",
            (Page.Main, 3) or (Page.Pause, 4) => "EFECTOS Y MÚSICA",
            (Page.Main, 4) or (Page.Pause, 5) => "EL RATÓN Y EL TECLADO, A TU GUSTO",
            (Page.Main, 5) => "LAS MEJORES FUGAS",
            (Page.Main, 6) => "CIERRA EL JUEGO",
            (Page.Pause, 0) => "DE VUELTA A LA FORTALEZA",
            (Page.Pause, 1) => "EL PLANO DEL NIVEL Y TU DESTINO",
            (Page.Pause, 2) => Health > 0 ? "GUARDA LA PARTIDA TAL COMO ESTÁ" : "NO SE PUEDE GUARDAR ESTANDO MUERTO",
            (Page.Pause, 6) => "TODAS LAS ARMAS E INVENCIBLE",
            (Page.Pause, 7) => "DEJA LA PARTIDA Y VUELVE AL PRINCIPIO",
            (Page.Load, _) => Slots[Sel] == null ? "ESTA RANURA ESTÁ VACÍA"
            : Slots[Sel].Changed ? "ES DE OTRA VERSIÓN DEL MAPA: YA NO SIRVE"
            : "SIGUE DONDE LO DEJASTE",
            (Page.Save, _) => Slots[Sel] == null ? "GUARDA AQUÍ LA PARTIDA" : "SUSTITUYE LA PARTIDA DE ESTA RANURA",
            (Page.Controls, 0) => "LO RÁPIDO QUE GIRA LA MIRADA",
            (Page.Controls, 1) => "LAS DE AHORA O LAS DEL JUEGO DE MS-DOS",
            (Page.Volume, 0) => "ARMAS, MONSTRUOS, VIENTO Y TRUENOS",
            (Page.Volume, 1) => "EL ÓRGANO Y LA CANCIÓN DEL FINAL",
            _ => "",
        };

    /// <summary>¿Se puede usar ahora? Las que no, se ven apagadas.</summary>
    public bool Usable(Page page, int i) =>
        page switch
        {
            Page.Main => i != 2 || Suspended,
            Page.Pause => i != 2 || Health > 0,
            Page.Load => Slots[i] != null && !Slots[i].Changed,
            _ => true,
        };

    public void Open(Page p)
    {
        if (Menu != Page.None)
            back.Push((Menu, Sel));
        Menu = p;
        Sel = 0;
        dragging = false;
        NoticeUntil = 0;
        still = Time.unscaledTime + 0.15f;
        if (p == Page.Load || p == Page.Save)
            ReadSlots();
        if (p == Page.Map)
            SeeLevel(Level);
    }

    void Back()
    {
        if (Menu == Page.Volume || Menu == Page.Controls)
            Options.Save();
        DropSeen();
        if (preview)
        {
            preview = false;
            sfx.StopSong();
        }
        dragging = false;
        if (back.Count > 0)
        {
            (Menu, Sel) = back.Pop();
            return;
        }
        bool pause = Menu == Page.Pause;
        Menu = Page.None;
        if (pause)
            Resume();
    }

    void CloseMenu()
    {
        DropSeen();
        Menu = Page.None;
        back.Clear();
        dragging = false;
        preview = false;
    }

    public void PauseGame()
    {
        State = Mode.Pause;
        sfx.Tesla(false);
        Lock(false);
        picture = Hd.Snap();
        CloseMenu();
        Open(Page.Pause);
    }

    void Resume()
    {
        CloseMenu();
        State = Mode.Play;
        waitFire = true;
        Lock(true);
    }

    public void Navigate(Nav n)
    {
        int count = MenuItems.Length;
        if (count == 0)
            return;
        switch (n)
        {
            case Nav.Up:
                Sel = (Sel + count - 1) % count;
                break;
            case Nav.Down:
                Sel = (Sel + 1) % count;
                break;
            case Nav.Back:
                Back();
                break;
            case Nav.Left:
            case Nav.Right:
                Change(n == Nav.Left ? -1 : 1);
                break;
            case Nav.Ok:
                Activate();
                break;
        }
    }

    void Change(int d)
    {
        if (Menu == Page.Volume && Sel < 2)
            SetVolume(Sel, (Sel == 0 ? Options.Effects : Options.Music) + d);
        else if (Menu == Page.Controls && Sel == 0)
            Options.Sens = Mathf.Clamp(Options.Sens + d, 1, Options.MaxSens);
        else if (Menu == Page.Controls && Sel == 1)
            Options.Classic = !Options.Classic;
        else if (Menu == Page.Map && DevMode && Sel == 0)
            SeeLevel((SeenLevel + d + files.Length + 1) % (files.Length + 1));
    }

    void SetVolume(int which, int v)
    {
        v = Mathf.Clamp(v, 0, Options.MaxVol);
        if (which == 0)
        {
            Options.Effects = v;
            sfx.Volumes();
            sfx.Play("XBOW");
            return;
        }
        Options.Music = v;
        sfx.Volumes();
        // pasado el primer minuto no suena nada: una muestra
        if (!sfx.SongOn)
        {
            sfx.Song("ORGAN.RAW", 170);
            preview = true;
        }
    }

    void Activate()
    {
        switch (Menu)
        {
            case Page.Main:
                if (Sel == 0)
                    NewGame();
                else if (Sel == 1)
                    Open(Page.Load);
                else if (Sel == 2)
                {
                    if (Suspended)
                        Open(Page.Save);
                    else
                    {
                        sfx.Play("LOCKED");
                        Warn("NO HAY NINGUNA PARTIDA EN CURSO");
                    }
                }
                else if (Sel == 3)
                    Open(Page.Volume);
                else if (Sel == 4)
                    Open(Page.Controls);
                else if (Sel == 5)
                    Open(Page.Records);
                else
                    Application.Quit();
                break;
            case Page.Pause:
                if (Sel == 0)
                    Resume();
                else if (Sel == 1)
                    Open(Page.Map);
                else if (Sel == 2)
                {
                    if (Health > 0)
                        Open(Page.Save);
                    else
                    {
                        sfx.Play("LOCKED");
                        Resume();
                        Say("NO SE PUEDE GUARDAR ESTANDO MUERTO");
                    }
                }
                else if (Sel == 3)
                    Open(Page.Load);
                else if (Sel == 4)
                    Open(Page.Volume);
                else if (Sel == 5)
                    Open(Page.Controls);
                else if (Sel == 6)
                    ToggleDev();
                else
                    ToTitle();
                break;
            case Page.Volume:
                if (Sel == 2)
                    Back();
                break;
            case Page.Controls:
                if (Sel == 1)
                    Change(1);
                else if (Sel == 2)
                    Back();
                break;
            case Page.Records:
                Back();
                break;
            case Page.Map:
                int item = DevMode ? Sel : Sel + 2;
                if (item == 0)
                    Change(1);
                else if (item == 1)
                    Teleport();
                else if (item == 2 && !SeenEnding)
                    SetTarget();
                else
                    Back();
                break;
            case Page.Save:
                bool ok = SaveGame(Sel);
                string s = ok ? $"PARTIDA GUARDADA EN LA RANURA {Sel + 1}" : "NO SE HA PODIDO GUARDAR LA PARTIDA";
                sfx.Play(ok ? "PICKUP" : "LOCKED");
                if (State == Mode.Title)
                {
                    Back();
                    Warn(s);
                }
                else
                {
                    Resume();
                    Say(s);
                }
                break;
            case Page.Load:
                if (Slots[Sel] == null)
                {
                    sfx.Play("LOCKED");
                    break;
                }
                // se avisa sin tocar la partida en curso
                if (Slots[Sel].Changed)
                {
                    sfx.Play("LOCKED");
                    Warn("EL MAPA HA CAMBIADO: YA NO SIRVE");
                    break;
                }
                if (!LoadGame(Sel))
                {
                    Score = 0;
                    ToTitle();
                    sfx.Play("LOCKED");
                }
                break;
        }
    }

    void ToggleDev()
    {
        DevMode = !DevMode;
        if (DevMode)
        {
            AllWeapons();
            if (Health > 0)
                Health = 100;
            Armor = 100;
            sfx.Play("POWERUP");
            Say("MODO DESARROLLADOR: TODAS LAS ARMAS E INVENCIBLE");
        }
        else
        {
            sfx.Play("WEAPON");
            Say("MODO DESARROLLADOR DESACTIVADO");
        }
    }

    // ------------------------------------------------------------------ teclado y ratón
    static bool Down(KeyCode k) => Input.GetKeyDown(k);

    void MenuInput()
    {
        if (Scripted)
            return;
        var (page, sel) = (Menu, Sel);
        ReadMenu();
        if (Menu != page)
            sfx.Tick(Menu != Page.None);
        else if (Sel != sel)
            sfx.Tick(false);
    }

    void ReadMenu()
    {
        if (Menu == Page.Map)
            MarkKeys();
        if (Down(KeyCode.UpArrow))
            Navigate(Nav.Up);
        else if (Down(KeyCode.DownArrow))
            Navigate(Nav.Down);
        else if (Down(KeyCode.LeftArrow))
            Navigate(Nav.Left);
        else if (Down(KeyCode.RightArrow))
            Navigate(Nav.Right);
        else if (Down(KeyCode.Escape))
            Navigate(Nav.Back);
        else if (Enter() || Down(KeyCode.Space))
            Navigate(Nav.Ok);
        else
        {
            if (Menu == Page.Load || Menu == Page.Save)
                for (int i = 0; i < NumSlots; i++)
                    if (Down(KeyCode.Alpha1 + i))
                        Sel = i;
            var m = Input.mousePosition;
            if (Time.unscaledTime < still)
                lastMouse = m;
            Pointer(m.x, Screen.height - m.y, m != lastMouse, Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
            lastMouse = m;
        }
    }

    /// <summary>El puntero, en puntos de la pantalla y desde arriba: señala, pulsa y arrastra las barras.</summary>
    public void Pointer(float x, float y, bool moved, bool click, bool held)
    {
        if (!held)
            dragging = false;
        var at = new Vector2(x, y);
        if (!dragging)
        {
            if (!moved && !click)
                return;
            if (Menu == Page.Map && click && MarkWith(x, y))
                return;
            int hit = -1;
            for (int i = 0; i < MenuItems.Length; i++)
                if (Row(i).Contains(at))
                    hit = i;
            if (hit < 0)
            {
                if (click && Menu != Page.Map)
                    Jump(at);
                return;
            }
            Sel = hit;
            if (!click)
                return;
            if (Menu == Page.Map && DevMode && Sel == 0) // a cada lado, su flecha
            {
                Change(x < Row(0).center.x ? -1 : 1);
                return;
            }
            if (Menu == Page.Controls && Sel == 1)
            {
                if (KeySet(!Options.Classic).Contains(at))
                    Change(1);
                return;
            }
            if (!OnBar)
            {
                Navigate(Nav.Ok);
                return;
            }
            if (y < Bar(Sel).y)
                return; // en el rótulo no hay nada que arrastrar
            dragging = true;
        }
        var b = Bar(Sel);
        float k = (x - b.x) / b.width;
        if (Menu == Page.Controls)
            Options.Sens = Mathf.Clamp(1 + Mathf.RoundToInt(k * (Options.MaxSens - 1)), 1, Options.MaxSens);
        else
        {
            int v = Mathf.Clamp(Mathf.RoundToInt(k * Options.MaxVol), 0, Options.MaxVol);
            if (v != (Sel == 0 ? Options.Effects : Options.Music))
                SetVolume(Sel, v);
        }
    }

    /// <summary>Con una opción abierta, un clic en la lista de la izquierda va directamente a otra.</summary>
    void Jump(Vector2 at)
    {
        var page = NavPage;
        if (Menu == page)
            return;
        for (int i = 0; i < Items(page).Length; i++)
            if (NavRow(i).Contains(at))
            {
                Back();
                if (Menu == Page.None)
                    Open(page);
                Sel = i;
                Activate();
                return;
            }
    }
}
