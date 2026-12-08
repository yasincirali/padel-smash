// Birdie Smash'ten aynen alındı (2026-12-08): padel de Unity 6000.0.58f2'de, aynı donma riski geçerli. Aşağıdaki karar kaydı Birdie'nindir.
// CAMetalDisplayLink kapatma (2026-12-07, yasin: "oynarken birden dondu ve kaldı"; Tanı'da maçta 9985 ms'lik tek kare, görüntü
// donup oyun sonra kendiliğinden sürdü; 27 Kas'taki "ekran donup yanıp söndü" kaydı da aynı ailedendi).
// Neden: Unity 6000.0.x iOS'ta kareyi CAMetalDisplayLink ile sürer; Unity'nin kendi kaydı (UUM-125778 / UUM-123207, "Game freezes
// after command buffer timeout error") bu yolun kIOGPUCommandBufferCallbackErrorTimeout ile oyunu saniyelerce dondurduğunu,
// OnDemandRendering ile birlikte tamamen kilitlediğini söylüyor. Önerilen geçici çözüm CADisplayLink'e dönmek: Xcode projesinde
// shouldUseMetalDisplayLink NO döner (6000.0.62f1 bunu varsayılan yapar). Biz 6000.0.58f2'deyiz; Kepler Drift ve GameCI önbelleği
// aynı sürümü paylaştığı için sürüm yükseltmek yerine üretilen Xcode projesi burada yamanır.
// Bilinen bedeli: CADisplayLink iOS 26.0'da kare düşürüyordu (26.1'de Apple düzeltti); cihazlar 27.x.
// Bulamazsa derlemeyi kırmaz, logda "METAL_EKRAN_BAGI BULUNAMADI" yazar (TF koşusunun unity_xcode logunda aranır).
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace PadelSmash.EditorAraclari
{
    public static class MetalEkranBagi
    {
        [PostProcessBuild(900)]
        public static void Yama(BuildTarget hedef, string yol)
        {
            if (hedef != BuildTarget.iOS) return;
            string siniflar = Path.Combine(yol, "Classes");
            if (!Directory.Exists(siniflar)) { Debug.LogWarning("METAL_EKRAN_BAGI BULUNAMADI: Classes klasörü yok (" + yol + ")"); return; }
            int degisen = 0;
            foreach (var f in Directory.GetFiles(siniflar, "*.*", SearchOption.AllDirectories))
            {
                if (!(f.EndsWith(".mm") || f.EndsWith(".m") || f.EndsWith(".h"))) continue;
                string s = File.ReadAllText(f);
                if (s.IndexOf("shouldUseMetalDisplayLink", System.StringComparison.Ordinal) < 0 && s.IndexOf("UNITY_USES_METAL_DISPLAY_LINK", System.StringComparison.Ordinal) < 0) continue;
                string y = GovdeyiYama(s);
                // Derleme bayrağı biçimi (bazı sürümlerde): #define UNITY_USES_METAL_DISPLAY_LINK 1 → 0
                y = Regex.Replace(y, @"(#define\s+UNITY_USES_METAL_DISPLAY_LINK\s+)1\b", "${1}0");
                if (y != s) { File.WriteAllText(f, y); degisen++; Debug.Log("METAL_EKRAN_BAGI kapatıldı: " + f.Substring(yol.Length)); }
            }
            if (degisen == 0) Debug.LogWarning("METAL_EKRAN_BAGI BULUNAMADI: shouldUseMetalDisplayLink tanımı ya da bayrağı yok, CAMetalDisplayLink açık kalabilir");
        }

        // shouldUseMetalDisplayLink tanımının (ObjC yöntemi ya da C işlevi) gövdesini "{ return NO; }" yapar. Bildirim (";") ve
        // çağrı ("[self shouldUseMetalDisplayLink]", "= ...;") atlanır: adla ilk '{' arasında yalnız boşluk, parametre listesi ve
        // satır yorumu olabilir.
        public static string GovdeyiYama(string s)
        {
            const string AD = "shouldUseMetalDisplayLink";
            int ara = 0;
            while (true)
            {
                int i = s.IndexOf(AD, ara, System.StringComparison.Ordinal);
                if (i < 0) return s;
                int j = i + AD.Length; ara = j;
                if (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_')) continue;   // daha uzun bir ad
                int k = j; while (k < s.Length && s[k] != '{' && s[k] != ';') k++;
                if (k >= s.Length || s[k] != '{') continue;
                if (!Regex.IsMatch(s.Substring(j, k - j), @"^\s*(\([^()\[\]]*\))?\s*(//[^\n]*\s*)*$")) continue;
                int d = 0, e = k;
                for (; e < s.Length; e++) { if (s[e] == '{') d++; else if (s[e] == '}') { d--; if (d == 0) break; } }
                if (e >= s.Length) return s;
                if (Regex.IsMatch(s.Substring(k, e - k + 1), @"^\{\s*return\s+(NO|false)\s*;\s*\}$")) return s;   // zaten kapalı
                return s.Substring(0, k) + "{ return NO; }" + s.Substring(e + 1);
            }
        }
    }
}
