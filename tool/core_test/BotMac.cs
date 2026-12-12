// Bot maçları (Birdie BotMac hattının karşılığı): Core'u Unity'siz yüzlerce maç oynatır ve oynanışın sayılarını ölçer.
// A) dört sporcu da yapay zekâ: maç biter mi, ralli uzunluğu ve sayı nedenleri padel gibi mi, beceri farkı sonucu etkiliyor mu.
// B) oyuncu kaydırmayla oynar: pencere açılıyor mu, girdi yolu sağlam mı, karede tahsisat var mı.
// C) denge (2026-12-10): rastgele kaydıran, makul + iyi zamanlayan ve yalnız dokunan bot; kim kime ne oranda kazanıyor, arcade
//    durumu (güç vuruşu, ödül) tutarlı mı. Tablo: BOTMAC_DENGE=1 (40 maç, iddiasız).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class BotMac
    {
        public static bool ayrinti = Environment.GetEnvironmentVariable("BOTMAC_AYRINTI") == "1";

        internal struct Ozet { public int mac, kazan0, sayi, vurus, bitmeyen, nan, cift, servisHata, as_; public int[] neden; public int[] tur; public int duvarCikisi, vole, enUzun; public double sure; public int oyVurus, oyHata, oyKazanan, oyFile; public int[] kv, kh, kk; public int guc, gucHazirsiz, odulYanlis, zincirMax; public int[] odul; public int sayi0; public int govde, govde0, refleks, govdeIska; }

        // Oyuncu botları (2026-12-10 denge): Rastgele = jest, yön ve zamanlama rastgele (beceri yok); Akilli = duruma uyan jest,
        // çoğunlukla tam orta zamanlama; Dokunus = yalnız dokunur (Yardımlı'da gerçek acemi).
        public enum Bot { Rastgele, Akilli, Dokunus }

        // ayarla (2026-12-10, IlerlemeTest): maç ayarına ek değişiklik (yetenek bonusları); null = eski davranış.
        internal static Ozet Kos(int n, uint tohum0, float ortak, float rakip, float insan, bool insanBot, bool kolay, int yari = 0, Bot bot = Bot.Rastgele, Action<MacAyar> ayarla = null)
        {
            var o = new Ozet { neden = new int[16], tur = new int[16], kv = new int[4], kh = new int[4], kk = new int[4], odul = new int[4] };
            for (int m = 0; m < n; m++)
            {
                var ma = new MacAyar { tohum = tohum0 + (uint)m, insanBot = insanBot, kolay = kolay, ortakBeceri = ortak, rakipBeceri = rakip, insanBeceri = insan, ilkServis = m % 2 };
                if (yari == 1) YariYap(ma);
                if (ayarla != null) ayarla(ma);
                var mac = new Mac(ma); int sonVuran = -1;
                uint rs = tohum0 * 7919u + (uint)m | 1u; Func<float> r = () => { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; };
                int kare = 0; const float dt = 1f / 60f; bool bitti = false;
                while (kare++ < 60 * 60 * 40)
                {
                    mac.Guncelle(dt);
                    if (!insanBot)
                    {   // Oyuncu botu: servis sırası ondaysa atar; top erişimdeyken ve plan anı geldiyse kaydırır.
                        if (mac.faz == Faz.ServisBekle && mac.servisci == 0 && mac.araT <= 0) mac.KaydirServis((r() - .5f) * 120, -160, .8f + r() * 1.2f);
                        bool uz;
                        if (mac.faz == Faz.Ralli && mac.Erisim(mac.s[0], out uz) && (mac.alan != 0 || mac.saat >= mac.planT - .03f))
                        {
                            mac.Kaydir(bot == Bot.Akilli ? Akilli(mac, r) : bot == Bot.Dokunus ? new Kaydirma { dy = -1, dist = r() * 60, R = 46, tap = true } : Rastgele(r));
                        }
                    }
                    for (int i = 0; i < mac.olguN; i++)
                    {
                        var e = mac.olgu[i];
                        // Arcade (2026-12-10): güç vuruşu yalnız oyuncuda ve yalnız güç hazırken; ödül yalnız oyuncunun kendi vuruşuyla kazandığı sayıda.
                        if (e.tur == Ev.Vurus && e.guc) { o.guc++; if (e.kim != 0) o.gucHazirsiz++; }
                        if (e.tur == Ev.Sayi && e.odul != Odul.Yok) { o.odul[(int)e.odul]++; if (e.kim != 0 || sonVuran != 0) o.odulYanlis++; }
                        if (e.tur == Ev.Sayi && sonVuran >= 0) { if (e.kim == sonVuran / 2) o.kk[sonVuran]++; else o.kh[sonVuran]++; }
                        if (e.tur == Ev.Vurus && e.vurus != Vurus.Servis) o.kv[e.kim]++;
                        if (e.tur == Ev.Sayi && sonVuran == 0) { if (e.kim == 0) o.oyKazanan++; else { o.oyHata++; if (e.neden == Neden.File) o.oyFile++; } }
                        if (e.tur == Ev.Sayi && e.kim == 0) o.sayi0++;
                        if (e.tur == Ev.OyuncuTemas) { o.govde++; if (e.kim == 0) o.govde0++; }
                        if (e.tur == Ev.Sayi) { o.sayi++; o.neden[(int)e.neden]++; if ((int)e.a > o.enUzun) o.enUzun = (int)e.a; if (e.neden == Neden.CiftSekme && (int)e.a == 1) o.as_++; }
                        else if (e.tur == Ev.Vurus) { sonVuran = e.kim; if (e.kim == 0 && e.vurus != Vurus.Servis) o.oyVurus++; o.vurus++; o.tur[(int)e.vurus]++; if (mac.s[e.kim].duvarCikisi) o.duvarCikisi++; }
                        else if (e.tur == Ev.CiftHata) o.cift++;
                        else if (e.tur == Ev.ServisHata) o.servisHata++;
                        else if (e.tur == Ev.Mac) bitti = true;
                    }
                    if (mac.zincir > o.zincirMax) o.zincirMax = mac.zincir;
                    mac.OlaylariBosalt();
                    if (float.IsNaN(mac.top.x + mac.top.y + mac.top.z + mac.s[0].x + mac.s[1].y + mac.s[2].x + mac.s[3].y)) { o.nan++; break; }
                    if (bitti || mac.faz == Faz.Bitti) { bitti = true; break; }
                }
                o.mac++; if (!bitti) o.bitmeyen++; else if (mac.skor.MacKazanan == 0) o.kazan0++;
                o.sure += mac.saat; o.refleks += mac.RefleksN; o.govdeIska += mac.GovdeIskaN;
            }
            return o;
        }

        static Kaydirma Rastgele(Func<float> r)
        {
            float q = r();
            return new Kaydirma { dx = (r() - .5f) * 200, dy = q < .08f ? 120 : -160, speed = .4f + r() * 1.9f, dist = r() * 60, R = 46, tap = q > .85f, curved = q > .7f && q < .8f };
        }

        // Makul oyuncu: baş üstünde fileye yakın ve yüksekse smaç, değilse bandeja; file önünde yüksek topa sert vole, alçağa
        // orta vole; dipte rakip filedeyse lob/chiquita, dipteyse drive; camdan dönen yüksek topa bajada. %80 tam orta zamanlama.
        internal static Kaydirma Akilli(Mac mac, Func<float> r)
        {
            float z = mac.top.z, yf = Math.Abs(mac.top.y), q = r(); bool vole = mac.kural.sek == 0, rf = mac.filede[1], cam = mac.kural.duvarSonrasi;
            float dist = r() < .8f ? r() * 15 : 15 + r() * 25, dx = (r() - .5f) * 160, hiz = 1.2f, dy = -160;
            if (z > Mac.BAS_USTU_Z) hiz = yf < 4.5f && z > 2.2f ? 2.2f : 1.2f;
            else if (vole && yf < Mac.FILE_ONU) hiz = z > 1f && q < .6f ? 2.2f : 1.2f;
            else if (cam && z > 1.5f) hiz = 2.2f;
            else if (rf) { if (q < .6f) hiz = .5f; else if (q < .85f) dy = 120; }
            else if (q > .8f) hiz = .5f;
            return new Kaydirma { dx = dx, dy = dy, speed = hiz, dist = dist, R = 46 };
        }

        // Topun oyuncuya değdiği sayı, 100 sayıda (2026-12-12). Gerçek maçta nadir (gözlem, tahmin: < %2); YZ konumlanması
        // değişmedi, ölçülür: oran yükselirse ralli yolu sporcuların içinden geçiyor demektir (EvKonumu / duruş).
        // Iskadan sonra gelen temas ayrı: YZ'nin raketi topu geçti (eskiden aynı sayı ikinci sekmeyle biterdi, kazanan aynı), yalnız
        // nedenin adı değişti. Ölçüt "temiz" gövde temasıdır: kimse ıskalamadan topun bir sporcuya değmesi.
        internal static double Govde(Ozet o) { return 100.0 * (o.govde - o.govdeIska) / Math.Max(1, o.sayi); }

        static void YariYap(MacAyar a) { a.yardim = Yardim.YariYardimli; }   // YARI_KOS
        internal static void Yaz(string ad, Ozet o)
        {
            Console.WriteLine("  " + ad + ": maç " + o.mac + ", taraf0 %" + (100 * o.kazan0 / Math.Max(1, o.mac)) + ", sayı başı vuruş " + (o.vurus / (double)Math.Max(1, o.sayi)).ToString("0.0") + ", en uzun " + o.enUzun
 + (o.oyVurus > 0 ? ", oyuncu: vuruş " + o.oyVurus + " hata %" + (100.0 * o.oyHata / o.oyVurus).ToString("0.0") + " (file %" + (100.0 * o.oyFile / o.oyVurus).ToString("0.0") + ") kazanan %" + (100.0 * o.oyKazanan / o.oyVurus).ToString("0.0") : "")
                + ", maç süresi " + (o.sure / o.mac / 60).ToString("0.0") + " dk, servis hata %" + (100 * o.servisHata / Math.Max(1, o.sayi)) + ", çift hata %" + (100.0 * o.cift / Math.Max(1, o.sayi)).ToString("0.0") + ", duvar çıkışı %" + (100 * o.duvarCikisi / Math.Max(1, o.vurus)) + ", gövde temiz " + Govde(o).ToString("0.00") + "/100 sayı (toplam " + (100.0 * o.govde / Math.Max(1, o.sayi)).ToString("0.00") + ", ıskadan sonra " + o.govdeIska + "/" + o.govde + ", oyuncuya " + o.govde0 + ", refleks vuruş " + o.refleks + ")");
            if (!ayrinti) return;
            string k = "    sporcu (vuruş/hata%/kazanan%):"; for (int i = 0; i < 4; i++) k += " " + i + ":" + o.kv[i] + "/" + (100.0 * o.kh[i] / Math.Max(1, o.kv[i])).ToString("0.0") + "/" + (100.0 * o.kk[i] / Math.Max(1, o.kv[i])).ToString("0.0");
            Console.WriteLine(k);
            Console.WriteLine("    arcade: güç vuruşu " + o.guc + ", en uzun zincir " + o.zincirMax + ", ödül duvar çıkışı " + o.odul[(int)Odul.DuvarCikisi] + " · x3 " + o.odul[(int)Odul.PorTres] + " · x4 " + o.odul[(int)Odul.PorCuatro]);
            string s = "    neden:"; for (int i = 1; i < 16; i++) if (o.neden[i] > 0) s += " " + (Neden)i + " %" + (100 * o.neden[i] / o.sayi);
            Console.WriteLine(s); s = "    vuruş:"; for (int i = 1; i < 13; i++) if (o.tur[i] > 0) s += " " + (Vurus)i + " %" + (100 * o.tur[i] / o.vurus);
            Console.WriteLine(s);
        }

        // Denge tablosu (BOTMAC_DENGE=1, 40 maç): oyuncu botu × yardım kademesi × rakip becerisi. Ortak hep .6 (oyunun varsayılanı).
        static int Denge(int n)
        {
            Yaz("denge YZ .6 / rakip .5", Kos(n, 6000, .6f, .5f, .6f, true, true));
            Yaz("denge rastgele Yardımlı / .5", Kos(n, 6100, .6f, .5f, .6f, false, true, 0, Bot.Rastgele));
            Yaz("denge rastgele Yarı / .5", Kos(n, 6200, .6f, .5f, .6f, false, true, 1, Bot.Rastgele));
            Yaz("denge rastgele Pro / .5", Kos(n, 6300, .6f, .5f, .6f, false, false, 0, Bot.Rastgele));
            Yaz("denge akıllı Pro / .5", Kos(n, 6400, .6f, .5f, .6f, false, false, 0, Bot.Akilli));
            Yaz("denge akıllı Pro / .85", Kos(n, 6500, .6f, .85f, .6f, false, false, 0, Bot.Akilli));
            Yaz("denge akıllı Yardımlı / .5", Kos(n, 6600, .6f, .5f, .6f, false, true, 0, Bot.Akilli));
            Yaz("denge dokunuş Yardımlı / .5", Kos(n, 6700, .6f, .5f, .6f, false, true, 0, Bot.Dokunus));
            return 0;
        }

        public static int Kos()
        {
            int h = 0;
            if (Environment.GetEnvironmentVariable("BOTMAC_DENGE") == "1") return Denge(40);
            if (Environment.GetEnvironmentVariable("BOTMAC_HIZLI") == "1") { var d = Kos(20, 100, .6f, .6f, .6f, true, true); Yaz("deneme", d); Console.WriteLine("  bitmeyen " + d.bitmeyen + " sayı " + d.sayi + " vuruş " + d.vurus); return 0; }
            var a = Kos(200, 100, .6f, .6f, .6f, true, true); Yaz("eşit YZ", a);
            h += T.Dogru(a.bitmeyen == 0, "bitmeyen maç: " + a.bitmeyen); h += T.Dogru(a.nan == 0, "NaN: " + a.nan);
            double rv = a.vurus / (double)a.sayi;
            h += T.Dogru(rv >= 4 && rv <= 14, "sayı başı vuruş 4–14 dışında: " + rv);          // gerçek maç 9–11 vuruş (WPT ölçümü, docs)
            h += T.Dogru(a.kazan0 >= 80 && a.kazan0 <= 120, "eşit beceride taraf 0 kazanma 40–60 dışında: " + a.kazan0 / 2);
            h += T.Dogru(100.0 * a.cift / a.sayi < 6, "çift hata oranı yüksek");
            // 2026-12-12: ıskadan sonra gövdeye değen top da bu sınıftadır (eskiden aynı sayı ikinci sekmeyle bitiyordu).
            h += T.Dogru((a.neden[(int)Neden.CiftSekme] + a.govdeIska) * 100 / a.sayi >= 25, "kazanan vuruşla biten sayı %25'in altında (hata oyunu)");
            h += T.Dogru(a.duvarCikisi * 100 / a.vurus >= 5, "duvar çıkışı vuruşu %5'in altında (cam oyunda değil)");
            h += T.Dogru(Govde(a) < 2, "eşit YZ: top oyuncuya değen sayı 100'de 2'den çok: " + Govde(a).ToString("0.00"));
            var g = Kos(120, 500, .85f, .4f, .85f, true, true); Yaz("güçlü çift", g);
            h += T.Dogru(g.kazan0 * 100 / g.mac >= 70, "beceri farkı sonucu belirlemiyor: %" + g.kazan0 * 100 / g.mac);
            var z = Kos(120, 900, .4f, .85f, .4f, true, true); Yaz("zayıf çift", z);
            h += T.Dogru(z.kazan0 * 100 / z.mac <= 30, "zayıf çift fazla kazanıyor: %" + z.kazan0 * 100 / z.mac);

            long al0 = GC.GetAllocatedBytesForCurrentThread();
            var k = Kos(1, 4242, .6f, .5f, .6f, false, true);
            long al = GC.GetAllocatedBytesForCurrentThread() - al0;
            var ky = Kos(80, 3000, .6f, .5f, .6f, false, true); Yaz("kaydırma (Kolay)", ky);
            h += T.Dogru(ky.bitmeyen == 0 && ky.nan == 0, "kaydırma maçı bitmedi / NaN");
            var ku = Kos(80, 3500, .6f, .5f, .6f, false, false); Yaz("kaydırma (Usta)", ku);
            h += T.Dogru(ku.bitmeyen == 0 && ku.nan == 0, "Usta kaydırma maçı bitmedi / NaN");
            // Kademe sırası: Yardımlı Pro'dan kolay (4 maçlık gürültü payı). 2026-12-10 öncesi rastgele kaydıran bot her kademede
            // %96–100 kazanıyordu (tavan); dengeden sonra kazanma oranı kademeleri sıralar.
            h += T.Dogru(ky.kazan0 + 4 >= ku.kazan0, "Kolay Usta'dan zor: " + ky.kazan0 + " / " + ku.kazan0);
            // 2026-12-10 Yarı yardımlı (YARI_KOS): kademe sırası korunmalı; oyuncunun doğrudan hatası Pro'dan fazla olmamalı.
            var kr = Kos(80, 3700, .6f, .5f, .6f, false, true, 1); Yaz("kaydırma (Yarı)", kr);   // YARI_KOS
            h += T.Dogru(kr.bitmeyen == 0 && kr.nan == 0, "Yarı kaydırma maçı bitmedi / NaN");   // YARI_KOS
            h += T.Dogru(ky.oyHata * ku.oyVurus <= ku.oyHata * ky.oyVurus, "Yardımlı oyuncu Pro'dan çok hata yapıyor");   // YARI_KOS
            // Oyuncunun doğrudan hatası (kendi vuruşuyla kaybedilen sayı / vuruş). 2026-12-10 dengesinden sonra rastgele kaydırmanın
            // hatası bilerek var (kötü zamanlama ve uyumsuz jest hata yapar; ölçüm Pro ≈ %10): bant, ne sıfır ne haksız ıska yağmuru.
            double kuH = 100.0 * ku.oyHata / Math.Max(1, ku.oyVurus);
            h += T.Dogru(Govde(ky) < 2 && Govde(ku) < 2 && Govde(kr) < 2, "kaydırma: top oyuncuya değen sayı 100'de 2'den çok: " + Govde(ky).ToString("0.00") + " / " + Govde(ku).ToString("0.00") + " / " + Govde(kr).ToString("0.00"));
            h += T.Dogru(kuH >= 4 && kuH < 16, "Pro rastgele oyuncu hata oranı %4–16 dışında: " + kuH.ToString("0.0"));   // YARI_KOS

            // Denge (2026-12-10; hedef: beceri isteyen arcade). Ortak .6, rakip .5 (oyunun varsayılanı); .85 = güçlü rakip.
            // Rastgele kaydıran (jest/yön/zamanlama rastgele) Yarı ve Pro'da %15–35 kazanmalı (gürültü payıyla 10–40, 80 maç);
            // Yardımlı bağışlayıcı (ölçüm ≈ %50) ama tavan değil. Makul jest + çoğunlukla tam orta zamanlama .5'i açık yener,
            // .85'e karşı başa baş; yalnız dokunan acemi Yardımlı'da uzun ralli oynar ve oyunda kalır.
            h += T.Dogru(ku.kazan0 * 100 / ku.mac >= 10 && ku.kazan0 * 100 / ku.mac <= 40, "rastgele Pro / .5 kazanma %10–40 dışında: %" + ku.kazan0 * 100 / ku.mac);
            h += T.Dogru(kr.kazan0 * 100 / kr.mac >= 10 && kr.kazan0 * 100 / kr.mac <= 45, "rastgele Yarı / .5 kazanma %10–45 dışında: %" + kr.kazan0 * 100 / kr.mac);
            h += T.Dogru(ky.kazan0 * 100 / ky.mac <= 70, "rastgele Yardımlı / .5 tavana yakın: %" + ky.kazan0 * 100 / ky.mac);
            var ap = Kos(40, 6400, .6f, .5f, .6f, false, false, 0, Bot.Akilli); Yaz("akıllı (Pro) / .5", ap);
            h += T.Dogru(ap.kazan0 * 100 / ap.mac >= 80, "akıllı oyuncu .5'i açık yenmiyor: %" + ap.kazan0 * 100 / ap.mac);
            var au = Kos(40, 6500, .6f, .85f, .6f, false, false, 0, Bot.Akilli); Yaz("akıllı (Pro) / .85", au);
            h += T.Dogru(au.kazan0 * 100 / au.mac >= 35 && au.kazan0 * 100 / au.mac <= 70, "akıllı / .85 başa baş değil (%35–70): %" + au.kazan0 * 100 / au.mac);
            var dk = Kos(40, 6700, .6f, .5f, .6f, false, true, 0, Bot.Dokunus); Yaz("dokunuş (Yardımlı) / .5", dk);
            h += T.Dogru(dk.vurus >= 11.0 * dk.sayi && dk.kazan0 * 100 / dk.mac >= 25, "yalnız dokunan acemi Yardımlı'da kısa ralli ya da hep kaybediyor: " + (dk.vurus / (double)dk.sayi).ToString("0.0") + " vuruş, %" + dk.kazan0 * 100 / dk.mac);
            // Arcade durumu: güç vuruşu oyuncuda ve zincirden; tam orta ustası daha çok güç vuruşu yapar; ödül tutarlı ve oluyor.
            h += T.Dogru(ap.gucHazirsiz == 0 && ky.gucHazirsiz == 0, "güç vuruşu oyuncu dışında");
            h += T.Dogru(ap.guc > 0 && ap.guc * ku.oyVurus > 2 * ku.guc * ap.oyVurus, "güç vuruşu tam orta zinciriyle gelmiyor: akıllı " + ap.guc + " / rastgele " + ku.guc);
            h += T.Dogru(ap.odulYanlis + ku.odulYanlis + ky.odulYanlis + kr.odulYanlis == 0, "ödül oyuncunun kazandığı sayı dışında");
            int duvarOdul = ap.odul[(int)Odul.DuvarCikisi] + ku.odul[(int)Odul.DuvarCikisi] + ky.odul[(int)Odul.DuvarCikisi] + kr.odul[(int)Odul.DuvarCikisi];
            h += T.Dogru(duvarOdul > 0, "duvar çıkışı ödülü hiç olmadı");
            // Tek maçın tahsisatı: kurulum (diziler, sporcular) + test lambdaları dışında kare başı tahsisat olmamalı.
            Console.WriteLine("  tek maç tahsisatı " + al + " bayt (" + k.vurus + " vuruş)");
            h += T.Dogru(al < 120000, "maç döngüsü tahsisat yapıyor: " + al);
            return h;
        }
    }
}
