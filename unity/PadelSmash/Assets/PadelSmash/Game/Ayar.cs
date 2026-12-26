// Oyuncu ayarları ve telefonun erişilebilirlik ayarları (2026-12-26, tasarım şartnamesi). Tek okuma yeri burasıdır: menü, açılış,
// kamera ve His aynı değeri görür (eskiden dördü ayrı ayrı PlayerPrefs okuyordu ve hiçbirini değiştiren ekran yoktu).
//  - Ses: 0 kapalı, 1 kısık, 2 tam ("padel_ses"). AudioListener üstünden, bütün sesler birlikte.
//  - Titreşim: "padel_titresim" (Titresim.cs ile aynı anahtar, varsayılan açık).
//  - Hareketi azalt: oyundaki anahtar YA DA telefonun "Hareketi Azalt" ayarı. Telefonda açıksa oyun her durumda uyar (HIG).
//  - Yazı boyu: telefonun yazı boyu, 1–2 kat arası (Unity 6 AccessibilitySettings.fontScale; iOS ve Android).
//  - Ekran genişliği pt: panelde 1 birim = 1 pt olsun diye (MenuKok.OlcekKur).
// Ekran turu (-bsekran) yazmaz; TurYazi / TurAzalt ile sabit değer verir.
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PadelSmash.Game
{
    public static class Ayar
    {
        const string SES = "padel_ses", HAREKET = "padel_hareket_azalt", HAREKET_ESKI = "ps_hareket_azalt", TITRESIM = "padel_titresim";
        static readonly float[] SES_DUZEY = { 0f, .4f, 1f };
        static bool okundu, oyunAzalt, sistemAzalt; static int ses = 2; static float yazi = 1, turYazi;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int PadelHareketAzalt();
        [DllImport("__Internal")] static extern float PadelEkranPt();
#endif

        public static int Ses { get { Hazir(); return ses; } }
        public static bool HareketAzalt { get { Hazir(); return oyunAzalt || sistemAzalt; } }
        public static bool SistemAzalt { get { Hazir(); return sistemAzalt; } }
        public static float YaziOlcek { get { Hazir(); return turYazi > 0 ? turYazi : yazi; } }

        static void Hazir() { if (!okundu) Oku(); }

        // Açılışta ve uygulamaya her dönüşte (telefonun ayarı arada değişmiş olabilir). Değişiklik olduysa true.
        public static bool Oku()
        {
            bool a0 = oyunAzalt || sistemAzalt; float y0 = yazi; bool ilk = !okundu; okundu = true;
            ses = Mathf.Clamp(PlayerPrefs.GetInt(SES, 2), 0, 2); AudioListener.volume = SES_DUZEY[ses];
            oyunAzalt = PlayerPrefs.GetInt(HAREKET, 0) == 1 || PlayerPrefs.GetInt(HAREKET_ESKI, 0) == 1;
            Titresim.AyarOku();
            sistemAzalt = SistemAzaltOku(); yazi = Mathf.Clamp(SistemYaziOku(), 1f, 2f);
            return ilk || a0 != (oyunAzalt || sistemAzalt) || Mathf.Abs(y0 - yazi) > .01f;
        }

        public static void SesSec(int v)
        {
            Hazir(); ses = Mathf.Clamp(v, 0, 2); AudioListener.volume = SES_DUZEY[ses]; Yaz(SES, ses);
        }
        public static void TitresimSec(bool acik) { Yaz(TITRESIM, acik ? 1 : 0); Titresim.Acik = acik; }
        public static void HareketSec(bool azalt)
        {
            Hazir(); oyunAzalt = azalt; Yaz(HAREKET, azalt ? 1 : 0); Yaz(HAREKET_ESKI, azalt ? 1 : 0);
        }
        static void Yaz(string ad, int v) { if (EkranTuru.Dizin() != null) return; PlayerPrefs.SetInt(ad, v); PlayerPrefs.Save(); }

        // Ekran turu: 0 = telefonun değeri.
        public static void TurYazi(float olcek) { turYazi = olcek; }

        static bool SistemAzaltOku()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { return PadelHareketAzalt() == 1; } catch { return false; }
#elif UNITY_ANDROID && !UNITY_EDITOR
            // Android'de "Animasyonları kaldır" animatör süresini 0 yapar.
            try
            {
                using (var oyuncu = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var etkinlik = oyuncu.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var cozucu = etkinlik.Call<AndroidJavaObject>("getContentResolver"))
                using (var genel = new AndroidJavaClass("android.provider.Settings$Global"))
                    return genel.CallStatic<float>("getFloat", cozucu, "animator_duration_scale", 1f) == 0f;
            }
            catch { return false; }
#else
            return false;
#endif
        }

        static float SistemYaziOku()
        {
#if UNITY_6000_0_OR_NEWER && (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            float f = UnityEngine.Accessibility.AccessibilitySettings.fontScale; return f > 0 ? f : 1f;
#else
            return 1f;
#endif
        }

        // Ekranın pt (Android'de dp) genişliği. Editör ve ekran turunda 1 piksel = 1 pt sayılır; büyük masaüstü penceresi 1100'de durur.
        public static float EkranPt()
        {
            float w = Mathf.Max(1, Screen.width);
#if UNITY_IOS && !UNITY_EDITOR
            try { float p = PadelEkranPt(); if (p > 200) return p; } catch { }
            return Screen.dpi > 0 ? w * 160f / Screen.dpi : 390f;
#elif UNITY_ANDROID && !UNITY_EDITOR
            return Screen.dpi > 0 ? w * 160f / Screen.dpi : 390f;
#else
            return Mathf.Min(w, 1100f);
#endif
        }
    }
}
