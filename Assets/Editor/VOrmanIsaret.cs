using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    // Hiyerarşide çift tıklayınca bölgeye gitmek için işaretler
    public static void Isaret()
    {
        var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci);
            foreach (var g in sc.GetRootGameObjects()) if (g.name == "Rota") Object.DestroyImmediate(g);
            var kok = new GameObject("Rota"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kok, sc);
            void Koy(string ad, int i, int ikon)
            {
                i = Mathf.Clamp(i, 0, r.Length - 1);
                var g = new GameObject(ad); g.transform.SetParent(kok.transform);
                g.transform.position = new Vector3(r[i].x, yy[i] + 1, r[i].y);
                EditorGUIUtility.SetIconForObject(g, EditorGUIUtility.IconContent("sv_label_" + ikon).image as Texture2D);
            }
            Koy("1_Kamp", 0, 3); Koy("2_Orman", 80, 3); Koy("3_Yol", 160, 3); Koy("4_Camur", ci, 6); Koy("5_Cikis", r.Length - 1, 4);
            EditorSceneManager.SaveScene(sc);
            File.WriteAllText(D + "orman.txt", "tamam");
        }
        finally { }
    }
}
