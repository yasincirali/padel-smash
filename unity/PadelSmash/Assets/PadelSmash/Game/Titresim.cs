// Titreşim köprüsü (2026-12-10, yasin: "Vuruş hissi çok önemli"; Birdie Yerel.Cal kalıbı). iOS'ta Plugins/iOS/PadelTitresim.mm
// UIImpactFeedbackGenerator'ı çağırır; editörde ve diğer platformlarda hiçbir şey yapmaz (Android hattı yok; Handheld.Vibrate
// ~400 ms'lik tek uzun titreşim, vuruş dokusunu bozar, bilerek bağlanmadı).
// Core Haptics yok (Birdie 7 Kas kararıyla aynı): dört-beş UIKit stili + şiddet + isteğe bağlı ikinci darbe, vuruşları elde ayırmaya
// yetiyor ve CHHapticEngine'in ses oturumu/arka plan yönetimi yükü gelmiyor. Tek çağrı = tek temas: ikinci darbe (smaçın çift
// vuruşu) aynı çağrının içinde yerelde zamanlanır, C# iki kez çağırmaz. Argümanlar ilkel: P/Invoke'ta dizi/dize sıralaması yok,
// çağrı başına yönetilen bellek ayrılmaz.
// Anahtar PlayerPrefs "padel_titresim" (varsayılan 1). Hareketi azalt titreşimi KESMEZ (Birdie 10 Kas: Reduce Motion görsel
// hareket içindir, titreşimin kendi anahtarı var).
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PadelSmash.Game
{
    public static class Titresim
    {
        public static bool Acik = true;
        public static void AyarOku() { Acik = PlayerPrefs.GetInt("padel_titresim", 1) == 1; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PadelTitresim(int stil, float siddet, int stil2, int gecikmeMs);
        [DllImport("__Internal")] static extern void PadelTitresimHazirla();
#endif

        // Üreteçleri ilk vuruştan önce ısıt (ilk darbe bir kare geç gelmesin, Birdie teknik sanat 6 notu).
        public static void Hazirla()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { PadelTitresimHazirla(); } catch { }
#endif
        }

        public static void Cal(Hap stil, float siddet, Hap stil2 = Hap.Yok, int gecikmeMs = 0)
        {
            if (!Acik || stil == Hap.Yok || siddet <= 0) return;
#if UNITY_IOS && !UNITY_EDITOR
            try { PadelTitresim((int)stil, Mathf.Clamp01(siddet), (int)stil2, gecikmeMs); } catch { }
#endif
        }
    }
}
