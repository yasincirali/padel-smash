// Rakip çiftler (tur 5c, 2026-12-28): her basamağın üç adlı çifti var. Hangi çiftin geleceği basamaktaki galibiyet sayısından gelir:
// kazanınca sıradaki çift, kaybedince AYNI çift yeniden gelir; "Tekrar oyna" böylece gerçek bir rövanştır. Adlar uydurmadır (yalnız
// soyadı, padel skor tabelasındaki gibi); güçleri aynıdır, güç basamaktan gelir (Ilerleme.BasamakRakip) ve ad güç vaat etmez.
namespace PadelSmash.Core
{
    public static class Rakipler
    {
        public const int CIFT_N = 3;
        static readonly string[] AD =
        {
            "Aksu / Tunç", "Koray / Ersoy", "Bilgin / Sezer",
            "Yalın / Karaca", "Soylu / Arman", "Erdem / Güney",
            "Tekin / Altay", "Uysal / Baran", "Sarp / Ilgaz",
            "Doruk / Kutlu", "Akman / Ferah", "Özer / Tamer",
            "Çelen / Varol", "Bulut / Şanlı", "Aydın / Korkut",
            "Rivera / Conti", "Navas / Duarte", "Keller / Moreau",
            "Santoro / Vega", "Lindgren / Ibarra", "Ferraz / Aksel",
        };
        public static int Sayi { get { return AD.Length; } }
        // Basamak ve o basamaktaki galibiyet sayısı → çift no (ekranda ve geçmişte aynı anahtar).
        public static int Sec(int basamak, int galibiyet)
        {
            int b = basamak < 0 ? 0 : basamak * CIFT_N >= AD.Length ? AD.Length / CIFT_N - 1 : basamak, g = galibiyet < 0 ? 0 : galibiyet;
            return b * CIFT_N + g % CIFT_N;
        }
        public static string Ad(int no) { return AD[no < 0 ? 0 : no >= AD.Length ? AD.Length - 1 : no]; }
    }
}
