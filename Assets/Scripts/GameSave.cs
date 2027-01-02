using System;
using System.IO;
using UnityEngine;

/// <summary>Cinco partidas guardadas, con el nivel tal como está: puertas, cofres, enemigos, proyectiles y jugador.</summary>
public sealed partial class Game
{
    public const int NumSlots = 5;

    // FSU3 lleva la huella del mapa; FSU2, no: se carga sin comprobarla. Las de los mapas pequeños (FSU1) ya no sirven
    const int SaveMagic = 0x33555346,
        SaveMagicNoPrint = 0x32555346;
    public static string SaveDir;

    static string SlotFile(int n) => Path.Combine(SaveDir ?? Application.persistentDataPath, $"fort{n + 1}.sav");

    /// <summary>El mismo recorrido sirve para escribir y para leer.</summary>
    sealed class Io
    {
        public BinaryWriter W;
        public BinaryReader R;

        public void V(ref int v)
        {
            if (W != null)
                W.Write(v);
            else
                v = R.ReadInt32();
        }

        public void V(ref float v)
        {
            if (W != null)
                W.Write(v);
            else
                v = R.ReadSingle();
        }

        public void V(ref bool v)
        {
            if (W != null)
                W.Write(v);
            else
                v = R.ReadBoolean();
        }

        public void V(int[] a)
        {
            for (int i = 0; i < a.Length; i++)
                V(ref a[i]);
        }

        public void V(float[] a)
        {
            for (int i = 0; i < a.Length; i++)
                V(ref a[i]);
        }

        public void V(bool[] a)
        {
            for (int i = 0; i < a.Length; i++)
                V(ref a[i]);
        }
    }

    /// <summary>Lee el principio de una partida; falso si no es una partida que se pueda leer.</summary>
    static bool ReadHeader(BinaryReader r, out int level, out int clock, out bool mapChanged)
    {
        level = clock = 0;
        mapChanged = false;
        int magic = r.ReadInt32();
        if (magic != SaveMagic && magic != SaveMagicNoPrint)
            return false;
        level = r.ReadInt32();
        if (level < 0 || level >= files.Length)
            return false;
        clock = r.ReadInt32();
        if (magic == SaveMagic)
            mapChanged = r.ReadUInt32() != World.PrintOf(files[level]);
        return true;
    }

    /// <summary>Lo que se ve de una partida guardada sin cargarla.</summary>
    public sealed class Saved
    {
        public int Level,
            Clock;
        public bool Changed; // con otra versión del mapa: sus puertas, paredes y objetos ya no casarían con los de ahora
        public DateTime When;
        public Texture2D Picture; // lo que se veía; null en las que no la tienen
    }

    byte[] picture; // lo que se veía al abrir la pausa, en JPG

    static string PictureFile(int n) => Path.ChangeExtension(SlotFile(n), ".jpg");

    void ReadSlots()
    {
        for (int i = 0; i < NumSlots; i++)
        {
            if (Slots[i]?.Picture != null)
                UnityEngine.Object.Destroy(Slots[i].Picture);
            Slots[i] = ReadSlot(i);
        }
    }

    static Saved ReadSlot(int n)
    {
        var s = new Saved();
        try
        {
            using var r = new BinaryReader(File.OpenRead(SlotFile(n)));
            if (!ReadHeader(r, out s.Level, out s.Clock, out s.Changed))
                return null;
            s.When = File.GetLastWriteTime(SlotFile(n));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            return null;
        }
        try
        {
            if (File.Exists(PictureFile(n)))
            {
                s.Picture = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
                s.Picture.LoadImage(File.ReadAllBytes(PictureFile(n)), true);
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning(e.Message);
        }
        return s;
    }

    /// <summary>La foto es un adorno: si no se puede guardar, la partida vale igual.</summary>
    void SavePicture(int n)
    {
        try
        {
            if (picture != null)
                File.WriteAllBytes(PictureFile(n), picture);
            else
                File.Delete(PictureFile(n));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning(e.Message);
        }
    }

    public bool SaveGame(int n)
    {
        string file = SlotFile(n),
            tmp = file + ".tmp";
        try
        {
            Flush();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using (var w = new BinaryWriter(File.Create(tmp)))
            {
                w.Write(SaveMagic);
                w.Write(Level);
                w.Write(LevelClock);
                w.Write(W.Print);
                StateIO(new Io { W = w });
            }
            if (File.Exists(file))
                File.Delete(file);
            File.Move(tmp, file);
            SavePicture(n);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning(e.Message);
            return false;
        }
    }

    public bool LoadGame(int n)
    {
        try
        {
            using var r = new BinaryReader(File.OpenRead(SlotFile(n)));
            if (!ReadHeader(r, out int level, out _, out bool mapChanged) || mapChanged)
                return false;
            LoadMap(level);
            born.Clear();
            var ceil = Array.ConvertAll(W.Sectors, s => s.Ceil);
            StateIO(new Io { R = r });
            W.FixCeilings(ceil);
            W.Solidify();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogWarning(e.Message);
            return false;
        }
        oldX = X;
        oldY = Y;
        oldZ = Z;
        fvel = svel = stepDist = 0;
        standOn = null;
        hiz = Here.Ceil;
        loz = Here.Floor;
        Air = AirMax;
        Swimming = Underwater = leaping = jumpReq = false;
        TeslaBolt = 0;
        K = default;
        view.Dirty = true;
        BeginPlay();
        Say("PARTIDA CARGADA: " + LevelNames[Level]);
        return true;
    }

    void StateIO(Io io)
    {
        foreach (var s in W.Sectors)
        {
            io.V(ref s.Ceil);
            io.V(ref s.Floor);
            io.V(ref s.Lotag);
        }
        foreach (var w in W.Walls)
            io.V(ref w.Pic);
        io.V(doorTime);
        io.V(doorGoal);
        io.V(doorVel);

        int n = W.Sprites.Count;
        io.V(ref n);
        if (n < 0 || n > 65536)
            throw new IOException("Partida estropeada");
        if (io.R != null)
        {
            W.Sprites.Clear();
            for (int i = 0; i < n; i++)
                W.Sprites.Add(new Spr());
        }
        foreach (var s in W.Sprites)
        {
            io.V(ref s.X);
            io.V(ref s.Y);
            io.V(ref s.Z);
            io.V(ref s.Ang);
            io.V(ref s.VX);
            io.V(ref s.VY);
            io.V(ref s.VZ);
            io.V(ref s.Cstat);
            io.V(ref s.Pic);
            io.V(ref s.Shade);
            io.V(ref s.Clip);
            io.V(ref s.Rep);
            io.V(ref s.Sect);
            io.V(ref s.Lotag);
            int stat = (int)s.Stat,
                owner = s.Owner == null ? -1 : W.Sprites.IndexOf(s.Owner);
            io.V(ref stat);
            io.V(ref owner);
            s.Stat = (Stat)stat;
            s.Owner = owner >= 0 && owner < n ? W.Sprites[owner] : null;
            io.V(ref s.Dead);
            io.V(ref s.Hp);
            io.V(ref s.Timer);
            io.V(ref s.State);
            io.V(ref s.Cool);
            io.V(ref s.Type);
            io.V(ref s.Burst);
        }
        int boss = Boss == null ? -1 : W.Sprites.IndexOf(Boss);
        io.V(ref boss);
        Boss = boss >= 0 && boss < n ? W.Sprites[boss] : null;
        io.V(ref BossAwake);
        io.V(ref BossDead);

        io.V(ref X);
        io.V(ref Y);
        io.V(ref Z);
        io.V(ref Ang);
        io.V(ref Pitch);
        io.V(ref Eye);
        io.V(ref hvel);
        io.V(ref Sect);
        io.V(ref Health);
        io.V(ref Armor);
        io.V(ref Lives);
        io.V(ref Score);
        io.V(ref nextLife);
        io.V(ref deadTime);
        io.V(ref Pieces);
        io.V(ref Kills);
        io.V(ref NumEnemies);
        io.V(ref Secrets);
        io.V(ref NumSecrets);
        io.V(ref LevelClock);
        io.V(ref FireTime);
        io.V(ref ReloadTime);
        io.V(ref Raise);
        io.V(ref PainFlash);
        io.V(ref DoubleTime);
        io.V(Have);
        io.V(Mag);
        io.V(Ammo);
        io.V(ref Weapon);
        if (Sect < 0 || Sect >= W.Sectors.Length || Weapon < 1 || Weapon > 9)
            throw new IOException("Partida estropeada");
        // va al final: las partidas guardadas antes de existir este dato no lo traen
        if (io.R != null && io.R.BaseStream.Position >= io.R.BaseStream.Length)
            UsedMouse = false;
        else
            io.V(ref UsedMouse);
        // y estos, detrás, por lo mismo
        if (io.R != null && io.R.BaseStream.Position >= io.R.BaseStream.Length)
            CloakTime = MirrorTime = 0;
        else
        {
            io.V(ref CloakTime);
            io.V(ref MirrorTime);
        }
        if (io.R != null)
            mouseMoved = 0;
    }
}
