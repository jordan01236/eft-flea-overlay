using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace TarkovOverlay
{
    // Files that are part of the program, so that they work without internet. The scripts in tools make them
    internal static class LocalData
    {
        public static byte[] Read(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
            }
        }

        public static byte[] Unpack(byte[] data, int start, int length)
        {
            using (DeflateStream z = new DeflateStream(new MemoryStream(data, start, length), CompressionMode.Decompress))
            using (MemoryStream ms = new MemoryStream()) { z.CopyTo(ms); return ms.ToArray(); }
        }
    }
}
