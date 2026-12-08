// Ses, ilk iskelet: kısa sentez vuruşlar (ses dosyası yok, Birdie gibi koddan üretilir). Padelin imza sesleri ayrı tınıda:
// raket "pop"u (dolu, kısa), zemin (tok), cam (parlak tınlama), tel (hışırtılı). Gerçek ses tasarımı ayrı tur;
// burada amaç her olayın ses kanalının baştan bağlı olması (üç kanal kuralı: ses + his + görsel).
using UnityEngine;

namespace PadelSmash.Game
{
    public class Sfx : MonoBehaviour
    {
        AudioSource kaynak; AudioClip pop, zemin, cam, tel, file, sayi;

        public static Sfx Build(Transform parent)
        {
            var g = new GameObject("ses"); g.transform.SetParent(parent, false); var s = g.AddComponent<Sfx>();
            s.kaynak = g.AddComponent<AudioSource>(); s.kaynak.playOnAwake = false; s.kaynak.spatialBlend = 0;
            s.pop = Uret("pop", 420, 180, .07f, 0, 26); s.zemin = Uret("zemin", 150, 90, .08f, .1f, 30);
            s.cam = Uret("cam", 1500, 1250, .16f, .05f, 14); s.tel = Uret("tel", 600, 500, .14f, .7f, 16);
            s.file = Uret("file", 240, 160, .1f, .5f, 24); s.sayi = Uret("sayi", 660, 990, .22f, 0, 8);
            return s;
        }

        // f0 → f1 kayan sinüs + gürültü payı, üstel sönüm.
        static AudioClip Uret(string ad, float f0, float f1, float sure, float gurultu, float sonum)
        {
            const int HZ = 44100; int n = (int)(sure * HZ); var d = new float[n]; float faz = 0; uint r = 2463534242u;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)HZ, f = Mathf.Lerp(f0, f1, t / sure); faz += 2 * Mathf.PI * f / HZ;
                r ^= r << 13; r ^= r >> 17; r ^= r << 5; float g = (r & 0xFFFF) / 32768f - 1f;
                d[i] = (Mathf.Sin(faz) * (1 - gurultu) + g * gurultu) * Mathf.Exp(-sonum * t) * Mathf.Min(1, i / 60f);
            }
            var c = AudioClip.Create(ad, n, 1, HZ, false); c.SetData(d, 0); return c;
        }

        public void Vurus(float hiz) { kaynak.pitch = Mathf.Lerp(.85f, 1.25f, Mathf.Clamp01(hiz / 32f)); kaynak.PlayOneShot(pop, Mathf.Lerp(.45f, 1f, Mathf.Clamp01(hiz / 28f))); }
        public void Zemin(float hiz) { kaynak.pitch = 1; kaynak.PlayOneShot(zemin, Mathf.Clamp01(hiz / 22f) * .7f + .1f); }
        public void Cam(float hiz) { kaynak.pitch = 1; kaynak.PlayOneShot(cam, Mathf.Clamp01(hiz / 20f) * .7f + .15f); }
        public void Tel(float hiz) { kaynak.pitch = 1; kaynak.PlayOneShot(tel, Mathf.Clamp01(hiz / 20f) * .7f + .15f); }
        public void File() { kaynak.pitch = 1; kaynak.PlayOneShot(file, .6f); }
        public void Sayi(bool benim) { kaynak.pitch = benim ? 1f : .7f; kaynak.PlayOneShot(sayi, .5f); }
    }
}
