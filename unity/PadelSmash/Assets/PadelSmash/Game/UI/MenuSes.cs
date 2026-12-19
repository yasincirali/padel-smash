// Menü sesleri (2026-12-11; tasarım rehberi H13 "her dokunuşa 100 ms içinde görünür tepki + ses + titreşim"; Birdie §11.5 "menü
// sesleri türe göre", Sfx.UiSes). Ses dosyası yok: üç kısa ses açılışta bir kez sentezlenir (Sfx kalıbı), çalma anında ayırma yok.
//  - Tik: sekme, seçim, kart (22 ms, 2,4 kHz'lik kuru tık + kısa hışırtı). Raket sesleriyle karışmasın diye tiz ve çok kısa.
//  - Bas: birincil düğme (45 ms, 520 → 300 Hz inen yumuşak "tup"): limon düğmenin ağırlığı elde ve kulakta aynı.
//  - Odul: satın alma, yükseltme, seviye (iki nota 784 → 1175 Hz, 0,23 sn): tek "an" sesi, yalnız kazanılan şeyde.
// Düzey vuruş seslerinin altında (en çok .3). Sfx'e dokunulmadı (bu dosya Game/UI'da, kendi kaynağıyla); Sfx.Build ses arabelleğini
// ilk AudioClip'ten önce kurar, menü ondan sonra kurulur (GameRoot.Awake sırası). Hareketi azalt sesi kesmez (H12).
using UnityEngine;

namespace PadelSmash.Game
{
    public static class MenuSes
    {
        public enum Tur { Tik, Bas, Odul }
        const int HZ = 44100;
        static AudioSource kaynak; static AudioClip tik, bas, odul;

        public static void Kur(Transform parent)
        {
            if (kaynak != null) return;
            var g = new GameObject("menu_ses"); g.transform.SetParent(parent, false);
            kaynak = g.AddComponent<AudioSource>(); kaynak.playOnAwake = false; kaynak.spatialBlend = 0; kaynak.loop = false;
            tik = Uret("menu_tik", .022f, (t) => Mathf.Sin(2 * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 260f) * .55f, .25f, 400f);
            bas = Uret("menu_bas", .045f, (t) =>
            {
                float f = Mathf.Lerp(520f, 300f, t / .045f);
                return Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 70f) * .8f;
            }, .12f, 600f);
            odul = Uret("menu_odul", .23f, (t) =>
            {
                float n1 = t < .09f ? Mathf.Sin(2 * Mathf.PI * 784f * t) * Mathf.Exp(-t * 22f) : 0f;
                float u = t - .07f; float n2 = u > 0 ? (Mathf.Sin(2 * Mathf.PI * 1175f * u) + .25f * Mathf.Sin(2 * Mathf.PI * 2350f * u)) * Mathf.Exp(-u * 16f) : 0f;
                return (n1 + n2) * .5f;
            }, 0f, 0f);
        }

        // Basit tohumlu gürültü (her derlemede aynı ses); hışırtı payı ve sönümü ayrı.
        static AudioClip Uret(string ad, float sure, System.Func<float, float> f, float gurultu, float gSonum)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(sure * HZ)); var d = new float[n]; uint r = 22695477u;
            float tepe = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)HZ;
                r = r * 1664525u + 1013904223u; float g = ((r >> 9) / 4194304f - 1f) * gurultu * Mathf.Exp(-t * gSonum);
                float giris = Mathf.Clamp01(t / .001f), cikis = Mathf.Clamp01((sure - t) / .004f);   // tık sesi olmasın
                d[i] = (f(t) + g) * giris * cikis; tepe = Mathf.Max(tepe, Mathf.Abs(d[i]));
            }
            float k = .9f / tepe; for (int i = 0; i < n; i++) d[i] *= k;
            var c = AudioClip.Create(ad, n, 1, HZ, false); c.SetData(d, 0); return c;
        }

        public static void Cal(Tur t)
        {
            if (kaynak == null) return;
            var c = t == Tur.Bas ? bas : t == Tur.Odul ? odul : tik; if (c == null) return;
            kaynak.PlayOneShot(c, t == Tur.Odul ? .3f : t == Tur.Bas ? .26f : .16f);
        }
    }
}
