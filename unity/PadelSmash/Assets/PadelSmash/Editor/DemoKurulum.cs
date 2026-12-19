// Proje ilk açıldığında boş Demo sahnesini ve oyuncu ayarlarını kurar (Birdie DemoKurulum kalıbı): GameRoot her şeyi
// koddan kurar, sahnede nesne yoktur. Standard / Sprites / Unlit shader'ları "her zaman dahil" listesine eklenir ki
// cihazda Shader.Find null dönmesin. Bundle id burada yazılmaz: mağaza kimliği yasin'in kararı, CiBuild argümanla alır.
// 2026-12-10 menü (UI Toolkit, Game/UI/MenuKok; Birdie DemoKurulum 2026-10-26 kalıbı): Resources/ui/padel_panel.asset yoksa
// üretilir. Neden: çalışma zamanında CreateInstance ile kurulan PanelSettings UI Toolkit'in shader'larını (Hidden/UIE-*)
// başvuru olarak taşımaz; hiçbir varlık başvurmazsa shader yapıdan atılabilir ve menü çizilmez. Varlık temayı
// (padel_tema.tss) da bağlar. Ek güvence: UIE shader'ları "her zaman dahil" listesine (adı yoksa sessiz geçer).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PadelSmash.EditorAraclari
{
    [InitializeOnLoad]
    public static class DemoKurulum
    {
        const string Scene = "Assets/Scenes/Demo.unity";
        static DemoKurulum() { EditorApplication.delayCall += () => { if (!File.Exists(Scene)) Kur(); }; }

        [MenuItem("Padel/Demo kurulumunu yenile")]
        public static void Kur()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(Scene))
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(s, Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            if (SceneManager.GetActiveScene().path != Scene) EditorSceneManager.OpenScene(Scene);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            ShaderEkle("Standard"); ShaderEkle("Unlit/Color"); ShaderEkle("Sprites/Default");
            ShaderEkle("Hidden/UIE-Runtime"); ShaderEkle("Hidden/UIE-AtlasBlit"); ShaderEkle("Hidden/UIE-RuntimeWorld");
            InputEski();
            PanelAyari();
            AssetDatabase.SaveAssets();
            Debug.Log("Padel demo hazır: Assets/Scenes/Demo.unity açık, Play'e bas.");
        }

        static void ShaderEkle(string name)
        {
            var sh = Shader.Find(name); if (sh == null) return;
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]); var arr = so.FindProperty("m_AlwaysIncludedShaders"); if (arr == null) return;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; so.ApplyModifiedProperties();
        }

        static void PanelAyari()
        {
            const string yol = "Assets/PadelSmash/Resources/ui/padel_panel.asset";
            if (File.Exists(yol)) return;
            var t = typeof(UnityEngine.UIElements.ThemeStyleSheet).Assembly.GetType("UnityEngine.UIElements.PanelSettings");
            if (t == null) { Debug.LogWarning("Padel: PanelSettings türü bulunamadı; menü çalışma zamanında kurulur"); return; }
            Directory.CreateDirectory("Assets/PadelSmash/Resources/ui");
            var ps = ScriptableObject.CreateInstance(t); ps.name = "padel_panel";
            var tema = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>("Assets/PadelSmash/Resources/ui/padel_tema.tss");
            var tp = t.GetProperty("themeStyleSheet"); if (tema != null && tp != null) tp.SetValue(ps, tema, null);
            AssetDatabase.CreateAsset(ps, yol); Debug.Log("Padel: " + yol + " üretildi");
        }

        // Kod UnityEngine.Input kullanır (Birdie ile aynı); Input System paketi yok, yalnız eski girdi çalışır.
        static void InputEski()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps == null || ps.Length == 0) return;
            var so = new SerializedObject(ps[0]); var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue == 1) { p.intValue = 2; so.ApplyModifiedProperties(); }
        }
    }
}
