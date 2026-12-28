// Anında tekrar ve kritik sayı (tur 5e, 2026-12-28; Birdie'nin tekrar kurgusundan ilke: yalnız KENDİ gösterişli sayın, seyrek, kısa,
// dokununca geçer). Padelin gösterişli anları başka: camdan çıkışla kazanılan sayı, x3 / x4 (topu kort dışına smaç), camdan dönen
// topa inen vuruş ve uzun ralli. Saf kural ve kamera matematiği; core_test "tekrar" sınar.
using System;

namespace PadelSmash.Core
{
    public static class TekrarKurgu
    {
        public const int EN_COK = 2;                 // maç başına
        public const int UZUN = 14;                  // vuruş
        public const float SON = .7f;                // sayıdan sonra kaydedilen (oyun sn): son sekme görünsün
        public const float ONCE = 1f;             // son vuruştan önce gösterilen (oyun sn)
        public const float HIZ = .6f, HIZ_TEMAS = .28f;   // oynatma hızı; vuruş anının çevresinde
        public const float EN_UZUN = 3.6f;           // gerçek sn tavanı

        // Sayı tekrarlanır mı? kim: sayıyı kazanan taraf; sonVuran: son vuran sporcu; vurus: onun vuruşu; ralli: vuruş sayısı.
        public static bool Uygun(int gosterilen, int kim, int sonVuran, Vurus vurus, Odul odul, int ralli, bool macBitti)
        {
            if (macBitti || gosterilen >= EN_COK || kim != 0 || sonVuran != 0) return false;   // maçın son sayısının kendi filmi var
            return odul != Odul.Yok || vurus == Vurus.Bajada || ralli >= UZUN && vurus != Vurus.Servis;
        }

        // Oynatma hızı: t − temas farkına göre (oyun sn).
        public static float Hiz(float fark) { float u = Math.Min(1, Math.Abs(fark) / .22f); u = u * u * (3 - 2 * u); return HIZ_TEMAS + (HIZ - HIZ_TEMAS) * u; }

        // Kamera: vuranın arkasında ve YÜKSEKTE, topun gittiği doğrunun üstünde (yayın açısı). Dik ekranda yatay görüş dar (~30°): kamera
        // yolun üstünde durunca vuran altta, top yukarı doğru uzaklaşırken ikisi birlikte ekranda kalır. (r77: omuz hizasındaki yakın kamera
        // vuranın kafasıyla doluyor, topu göğe bakarak kaçırıyordu.) (hx, hz): vuranın yeri; (tx, tz): topun temastan YOL sn sonraki yeri.
        public const float YOL = .45f, FOV = 58f, GERI = 6.4f, YUK = 4.9f;
        public static void Kamera(float hx, float hz, float tx, float tz, out float x, out float y, out float z)
        {
            float dx = tx - hx, dz = Math.Max(.35f, tz - hz), L = (float)Math.Sqrt(dx * dx + dz * dz); dx /= L; dz /= L;
            if (dx > .55f || dx < -.55f) { dx = dx > 0 ? .55f : -.55f; dz = .835f; }
            x = Math.Max(-4.5f, Math.Min(4.5f, hx - dx * GERI)); z = Math.Max(-12.2f, hz - dz * GERI); y = YUK;
        }
        // Bakış: temastan önce vuranla top arası, sonra top; vuran çerçevede kalabildiği sürece pay ona da ayrılır.
        // (hx, hz): vuran; (tx, ty, tz): top (ty yükseklik); fark: temasa göre oyun sn.
        public static void Bakis(float hx, float hz, float tx, float ty, float tz, float fark, out float x, out float y, out float z)
        {
            float w = Math.Max(0, Math.Min(1, (fark + .05f) / .5f)); w = w * w * (3 - 2 * w); float pay = .55f - .4f * w;
            ty = Math.Max(.3f, Math.Min(3.4f, ty)); x = tx + (hx - tx) * pay; y = ty + (1.1f - ty) * pay; z = tz + (hz - tz) * pay;
        }
        public const float BAKIS_HIZ = 9f;   // bakış yumuşatması (1/sn, gerçek)

        // Kritik sayı (altın puan, maç ve set puanı): sayı bittiği an zaman kısa süre ağırlaşır. t: sayıdan beri gerçek sn.
        public const float AGIR = .4f, AGIR_SN = .55f;
        public static float KritikHiz(float t) { if (t < 0 || t >= AGIR_SN) return 1; float u = Math.Max(0, (t - .35f) / (AGIR_SN - .35f)); return AGIR + (1 - AGIR) * u * u * (3 - 2 * u); }
    }
}
