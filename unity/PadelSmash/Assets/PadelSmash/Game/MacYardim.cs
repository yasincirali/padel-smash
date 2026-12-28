// Maç içi yardımlar (2026-12-13, yasin: "İki oyunda da temel olay şu tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde
// yapabilmek ve bunu tutarlı şekilde yapmak, muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"). Hepsi görünüm/girdi katmanı;
// Core'un kuralları değişmez, yalnız oyuncuya Core'un ne anladığı ve ne istediği gösterilir:
//  - Duraklatma: maçta sol üstte cam düğme (MenuDurak.cs), Android geri tuşu ve uygulama arka plana gidince. Duraklatma
//    katmanında Devam, Vuruş rehberi ve Maçtan çık. Duraklatınca benzetim ve girdi durur (Update koşulu MacDurdu).
//  - Parmak izi: kaydırma sürerken parmağın yolu, Core'un o anki jest sınıfının renginde (Gosterge.JestRenk; renk tek başına
//    anlam taşımaz: vuruşun adı temasta başın üstünde yazılır). Vuruş Core'a gittiği an renk Core'un okuduğu jeste kilitlenir.
//  - Koç ipuçları: her biri bir kez (ps_koc bit maskesi), duruma göre: kötü isabet, tam ortayı kaçırma, baş üstü top, camdan
//    dönen top, rakipler filede, uzun ralli file önünde. Rehberdeki düğme maskeyi sıfırlar.
//  - Baskı rozeti: altın puan, maç / set / break puanı ve tie-break skorun altında yazıyla (kim için olduğu da yazılı).
//  - Yardım seçimi: rehberdeki Yardımlı · Yarı yardımlı · Pro (ps_yardim), sonraki maçtan geçerli. Ekran turu hep Yardımlı.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class GameRoot
    {
        // ---- yardım seçimi ----
        const string YARDIM_KAYIT = "ps_yardim";
        public static Yardim YardimSecimi
        {
            get { int v = PlayerPrefs.GetInt(YARDIM_KAYIT, 0); return v < 0 || v > 2 ? Yardim.Yardimli : (Yardim)v; }
            set { PlayerPrefs.SetInt(YARDIM_KAYIT, (int)value); PlayerPrefs.Save(); }
        }

        // ---- duraklatma ----
        public bool MacDurdu { get; private set; }
        // Duraklatma düğmesi ve katmanı yalnız oyuncunun gerçek maçında: öğretici, ekran turu, bot maçı, bitiş ve sonuç geçişi dışında.
        public bool DurakUygun
        {
            get
            {
                return Durum == EkranDurum.Mac && !AcilisAcik && !Tur && !OgreticiAcik && mac != null && !mac.ayar.insanBot
                    && mac.faz != Faz.Bitti && sonucT <= 0 && !FilmAcik && !tekrarAcik;
            }
        }
        public void MacDurdur(bool dur)
        {
            if (dur && !DurakUygun) return;
            if (MacDurdu == dur) return;
            MacDurdu = dur; basili = false; komit = false; parmak = -1; turBasili = false;
            if (dur) izBitT = Zaman.Simdi;
        }
        // "Maçtan çık": maç kaydedilmez (MacSonu yalnız maç bitince çağrılır), menüye dönülür.
        public void MactanCik() { MacDurdu = false; MenuyeDon(); }
        bool DurEngel(Vector2 ekran) { return menu != null && menu.DurakIsabet(ekran); }

        // ---- parmak izi ----
        bool izKilit; float izBitT = -1; Jest izJest = Jest.Dokunus;
        const float IZ_SONME = .35f;
        // Canlı jest sınıfı: Isle'nin kalkışta yaptığı hesabın aynısı (Vektor 90 ms, dokunuş eşiği, kavis eşiği), yön dönüşümü
        // (KortYonu) yok; komitte Core'un gerçek okuduğu jeste kilitlenir.
        void IzJestGuncelle()
        {
            if (izKilit || iz.Count == 0) return;
            if (iz.Count < 2) { izJest = Jest.Dokunus; return; }
            float dx, dy, hiz; Vektor(90, out dx, out dy, out hiz);
            var son = iz[iz.Count - 1]; float toplam = Vector2.Distance(basYer, new Vector2(son.x, son.y));
            bool tap = toplam < 12 && son.t - basT < 260;
            bool kavis = iz.Count >= 6 && toplam > 40 && Bukum() > KAVIS_ACI;
            izJest = Mac.JestOku(new Kaydirma { dx = dx, dy = tap ? -1 : dy, speed = hiz, tap = tap, curved = kavis });
        }
        void IzCiz(float u)
        {
            if (iz.Count < 2 || MacDurdu || mac.ayar.insanBot || hDaire == null) return;
            float a = 1;
            if (!basili) { if (izBitT < 0) return; a = 1 - (Zaman.Simdi - izBitT) / IZ_SONME; if (a <= 0) return; }
            float k = Mathf.Max(1, Screen.height) / 640f;   // referans px → ekran px
            Color c = Gosterge.JestRenk(izJest); int n = iz.Count; float adim = 5 * u;
            for (int i = 1; i < n; i++)
            {
                float x0 = iz[i - 1].x * k, y0 = iz[i - 1].y * k, x1 = iz[i].x * k, y1 = iz[i].y * k;
                float l = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int m = Mathf.Clamp(Mathf.CeilToInt(l / adim), 1, 24);
                for (int j = 1; j <= m; j++)
                {
                    float f = (i - 1 + j / (float)m) / (n - 1);   // 0 eski uç … 1 parmak
                    float r = (4 + 6 * f) * u, x = x0 + (x1 - x0) * j / m, y = y0 + (y1 - y0) * j / m;
                    GUI.color = new Color(c.r, c.g, c.b, a * (.2f + .7f * f));
                    GUI.DrawTexture(new Rect(x - r, y - r, 2 * r, 2 * r), hDaire);
                }
            }
            GUI.color = Color.white;
        }

        // ---- koç ipuçları ----
        const string KOC_KAYIT = "ps_koc";
        const string KOC_KOTU = "Kaydırmaya topun üstündeki altın halkadan başla: mükemmel vuruş";
        const string KOC_IYI = "Mükemmel vuruş: yerdeki halka limonken altın halkadan kaydır";
        const string KOC_UST = "Baş üstü top: yavaş kaydır Bandeja, yay çiz Víbora, hızlı fiske Smaç";
        const string KOC_CAM = "Top camdan dönüyor: dönüşünü bekle, sonra vur";
        const string KOC_GLOBO = "Rakipler filede: yavaşça yukarı kaydır, Globo onları geri gönderir";
        const string KOC_DEJADA = "File önünde aşağı çek: Dejada ile kısa bırak";
        static int kocMaske = -1;
        float kocT; string kocYazi, kocOlculen; float kocW, kocH; GUIStyle hKoc;
        public static void KocSifirla() { kocMaske = 0; PlayerPrefs.SetInt(KOC_KAYIT, 0); PlayerPrefs.Save(); }
        bool KocUygun { get { return !Tur && !OgreticiAcik && mac != null && !mac.ayar.insanBot && Durum == EkranDurum.Mac; } }
        void Koc(int bit, string yazi)
        {
            if (!KocUygun || kocT > 0) return;
            if (kocMaske < 0) kocMaske = PlayerPrefs.GetInt(KOC_KAYIT, 0);
            if ((kocMaske & (1 << bit)) != 0) return;
            kocMaske |= 1 << bit; PlayerPrefs.SetInt(KOC_KAYIT, kocMaske); if (kayitKare == 0) kayitKare = 20;
            kocYazi = yazi; kocT = 3.2f;
        }
        // Vuruş olayından: oyuncunun kaydırma vuruşu tam ortayı kaçırdıysa.
        void KocVurus(Olgu e)
        {
            if (e.jest == Jest.Yok || e.jest == Jest.Dokunus) return;   // dokunuş bilerek "iyi" (güvenli vuruş)
            if (e.isabet == Isabet.Kotu) Koc(0, KOC_KOTU);
            else if (e.isabet == Isabet.Iyi) Koc(1, KOC_IYI);
        }
        // Kare başı: vuruştan önce, top bize gelirken.
        void KocDenetle()
        {
            if (!mac.InsanAlici) return;
            if (mac.planZ > 1.9f) Koc(2, KOC_UST);
            else if (mac.filede[1] && !mac.planVole && Mathf.Abs(mac.planY) > 6f) Koc(4, KOC_GLOBO);
            else if (mac.ralliVurus >= 8 && mac.filede[0] && Mathf.Abs(mac.planY) < 6f) Koc(5, KOC_DEJADA);
        }
        void KocCiz(float altY, float u)
        {
            if (hKoc == null || !ReferenceEquals(kocOlculen, kocYazi) || hKoc.fontSize != Mathf.RoundToInt(17 * u))
            {   // ölçü yalnız yazı ya da ekran değişince
                if (hKoc == null || hKoc.fontSize != Mathf.RoundToInt(17 * u)) { hKoc = Yazi(17 * u, TextAnchor.MiddleCenter, FontStyle.Bold); hKoc.wordWrap = true; }
                kocOlculen = kocYazi; hIcerik.text = kocYazi;
                kocW = Mathf.Min(hKoc.CalcSize(hIcerik).x, Screen.width - 56 * u); kocH = hKoc.CalcHeight(hIcerik, kocW);
            }
            float a = Mathf.Clamp01(kocT / .3f);
            Rect r = new Rect((Screen.width - kocW) / 2 - 14 * u, altY - kocH - 16 * u, kocW + 28 * u, Mathf.Max(44 * u, kocH + 16 * u));
            Kutu(r, new Color(H_ZEMIN.r, H_ZEMIN.g, H_ZEMIN.b, H_ZEMIN.a * a));
            Yaz(new Rect(r.x + 14 * u, r.y, kocW, r.height), kocYazi, hKoc, new Color(H_LIME.r, H_LIME.g, H_LIME.b, a));
        }

        // ---- baskı rozeti ----
        static readonly string[] BASKI = { "", "Altın puan", "Altın puan · maç için", "Maç puanı · Siz", "Maç puanı · Rakipler", "Set puanı · Siz",
            "Set puanı · Rakipler", "Break puanı · Siz", "Break puanı · Rakipler", "Tie-break", "Karar puanı" };
        int hBaski; float hBaskiW;
        // Skor değişince bir kez (imza bloğu). Maske bit t = taraf t bir sonraki puanla kazanır. Tek setlik maçta set puanı maç
        // puanıdır, maç önce gelir. Break: servis atmayan tarafın oyun puanı.
        int BaskiKod()
        {
            var sk = mac.skor; int mm = sk.MacNoktaMaske, sm = sk.SetNoktaMaske, om = sk.OyunNoktaMaske;
            if (sk.KararPuani) return mm != 0 ? 2 : 1;
            if (mm == 3 || (mm == 0 && sm == 3)) return 10;
            if (mm != 0) return (mm & 1) != 0 ? 3 : 4;
            if (sm != 0) return (sm & 1) != 0 ? 5 : 6;
            int alici = 1 - sk.ServisciTaraf;
            if (!sk.TieBreakMi && !sk.SuperTieBreakMi && (om & (1 << alici)) != 0) return alici == 0 ? 7 : 8;
            if (sk.TieBreakMi || sk.SuperTieBreakMi) return 9;
            return 0;
        }
        static readonly Color H_MERCAN = new Color(1f, .54f, .36f);
        Color BaskiRenk(int kod)
        {
            switch (kod) { case 3: case 5: case 7: return H_LIME; case 4: case 6: case 8: return H_MERCAN; default: return H_YAZI; }
        }
    }
}
