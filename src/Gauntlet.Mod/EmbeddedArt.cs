using System;
using System.IO;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal static class EmbeddedArt
    {
        internal static Texture2D Load(string resource)
        {
            using (var input = typeof(EmbeddedArt).Assembly.GetManifestResourceStream(resource))
            using (var bytes = new MemoryStream())
            {
                if (input == null) throw new InvalidOperationException("Missing artwork " + resource);
                input.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                if (texture.LoadImage(bytes.ToArray())) return texture;
                UnityEngine.Object.Destroy(texture);
                throw new InvalidOperationException("Cannot decode artwork " + resource);
            }
        }
    }
}
