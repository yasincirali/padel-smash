// Günlük hediye ve günlük görevler (2026-12-13, padel tur 3; yasin 13 Ara: "menu level gelişimi coin kazanımı market customize
// ekranlarını da geliştir, iteratif olarak durma"; karar tablosu /mnt/project-files/padel/arge/tur-3.md fikir 2 ve 3).
// Birdie Smash kuralları (Core/Gunluk.cs, Gorev.cs) taşındı:
//   · Hediye 7 günlük SABİT liste; gün kaçırınca sıfırlanmaz, sıradaki hediyeden devam eder (seri cezası yok, zaman baskısı yok).
//   · Görevler günde 3, gün numarasından belirlenir: herkes aynı gün aynı görevleri görür, uygulamayı kapatıp açmak değiştirmez.
//     Rastgele ödül yok; görev bitince jeton elle alınır (alma anı küçük bir sevinç, menüde sayaç akar).
//   · Bitirilmiş ama alınmamış ödül gün değişince silinmez (2026-12-31, üç oyunun manifestosu kural 2 ve 22; yasin 17 Ara
//     "kaçırılınca giden ödül yok", 31 Ara "kazanma kaybetme satın alma hissi olumlu değişmeli"): bekleyen jetona eklenir ve
//     oyuncu "Al"a basana kadar durur. Oynamadan yeni ödül doğmaz; ekonomiye giren yalnız zaten kazanılmış jetondur.
//   · Kaçan gün (2026-12-31, yasin: "sen araştır best-practiceler nasılsa öyle olsun ... olumsuz değişmemeli"; üç oyunun ortak
//     kuralı): hediye en çok BIRIK (3) güne kadar bekler, hepsi tek dokunuşta. Başlanmış görev kaldığı yerden sürer, bekleyen en çok
//     bir günlük (3) yeni görev bitirdikçe gelir. Bir görev en çok BIRIK oyun gününde yer tutar: sevilmeyen görev takılıp kalmaz.
//     Ekran kaçan günü saymaz. Her gün gelip görevlerini bitiren oyuncuda hiçbir şey değişmez.
//   · Görevler padelin kendisini öğretir (bandeja, víbora, vole, camdan çıkış, tam zamanında vuruş): "oyunun gerçekliği" ayrışmamız.
// Sayılar tahmin, yasin onaylamadı. Core saat okumaz: gün numarası çağırandan gelir (GameRoot.GunNo). Kare başı tahsisat yok.
using System;
using System.Text;

namespace PadelSmash.Core
{
    public enum GorevTur { MacKazan, MacOyna, Bandeja, Vibora, VoleKazanan, Kazanan, DuvarCikisi, UzunRalli, TamOrta, Smac }

    public struct GorevTanim { public GorevTur tur; public int hedef, odul; public string ad; }

    // Bir maçın oyuncuya (sporcu 0) ait sayımları. GameRoot her Guncelle'den sonra Isle(mac) çağırır; maç sonunda Bitti.
    // Yenilgi nedeni (tur 5d): oyuncunun sayılarının en çok nereden gittiği. Yalnız oyuncunun kendi hatası ve rakibin kazananı sayılır;
    // ortağın hatası oyuncuya yazılmaz ve kartta söylenmez.
    public enum Kayip { Yok, File, Disari, Servis, BasUstu, Bosluk }

    public sealed class MacOzet
    {
        readonly int[] kayip = new int[6];
        public int KayipSay(Kayip t) { return kayip[(int)t]; }
        // En çok sayı kaybettiren neden; KAYIP_ESIK'ten azsa ya da belirgin değilse Yok (uydurma teşhis yazılmaz).
        public const int KAYIP_ESIK = 3;
        public Kayip EnCokKayip(out int n)
        {
            int en = 0, top = 0; for (int i = 1; i < kayip.Length; i++) { top += kayip[i]; if (kayip[i] > kayip[en] || en == 0) en = i; }
            n = kayip[en]; if (n >= KAYIP_ESIK && n * 4 >= top) return (Kayip)en; n = 0; return Kayip.Yok;
        }
        void KayipIsle(Neden neden)
        {
            Kayip t = Kayip.Yok;
            if (sonKim == 0)
            {
                if (neden == Neden.ServisVole || neden == Neden.ServisKutu || neden == Neden.ServisTel || neden == Neden.ServisFile) t = Kayip.Servis;
                else if (sonVurus == Vurus.Servis) t = Kayip.Servis;
                else if (neden == Neden.File || neden == Neden.FileUstu) t = Kayip.File;
                else if (neden == Neden.Aut || neden == Neden.DuvarDogrudan || neden == Neden.KendiTeli || neden == Neden.KendiZemini) t = Kayip.Disari;
            }
            else if (sonKim >= 2 && neden != Neden.TopOyuncuya)
                t = sonVurus == Vurus.Remate || sonVurus == Vurus.Bajada || sonVurus == Vurus.Bandeja || sonVurus == Vurus.Vibora ? Kayip.BasUstu : Kayip.Bosluk;
            if (t != Kayip.Yok) kayip[(int)t]++;
        }
        public int bandeja, vibora, smac, voleKazanan, kazanan, duvarCikisi, tamOrta, enUzunRalli, vurus; public bool bitti, kazandi;
        int sonKim = -1; Vurus sonVurus;
        public void Sifirla() { bandeja = vibora = smac = voleKazanan = kazanan = duvarCikisi = tamOrta = enUzunRalli = vurus = 0; bitti = kazandi = false; sonKim = -1; System.Array.Clear(kayip, 0, kayip.Length); }
        public void Isle(Mac m)
        {
            for (int i = 0; i < m.olguN; i++)
            {
                var e = m.olgu[i];
                if (e.tur == Ev.Vurus)
                {
                    sonKim = e.kim; sonVurus = e.vurus;
                    if (e.kim != 0) continue;
                    vurus++;
                    if (e.vurus == Vurus.Bandeja) bandeja++;
                    else if (e.vurus == Vurus.Vibora) vibora++;
                    else if (e.vurus == Vurus.Remate) smac++;
                    if (e.isabet == Isabet.TamOrta) tamOrta++;
                }
                else if (e.tur == Ev.Sayi)
                {
                    if ((int)e.a > enUzunRalli) enUzunRalli = (int)e.a;
                    if (e.kim == 0 && sonKim == 0)
                    {
                        kazanan++;
                        if (sonVurus == Vurus.Volea || sonVurus == Vurus.Blok || sonVurus == Vurus.Dejada) voleKazanan++;
                        if (e.odul == Odul.DuvarCikisi) duvarCikisi++;
                    }
                    if (e.kim == 1) KayipIsle(e.neden);
                    sonKim = -1;
                }
            }
        }
        public void Bitti(bool k) { bitti = true; kazandi = k; }
        public int Say(GorevTur t)
        {
            switch (t)
            {
                case GorevTur.MacKazan: return bitti && kazandi ? 1 : 0;
                case GorevTur.MacOyna: return bitti ? 1 : 0;
                case GorevTur.Bandeja: return bandeja;
                case GorevTur.Vibora: return vibora;
                case GorevTur.VoleKazanan: return voleKazanan;
                case GorevTur.Kazanan: return kazanan;
                case GorevTur.DuvarCikisi: return duvarCikisi;
                case GorevTur.UzunRalli: return bitti && enUzunRalli >= UZUN_RALLI ? 1 : 0;
                case GorevTur.TamOrta: return tamOrta;
                case GorevTur.Smac: return smac;
            }
            return 0;
        }
        public const int UZUN_RALLI = 12;
    }

    public sealed class Gunluk
    {
        public const int GOREV_N = 3, BIRIK = 3;
        public static readonly int[] HEDIYE = { 40, 60, 80, 100, 120, 150, 250 };
        // Havuz: oyuncu metni kısa, emir kipinde, sayı içinde. Ödül zorluğa göre (tahmin; botmac yardımıyla sayılmadı).
        public static readonly GorevTanim[] HAVUZ =
        {
            G(GorevTur.MacKazan, 1, 80, "1 maç kazan"),
            G(GorevTur.MacOyna, 2, 60, "2 maç oyna"),
            G(GorevTur.Bandeja, 6, 60, "6 bandeja vur"),
            G(GorevTur.Vibora, 4, 70, "4 víbora vur"),
            G(GorevTur.VoleKazanan, 3, 90, "Voleyle 3 sayı kazan"),
            G(GorevTur.Kazanan, 8, 80, "8 kazanan vuruş yap"),
            G(GorevTur.DuvarCikisi, 1, 120, "Camdan çıkışla 1 sayı kazan"),
            G(GorevTur.UzunRalli, 1, 70, "12 vuruşluk bir ralli oyna"),
            G(GorevTur.TamOrta, 10, 70, "10 kez tam zamanında vur"),
            G(GorevTur.Smac, 4, 70, "4 smaç vur"),
        };
        static GorevTanim G(GorevTur t, int h, int o, string ad) { return new GorevTanim { tur = t, hedef = h, odul = o, ad = ad }; }

        int hediyeGun = int.MinValue, hediyeSira, gorevGun = int.MinValue, alindi, bekleyenJeton, bekleyenGorev, kuyruk;   // kuyruk: bekleyen yeni görev (0..GOREV_N)
        readonly int[] ilerleme = new int[GOREV_N];
        readonly int[] secim = { 0, 1, 2 }, yas = new int[GOREV_N];   // yas: görevin kaç oyun gününü gördüğü

        // ---- Hediye ----
        public bool HediyeHazir(int gun) { return gun != hediyeGun; }
        public int SiradakiHediye { get { return hediyeSira % HEDIYE.Length; } }   // 0..6, ekranda "Gün n"
        static int GunSay(int eski, int yeni) { long f = (long)yeni - eski; return eski == int.MinValue || f < 1 ? 1 : f > BIRIK ? BIRIK : (int)f; }
        public int HediyeSayi(int gun) { return HediyeHazir(gun) ? GunSay(hediyeGun, gun) : 0; }
        public int HediyeToplam(int gun) { int t = 0; for (int i = 0; i < HediyeSayi(gun); i++) t += HEDIYE[(hediyeSira + i) % HEDIYE.Length]; return t; }
        public int HediyeAl(Ilerleme il, int gun)
        {
            int n = HediyeSayi(gun), j = HediyeToplam(gun); if (n == 0 || il == null) return 0;
            il.jeton += j; hediyeGun = gun; hediyeSira = (hediyeSira + n) % (HEDIYE.Length * 1000);
            return j;
        }

        // ---- Görevler ----
        // Seçim: gün numarasından karışık tohum, havuzdan 3 farklı görev; MacKazan ya da MacOyna'dan biri hep ilk sırada (her oyuncunun
        // bitirebileceği bir görev olsun).
        readonly int[] gunun = new int[GOREV_N];
        void GununGorevleri(int gun)
        {
            uint h = (uint)gun * 2654435761u ^ 0x9E3779B9u;
            gunun[0] = (int)(h % 2u);                                   // 0 MacKazan ya da 1 MacOyna
            int n = 1;
            while (n < GOREV_N)
            {
                h = h * 1664525u + 1013904223u; int c = 2 + (int)((h >> 8) % (uint)(HAVUZ.Length - 2));
                bool var_ = false; for (int k = 0; k < n; k++) if (gunun[k] == c) var_ = true;
                if (!var_) gunun[n++] = c;
            }
        }
        // Yeni gün: biten görevlerin yeri boşalır (alınmamış ödül bekleyene geçer), başlanmış görev ilerlemesiyle kalır, hiç
        // başlanmamış ya da BIRIK oyun gününü doldurmuş görev günün göreviyle değişir. Oynanamayan görevler kuyrukta bekler.
        public void GunuKur(int gun)
        {
            if (gun == gorevGun) return;
            bool ilk = gorevGun == int.MinValue; int acik = 0;
            Beklet(); GununGorevleri(gun);
            for (int i = 0; i < GOREV_N; i++)
            {
                if (!ilk && !Tamam(i)) { acik++; yas[i]++; if (ilerleme[i] > 0 && yas[i] < BIRIK) continue; }
                secim[i] = -1; ilerleme[i] = yas[i] = 0;
            }
            kuyruk = ilk ? 0 : Math.Min(GOREV_N, acik + kuyruk + GOREV_N * GunSay(gorevGun, gun) - GOREV_N);
            gorevGun = gun; alindi = 0; for (int i = 0; i < GOREV_N; i++) if (secim[i] < 0) Doldur(i, 0);
        }
        // Boş yeri günün göreviyle, o başka yerde varsa havuzdan sıradakiyle doldurur. İlk yer hep maç görevidir.
        void Doldur(int i, int adim)
        {
            if (i == 0) { secim[0] = adim == 0 ? gunun[0] : 1 - secim[0]; return; }
            int c = gunun[i] - 2 + adim * 3, m = HAVUZ.Length - 2;
            for (int k = 0; k < m; k++) { int a = 2 + (c + k) % m; bool var_ = false; for (int s = 1; s < GOREV_N; s++) if (s != i && secim[s] == a) var_ = true; if (!var_ && (adim == 0 || a != secim[i])) { secim[i] = a; return; } }
        }
        public bool YeniGorevVar { get { return kuyruk > 0; } }   // bitirdikçe yenisi gelecek mi
        // Önceki günden kalan, bitmiş ve alınmamış ödüller. Gün değişmeden hemen önce çağrılır: secim hâlâ eski günün görevleridir.
        public const int BEKLEYEN_TAVAN = 1 << 20;   // yalnız bozuk kayda karşı; oyuncu bu sayıya ulaşamaz
        public int BekleyenJeton { get { return bekleyenJeton; } }
        public int BekleyenGorev { get { return bekleyenGorev; } }
        void Beklet()
        {
            if (gorevGun == int.MinValue) return;
            for (int i = 0; i < GOREV_N; i++) if (Tamam(i) && !Alindi(i)) { bekleyenJeton = Math.Min(BEKLEYEN_TAVAN, bekleyenJeton + Gorev(i).odul); bekleyenGorev = Math.Min(BEKLEYEN_TAVAN, bekleyenGorev + 1); }
        }
        public int BekleyeniAl(Ilerleme il)
        {
            if (il == null || bekleyenJeton <= 0) return 0;
            int j = bekleyenJeton; il.jeton += j; bekleyenJeton = bekleyenGorev = 0; return j;
        }
        public GorevTanim Gorev(int i) { return HAVUZ[secim[Math.Max(0, Math.Min(GOREV_N - 1, i))]]; }
        public int Durum(int i) { return i >= 0 && i < GOREV_N ? Math.Min(ilerleme[i], Gorev(i).hedef) : 0; }
        public bool Tamam(int i) { return Durum(i) >= Gorev(i).hedef; }
        public bool Alindi(int i) { return i >= 0 && i < GOREV_N && (alindi & (1 << i)) != 0; }
        public int HazirGorevSayisi { get { int n = 0; for (int i = 0; i < GOREV_N; i++) if (Tamam(i) && !Alindi(i)) n++; return n; } }
        // Menüdeki "n ödül hazır": bugünün bitmiş görevleri + bekleyenler (hepsi tek düğmeyle alındığı için bir sayılır).
        public int HazirOdulSayisi { get { return HazirGorevSayisi + (bekleyenJeton > 0 ? 1 : 0); } }

        // Maç bitince: o maçın sayımları görevlere eklenir. Dönüş: bu maçla yeni tamamlanan görev sayısı.
        public int MacEkle(MacOzet oz, int gun)
        {
            GunuKur(gun); int yeni = 0;
            for (int i = 0; i < GOREV_N; i++)
            {
                bool once = Tamam(i);
                ilerleme[i] = Math.Min(ilerleme[i] + oz.Say(Gorev(i).tur), 1 << 20);
                if (!once && Tamam(i)) yeni++;
            }
            return yeni;
        }
        public int GorevAl(int i, Ilerleme il, int gun)
        {
            GunuKur(gun);
            if (il == null || !Tamam(i) || Alindi(i)) return 0;
            alindi |= 1 << i; int j = Gorev(i).odul; il.jeton += j;
            if (kuyruk > 0) { GununGorevleri(gorevGun); Doldur(i, kuyruk); kuyruk--; ilerleme[i] = yas[i] = 0; alindi &= ~(1 << i); }   // bekleyen görev yerini alır
            return j;
        }

        // ---- Kayıt ----  "PG1|hediyeGun|hediyeSira|gorevGun|alindi|i0,i1,i2[|bekleyenJeton,bekleyenGorev[|s0,s1,s2,y0,y1,y2,kuyruk]]"; bozuk → yeni.
        // Son iki alan 2026-12-31'de eklendi ve yalnız gerekince yazılır: görevleri günün görevleri olan ve bekleyeni olmayanın kaydı
        // eski biçimde kalır.
        const string SURUM = "PG1";
        public string Kaydet()
        {
            var c = System.Globalization.CultureInfo.InvariantCulture; var b = new StringBuilder(48);
            b.Append(SURUM).Append('|').Append(hediyeGun.ToString(c)).Append('|').Append(hediyeSira.ToString(c)).Append('|')
             .Append(gorevGun.ToString(c)).Append('|').Append(alindi.ToString(c)).Append('|');
            for (int i = 0; i < GOREV_N; i++) { if (i > 0) b.Append(','); b.Append(ilerleme[i].ToString(c)); }
            bool sade = kuyruk == 0; if (gorevGun != int.MinValue) { GununGorevleri(gorevGun); for (int i = 0; i < GOREV_N; i++) sade &= secim[i] == gunun[i] && yas[i] == 0; }
            if (bekleyenJeton > 0 || !sade) b.Append('|').Append(bekleyenJeton.ToString(c)).Append(',').Append(bekleyenGorev.ToString(c));
            if (!sade)
            {
                b.Append('|'); for (int i = 0; i < GOREV_N; i++) b.Append(secim[i].ToString(c)).Append(',');
                for (int i = 0; i < GOREV_N; i++) b.Append(yas[i].ToString(c)).Append(',');
                b.Append(kuyruk.ToString(c));
            }
            return b.ToString();
        }
        public static Gunluk Yukle(string s)
        {
            var r = new Gunluk();
            try
            {
                if (string.IsNullOrEmpty(s)) return r;
                var p = s.Split('|'); if (p.Length < 6 || p.Length > 8 || p[0] != SURUM) return r;
                int hg, hs, gg, al; if (!S(p[1], out hg) || !S(p[2], out hs) || !S(p[3], out gg) || !S(p[4], out al)) return new Gunluk();
                var ii = p[5].Split(','); if (ii.Length != GOREV_N) return new Gunluk();
                r.hediyeGun = hg; r.hediyeSira = Math.Max(0, hs);
                if (gg != int.MinValue) r.GunuKur(gg);
                r.alindi = al & ((1 << GOREV_N) - 1);
                for (int i = 0; i < GOREV_N; i++) { int v; if (!S(ii[i], out v)) return new Gunluk(); r.ilerleme[i] = Math.Max(0, v); }
                if (p.Length == 8)
                {
                    var g = p[7].Split(','); var v = new int[2 * GOREV_N + 1]; bool iyi = g.Length == v.Length; for (int i = 0; iyi && i < v.Length; i++) iyi = S(g[i], out v[i]);
                    for (int i = 0; iyi && i < GOREV_N; i++) { iyi = i == 0 ? v[0] == 0 || v[0] == 1 : v[i] >= 2 && v[i] < HAVUZ.Length; for (int k = 0; k < i; k++) if (v[k] == v[i]) iyi = false; }
                    if (iyi) { for (int i = 0; i < GOREV_N; i++) { r.secim[i] = v[i]; r.yas[i] = Math.Max(0, Math.Min(BIRIK, v[GOREV_N + i])); } r.kuyruk = Math.Max(0, Math.Min(GOREV_N, v[2 * GOREV_N])); }
                }
                if (p.Length >= 7)
                {
                    var bb = p[6].Split(','); int bj, bg; if (bb.Length != 2 || !S(bb[0], out bj) || !S(bb[1], out bg)) return r;
                    r.bekleyenJeton = Math.Max(0, Math.Min(BEKLEYEN_TAVAN, bj)); r.bekleyenGorev = Math.Max(0, Math.Min(BEKLEYEN_TAVAN, bg));
                }
                return r;
            }
            catch (Exception) { return new Gunluk(); }
        }
        static bool S(string s, out int v) { return int.TryParse(s, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out v); }
    }
}
