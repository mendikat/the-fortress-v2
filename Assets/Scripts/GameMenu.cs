using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Los menús, dentro de la capucha del monje: el principal, el de pausa, los volúmenes, los controles y las partidas.</summary>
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
    public readonly string[] Slots = new string[NumSlots]; // null: vacía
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

    public const int SliderX = 100,
        SliderW = 120; // la barra de la sensibilidad, en el lienzo de 320x200

    public string[] MenuItems =>
        Menu switch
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
            Page.Map => DevMode
                ? new[] { "NIVEL " + (SeenLevel + 1), "TELETRANSPORTAR", TargetItem, "VOLVER" }
                : new[] { TargetItem, "VOLVER" },
            Page.Records => new[] { "VOLVER" },
            Page.Load or Page.Save => Slots,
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

    /// <summary>El borde de arriba de cada opción.</summary>
    public int RowY(int i) =>
        Menu switch
        {
            Page.Main => 55 + i * 15,
            Page.Records => 154,
            Page.Pause => 51 + i * 13,
            Page.Map => (DevMode ? 105 : 116) + i * 10,
            Page.Volume => 56 + i * 40,
            Page.Controls => i == 0 ? 54
            : i == 1 ? 93
            : 151,
            _ => 62 + i * 16,
        };

    int RowH(int i) =>
        Menu switch
        {
            Page.Main => 15,
            Page.Records => 14,
            Page.Pause => 13,
            Page.Map => 10,
            Page.Volume => i < 2 ? 36 : 14,
            Page.Controls => i == 0 ? 36 : 14,
            _ => 16,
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
            for (int i = 0; i < NumSlots; i++)
                Slots[i] = SlotText(i);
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
            SeeLevel((SeenLevel + d + files.Length) % files.Length);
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
            sfx.Song("ORGANO.RAW", 170);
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
                else if (item == 2)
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
                if (MapChanged(Sel))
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
            float sw = Screen.width,
                sh = Screen.height,
                w = Mathf.Min(sw, sh * 4 / 3);
            var m = Input.mousePosition;
            if (Time.unscaledTime < still)
                lastMouse = m;
            Pointer(
                (m.x - (sw - w) / 2) * 320 / w,
                (sh - m.y) * 200 / sh,
                m != lastMouse,
                Input.GetMouseButtonDown(0),
                Input.GetMouseButton(0)
            );
            lastMouse = m;
        }
    }

    /// <summary>El puntero en el lienzo de 320x200: señala, pulsa y arrastra la barra de la sensibilidad y las velas.</summary>
    public void Pointer(float x, float y, bool moved, bool click, bool held)
    {
        if (!held)
            dragging = false;
        if (!dragging)
        {
            if (!moved && !click)
                return;
            if (Menu == Page.Map && click && MarkWith(x, y))
                return;
            float x0 = Menu == Page.Map ? MapMid - 59 : 60,
                x1 = Menu == Page.Map ? MapMid + 59 : 260;
            int hit = -1;
            for (int i = 0; i < MenuItems.Length; i++)
                if (x > x0 && x < x1 && y >= RowY(i) - 2 && y < RowY(i) - 2 + RowH(i))
                    hit = i;
            if (hit < 0)
                return;
            Sel = hit;
            if (!click)
                return;
            if (Menu == Page.Map && DevMode && Sel == 0) // a cada lado, su flecha
            {
                Change(x < (x0 + x1) / 2 ? -1 : 1);
                return;
            }
            bool bar = (Menu == Page.Controls && Sel == 0) || (Menu == Page.Volume && Sel < 2);
            if (!bar)
            {
                Navigate(Nav.Ok);
                return;
            }
            if (y < RowY(Sel) + 11)
                return; // en el rótulo no hay nada que arrastrar
            dragging = true;
        }
        if (Menu == Page.Controls)
            Options.Sens = Mathf.Clamp(1 + Mathf.RoundToInt((x - SliderX) * (Options.MaxSens - 1) / SliderW), 1, Options.MaxSens);
        else
        {
            int v = Mathf.Clamp(Mathf.CeilToInt((x - 98) / 12), 0, Options.MaxVol);
            if (v != (Sel == 0 ? Options.Effects : Options.Music))
                SetVolume(Sel, v);
        }
    }
}
