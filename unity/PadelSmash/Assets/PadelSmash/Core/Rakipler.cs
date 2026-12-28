// Rakip çiftler (tur 5c, 2026-12-28): her basamağın üç adlı çifti var. Hangi çiftin geleceği basamaktaki galibiyet sayısından gelir:
// kazanınca sıradaki çift, kaybedince AYNI çift yeniden gelir; "Tekrar oyna" böylece gerçek bir rövanştır. Adlar uydurmadır (yalnız
// soyadı, padel skor tabelasındaki gibi); güçleri aynıdır, güç basamaktan gelir (Ilerleme.BasamakRakip) ve ad güç vaat etmez.
using System;
using System.Globalization;
using System.Text;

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

    // Çiftlerle geçmiş (tur 5d): "aranızda 1-2" ve üst üste yenilgi. İlerleme kaydından AYRI metin (kendi PlayerPrefs anahtarı): eski
    // kayıt biçimi değişmez, bu metin bozulursa yalnız geçmiş sıfırlanır. Biçim: "R1|g,k,s;g,k,s;..." (galibiyet, yenilgi, üst üste yenilgi).
    public sealed class RakipGecmis
    {
        readonly int[] g = new int[Rakipler.Sayi], k = new int[Rakipler.Sayi], s = new int[Rakipler.Sayi];
        static int I(int no) { return no < 0 ? 0 : no >= Rakipler.Sayi ? Rakipler.Sayi - 1 : no; }
        public int Galibiyet(int no) { return g[I(no)]; }
        public int Yenilgi(int no) { return k[I(no)]; }
        public int UstUste(int no) { return s[I(no)]; }
        public void Isle(int no, bool kazandi) { int i = I(no); if (kazandi) { g[i]++; s[i] = 0; } else { k[i]++; s[i]++; } }
        public string Kaydet()
        {
            var b = new StringBuilder("R1|", 160);
            for (int i = 0; i < g.Length; i++) { if (i > 0) b.Append(';'); b.Append(Y(g[i])).Append(',').Append(Y(k[i])).Append(',').Append(Y(s[i])); }
            return b.ToString();
        }
        static string Y(int v) { return v.ToString(CultureInfo.InvariantCulture); }
        public static RakipGecmis Yukle(string m)
        {
            var r = new RakipGecmis(); if (string.IsNullOrEmpty(m) || !m.StartsWith("R1|", StringComparison.Ordinal)) return r;
            var p = m.Substring(3).Split(';');
            for (int i = 0; i < p.Length && i < r.g.Length; i++)
            {
                var a = p[i].Split(','); int x, y, z;
                if (a.Length != 3 || !O(a[0], out x) || !O(a[1], out y) || !O(a[2], out z)) return new RakipGecmis();
                r.g[i] = x; r.k[i] = y; r.s[i] = Math.Min(z, y);
            }
            return r;
        }
        static bool O(string t, out int v) { return int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v <= 100000; }

        // Kolaylık: aynı çifte üst üste ikinci yenilgiden sonra rakibin becerisi biraz iner, kazanınca kalkar. Gizli değildir: yenilgi
        // kartında ve maç girişinde yazılır. Taban .2: rakip oyunu bırakmış görünmez. (tahmin; core_test "rakip" etkisini ölçer)
        public const float KOLAY_ADIM = .07f, KOLAY_COK = .21f, TABAN = .2f;
        public static float Kolaylik(int ustUste) { return ustUste < 2 ? 0 : Math.Min(KOLAY_COK, (ustUste - 1) * KOLAY_ADIM); }
        public static float Beceri(float beceri, int ustUste) { return Math.Max(Math.Min(beceri, TABAN), beceri - Kolaylik(ustUste)); }
    }
}
