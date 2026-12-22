using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class VOrman
{
    public static void IsikListele()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var onceki = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
        try
        {
            foreach (var l in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)))
                sb.AppendLine($"isik {l.name} tip={l.type} aktif={l.isActiveAndEnabled} yogunluk={l.intensity} renk={l.color} sicaklik={l.colorTemperature}/{l.useColorTemperature} rot={l.transform.eulerAngles} golge={l.shadows} yol={Yol(l.transform)}");
            sb.AppendLine($"skybox={(RenderSettings.skybox ? RenderSettings.skybox.name + " shader=" + RenderSettings.skybox.shader.name : "-")} sun={(RenderSettings.sun ? RenderSettings.sun.name : "-")}");
            if (RenderSettings.skybox) { var m = RenderSettings.skybox; var sh = m.shader; for (int i = 0; i < sh.GetPropertyCount(); i++) sb.AppendLine($"   sky {sh.GetPropertyName(i)} {sh.GetPropertyType(i)} = {(sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Color ? m.GetColor(sh.GetPropertyName(i)).ToString() : sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(sh.GetPropertyName(i)) ? m.GetTexture(sh.GetPropertyName(i)).name : "-") : sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(sh.GetPropertyName(i)).ToString() : m.GetFloat(sh.GetPropertyName(i)).ToString())}"); }
            sb.AppendLine($"ambient mode={RenderSettings.ambientMode} yog={RenderSettings.ambientIntensity} sky={RenderSettings.ambientSkyColor} eq={RenderSettings.ambientEquatorColor} gr={RenderSettings.ambientGroundColor} refl={RenderSettings.defaultReflectionMode}/{RenderSettings.reflectionIntensity}");
            sb.AppendLine($"fog={RenderSettings.fog} mod={RenderSettings.fogMode} renk={RenderSettings.fogColor} yog={RenderSettings.fogDensity} bas={RenderSettings.fogStartDistance} son={RenderSettings.fogEndDistance}");
            foreach (var v in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Volume>(true)))
            {
                sb.AppendLine($"volume {v.name} global={v.isGlobal} profil={(v.sharedProfile ? AssetDatabase.GetAssetPath(v.sharedProfile) : "-")}");
                if (v.sharedProfile) foreach (var c in v.sharedProfile.components) sb.AppendLine($"   {c.GetType().Name} aktif={c.active} " + string.Join(" ", c.parameters.Select((p, i) => p.overrideState ? $"{c.GetType().GetFields()[i].Name}={p.GetType().GetProperty("value")?.GetValue(p)}" : null).Where(x => x != null)));
            }
            foreach (var g in sc.GetRootGameObjects()) sb.AppendLine("kok " + g.name + " [" + string.Join(",", g.GetComponents<Component>().Select(c => c.GetType().Name)) + "] cocuk=" + string.Join(",", g.transform.Cast<Transform>().Take(6).Select(t => t.name)));
            var lm = Lightmapping.lightingSettings; sb.AppendLine($"lighting baked={lm?.bakedGI} realtime={lm?.realtimeGI} lightmap sayisi={LightmapSettings.lightmaps.Length}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (onceki.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(onceki); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
    static string Yol(Transform t) => t.parent ? Yol(t.parent) + "/" + t.name : t.name;
}
