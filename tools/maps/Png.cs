using System.IO.Compression;

namespace Forge;

public static class Png
{
    public static void Save(string path, int w, int h, byte[] rgb)
    {
        var raw = new byte[h * (w * 3 + 1)];
        for (int y = 0; y < h; y++)
            Array.Copy(rgb, y * w * 3, raw, y * (w * 3 + 1) + 1, w * 3);
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true))
            z.Write(raw);
        using var f = File.Create(path);
        f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        static byte[] Big(uint v)
        {
            var b = BitConverter.GetBytes(v);
            Array.Reverse(b);
            return b;
        }
        void Chunk(string type, byte[] data)
        {
            var all = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            uint c = 0xffffffff;
            foreach (var b in all)
            {
                c ^= b;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
            }
            f.Write(Big((uint)data.Length));
            f.Write(all);
            f.Write(Big(~c));
        }
        Chunk("IHDR", Big((uint)w).Concat(Big((uint)h)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray());
        Chunk("IDAT", ms.ToArray());
        Chunk("IEND", Array.Empty<byte>());
    }
}
