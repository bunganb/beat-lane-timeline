using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeatLane.Editor
{
    internal static class SampleAudio
    {
        internal static AudioClip Create(string requestedPath)
        {
            const int rate = 22050;
            const int length = rate * 14;
            const int beat = rate / 2;
            string path = AssetDatabase.GenerateUniqueAssetPath(requestedPath.Replace('\\', '/'));
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(new byte[] { 82, 73, 70, 70 });
                writer.Write(36 + length * 2);
                writer.Write(new byte[] { 87, 65, 86, 69, 102, 109, 116, 32 });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new byte[] { 100, 97, 116, 97 });
                writer.Write(length * 2);
                for (int i = 0; i < length; i++)
                {
                    double time = (i % beat) / (double)rate;
                    double accent = i / beat % 4 == 0 ? 1 : 0.55;
                    double attack = Math.Min(time * 350, 1);
                    double sound = Math.Sin(2 * Math.PI * (72 * time + 3 * (1 - Math.Exp(-20 * time)))) *
                        Math.Exp(-24 * time) * accent * attack * 0.55;
                    writer.Write((short)(sound * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
