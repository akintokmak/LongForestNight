using System.IO;
using UnityEditor;
using UnityEngine;

// mp3 -> wav (PCM) dışa aktarım: Unity'nin çözücüsüyle, analiz ve kesim için
public static class VSesCikar
{
    public static string KapiCikar()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ad in new[] { "freesound_community-car-door-closing-and-opening-45512", "freesound_community-closing-car-door-47503" })
        {
            string p = "Assets/Orman/AracSes/" + ad + ".mp3";
            var ai = (AudioImporter)AssetImporter.GetAtPath(p); var s = ai.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.DecompressOnLoad) { s.loadType = AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = s; ai.SaveAndReimport(); }
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); c.LoadAudioData();
            var d = new float[c.samples * c.channels]; c.GetData(d, 0);
            using (var w = new BinaryWriter(File.Create(@"D:\AkinOs\scratch\ses\" + ad + ".wav")))
            {
                int n = d.Length; w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)c.channels); w.Write(c.frequency); w.Write(c.frequency * c.channels * 2); w.Write((short)(c.channels * 2)); w.Write((short)16);
                w.Write("data".ToCharArray()); w.Write(n * 2); foreach (var v in d) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            }
            sb.Append($"{ad}: {c.length:F2}s {c.channels}ch {c.frequency}Hz; ");
        }
        return sb.ToString();
    }
}
