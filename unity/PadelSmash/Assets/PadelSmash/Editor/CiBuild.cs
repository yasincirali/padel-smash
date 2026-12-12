// CI derleme girişleri (Birdie CiBuild kalıbı; game-ci/unity-builder `buildMethod` ile çağırır). Ayarlar koddan yazılır:
// ProjectSettings.asset depoda yok. Bundle id ve ürün adı BİLEREK sabit değil: mağaza kimliği yasin'in kararı
// (2026-12-08, henüz verilmedi); `-bundleId` ve `-urunAdi` argümanı yoksa iOS derlemesi açık hatayla durur.
// Linux() ekran görüntüsü hattı içindir (mağazaya gitmez), kimlik istemez.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PadelSmash.EditorAraclari
{
    public static class CiBuild
    {
        static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == ad) return a[i + 1]; return null; }

        public static void iOS()
        {
            string path = Arg("-customBuildPath") ?? "build/iOS/iOS";
            try
            {
                string bundle = Arg("-bundleId"), ad = Arg("-urunAdi");
                // ad boşluksuz gelir ("Padel_Smash"): GameCI customParameters'ı docker komutuna tırnaksız geçirir, boşluklu ad
                // ikinci sözcüğü imaj adı sanıp düşüyordu (2026-12-10 ilk TestFlight koşusu). Alt çizgi burada boşluğa döner.
                if (ad != null) ad = ad.Replace('_', ' ');
                if (string.IsNullOrEmpty(bundle) || string.IsNullOrEmpty(ad)) throw new Exception("-bundleId ve -urunAdi zorunlu (mağaza kimliği kararı)");
                DemoKurulum.Kur();
                Ayarla(bundle, ad, Arg("-buildVersion"));
                Derle(path, BuildTarget.iOS, BuildTargetGroup.iOS);
                Plist(Path.Combine(path, "Info.plist"));
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("Padel CI build kırıldı: " + e); EditorApplication.Exit(1); }
        }

        public static void Linux()
        {
            string path = Arg("-customBuildPath") ?? "build/Linux/padel";
            try
            {
                DemoKurulum.Kur();
                PlayerSettings.productName = "Padel"; PlayerSettings.gcIncremental = true;
                PlayerSettings.runInBackground = true;   // xvfb'de odak gelmez; yoksa oyuncu ilk karede durur (Birdie CiBuild, gdb: PlayerMain usleep)
                Derle(path, BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("Padel CI build kırıldı: " + e); EditorApplication.Exit(1); }
        }

        static void Derle(string path, BuildTarget hedef, BuildTargetGroup grup)
        {
            var opt = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path, target = hedef, targetGroup = grup, options = BuildOptions.None
            };
            if (opt.scenes.Length == 0) throw new Exception("Build listesinde sahne yok (DemoKurulum.Kur)");
            var rep = BuildPipeline.BuildPlayer(opt);
            if (rep.summary.result != BuildResult.Succeeded) throw new Exception("BuildPlayer: " + rep.summary.result + ", hata " + rep.summary.totalErrors);
        }

#pragma warning disable 618   // BuildTargetGroup imzaları Unity 6'da eski sayılır; Birdie ile aynı aile
        static void Ayarla(string bundle, string ad, string surum)
        {
            PlayerSettings.productName = ad; PlayerSettings.companyName = ad;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundle);
            if (!string.IsNullOrEmpty(surum) && surum != "none") PlayerSettings.bundleVersion = surum;
            // Aşağıdaki değerlerin gerekçeleri Birdie CiBuild.Ayarla'da tarihli duruyor; burada aynı sonuçlar alındı.
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Master);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false; PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.accelerometerFrequency = 0;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.enableCrashReportAPI = true;
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.muteOtherAudioSources = false;
        }
#pragma warning restore 618

        // ITSAppUsesNonExemptEncryption=false: anahtar yoksa build App Store Connect'te "Missing Compliance"ta bekler.
        static void Plist(string yol)
        {
            if (!File.Exists(yol)) return;
            string s = File.ReadAllText(yol);
            if (s.Contains("ITSAppUsesNonExemptEncryption")) return;
            int i = s.LastIndexOf("</dict>", StringComparison.Ordinal); if (i < 0) return;
            File.WriteAllText(yol, s.Substring(0, i) + "\t<key>ITSAppUsesNonExemptEncryption</key>\n\t<false/>\n" + s.Substring(i));
        }
    }
}
