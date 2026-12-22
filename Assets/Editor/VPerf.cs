using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal; using UnityEngine.Rendering;
public static partial class VOrman
{
    public static void AgacIncele()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var t = MerkezAraziler(sc)[0]; var td = t.terrainData;
        sb.AppendLine($"arazi {t.name} treeDistance={t.treeDistance} billboard={t.treeBillboardDistance} crossFade={t.treeCrossFadeLength} maxMesh={t.treeMaximumFullLODCount} detailDist={t.detailObjectDistance} detailDens={t.detailObjectDensity} pixelErr={t.heightmapPixelError} basemap={t.basemapDistance} instanced={t.drawInstanced} shadow={t.shadowCastingMode} lodBias={QualitySettings.lodBias}");
        foreach (var p in td.treePrototypes)
        {
            var g = p.prefab; var lg = g.GetComponent<LODGroup>();
            int tri(Renderer r) { var mf = r.GetComponent<MeshFilter>(); return mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : (r is BillboardRenderer ? 2 : 0); }
            sb.Append($"agac {g.name} lodgroup={(lg ? lg.GetLODs().Length : 0)} ");
            if (lg) foreach (var l in lg.GetLODs()) sb.Append($"[{l.screenRelativeTransitionHeight:F2}: {string.Join("+", l.renderers.Where(r => r).Select(r => r.GetType().Name + ":" + tri(r) + ":" + string.Join("/", r.sharedMaterials.Select(m => m ? m.shader.name : "-"))))}] ");
            else sb.Append(string.Join(",", g.GetComponentsInChildren<Renderer>().Select(r => r.GetType().Name + ":" + tri(r))));
            sb.AppendLine();
        }
        foreach (var d in td.detailPrototypes) sb.AppendLine($"detay {(d.prototype ? d.prototype.name : d.prototypeTexture?.name)} mesh={d.usePrototypeMesh} instanced={d.useInstancing} mode={d.renderMode} min={d.minWidth}-{d.maxWidth}");
        var rp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        for (int i = 0; i < QualitySettings.names.Length; i++) { var a = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset; if (a) sb.AppendLine($"kalite {QualitySettings.names[i]}: olcek={a.renderScale} upscale={a.upscalingFilter} golgeMes={a.shadowDistance} kaskad={a.shadowCascadeCount} golgeCoz={a.mainLightShadowmapResolution} msaa={a.msaaSampleCount} hdr={a.supportsHDR} depthTex={a.supportsCameraDepthTexture} opaqueTex={a.supportsCameraOpaqueTexture} softShadow={a.supportsSoftShadows} addLights={a.additionalLightsRenderingMode}"); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
