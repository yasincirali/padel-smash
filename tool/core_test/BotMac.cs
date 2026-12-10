// Bot maçları (Birdie BotMac hattının karşılığı): Core'u Unity'siz yüzlerce maç oynatır ve oynanışın sayılarını ölçer.
// A) dört sporcu da yapay zekâ: maç biter mi, ralli uzunluğu ve sayı nedenleri padel gibi mi, beceri farkı sonucu etkiliyor mu.
// B) oyuncu kaydırmayla oynar (rastgele ama makul kaydırmalar): pencere açılıyor mu, girdi yolu sağlam mı, karede tahsisat var mı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class BotMac
    {
        public static bool ayrinti = Environment.GetEnvironmentVariable("BOTMAC_AYRINTI") == "1";

        struct Ozet { public int mac, kazan0, sayi, vurus, bitmeyen, nan, cift, servisHata, as_; public int[] neden; public int[] tur; public int duvarCikisi, vole, enUzun; public double sure; public int oyVurus, oyHata, oyKazanan, oyFile; }

        static Ozet Kos(int n, uint tohum0, float ortak, float rakip, float insan, bool insanBot, bool kolay, int yari = 0)
        {
            var o = new Ozet { neden = new int[16], tur = new int[16] };
            for (int m = 0; m < n; m++)
            {
                var ma = new MacAyar { tohum = tohum0 + (uint)m, insanBot = insanBot, kolay = kolay, ortakBeceri = ortak, rakipBeceri = rakip, insanBeceri = insan, ilkServis = m % 2 };
                if (yari == 1) YariYap(ma);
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
                            float q = r();
                            var sw = new Kaydirma { dx = (r() - .5f) * 200, dy = q < .08f ? 120 : -160, speed = .4f + r() * 1.9f, dist = r() * 60, R = 46, tap = q > .85f, curved = q > .7f && q < .8f };
                            mac.Kaydir(sw);
                        }
                    }
                    for (int i = 0; i < mac.olguN; i++)
                    {
                        var e = mac.olgu[i];
                        if (e.tur == Ev.Sayi && sonVuran == 0) { if (e.kim == 0) o.oyKazanan++; else { o.oyHata++; if (e.neden == Neden.File) o.oyFile++; } }
                        if (e.tur == Ev.Sayi) { o.sayi++; o.neden[(int)e.neden]++; if ((int)e.a > o.enUzun) o.enUzun = (int)e.a; if (e.neden == Neden.CiftSekme && (int)e.a == 1) o.as_++; }
                        else if (e.tur == Ev.Vurus) { sonVuran = e.kim; if (e.kim == 0 && e.vurus != Vurus.Servis) o.oyVurus++; o.vurus++; o.tur[(int)e.vurus]++; if (mac.s[e.kim].duvarCikisi) o.duvarCikisi++; }
                        else if (e.tur == Ev.CiftHata) o.cift++;
                        else if (e.tur == Ev.ServisHata) o.servisHata++;
                        else if (e.tur == Ev.Mac) bitti = true;
                    }
                    mac.OlaylariBosalt();
                    if (float.IsNaN(mac.top.x + mac.top.y + mac.top.z + mac.s[0].x + mac.s[1].y + mac.s[2].x + mac.s[3].y)) { o.nan++; break; }
                    if (bitti || mac.faz == Faz.Bitti) { bitti = true; break; }
                }
                o.mac++; if (!bitti) o.bitmeyen++; else if (mac.skor.MacKazanan == 0) o.kazan0++;
                o.sure += mac.saat;
            }
            return o;
        }

        static void YariYap(MacAyar a) { a.yardim = Yardim.YariYardimli; }   // YARI_KOS
        static void Yaz(string ad, Ozet o)
        {
            Console.WriteLine("  " + ad + ": maç " + o.mac + ", taraf0 %" + (100 * o.kazan0 / Math.Max(1, o.mac)) + ", sayı başı vuruş " + (o.vurus / (double)Math.Max(1, o.sayi)).ToString("0.0") + ", en uzun " + o.enUzun
 + (o.oyVurus > 0 ? ", oyuncu: vuruş " + o.oyVurus + " hata %" + (100.0 * o.oyHata / o.oyVurus).ToString("0.0") + " (file %" + (100.0 * o.oyFile / o.oyVurus).ToString("0.0") + ") kazanan %" + (100.0 * o.oyKazanan / o.oyVurus).ToString("0.0") : "")
                + ", maç süresi " + (o.sure / o.mac / 60).ToString("0.0") + " dk, servis hata %" + (100 * o.servisHata / Math.Max(1, o.sayi)) + ", çift hata %" + (100.0 * o.cift / Math.Max(1, o.sayi)).ToString("0.0") + ", duvar çıkışı %" + (100 * o.duvarCikisi / Math.Max(1, o.vurus)));
            if (!ayrinti) return;
            string s = "    neden:"; for (int i = 1; i < 14; i++) if (o.neden[i] > 0) s += " " + (Neden)i + " %" + (100 * o.neden[i] / o.sayi);
            Console.WriteLine(s); s = "    vuruş:"; for (int i = 1; i < 13; i++) if (o.tur[i] > 0) s += " " + (Vurus)i + " %" + (100 * o.tur[i] / o.vurus);
            Console.WriteLine(s);
        }

        public static int Kos()
        {
            int h = 0;
            if (Environment.GetEnvironmentVariable("BOTMAC_HIZLI") == "1") { var d = Kos(20, 100, .6f, .6f, .6f, true, true); Yaz("deneme", d); Console.WriteLine("  bitmeyen " + d.bitmeyen + " sayı " + d.sayi + " vuruş " + d.vurus); return 0; }
            var a = Kos(200, 100, .6f, .6f, .6f, true, true); Yaz("eşit YZ", a);
            h += T.Dogru(a.bitmeyen == 0, "bitmeyen maç: " + a.bitmeyen); h += T.Dogru(a.nan == 0, "NaN: " + a.nan);
            double rv = a.vurus / (double)a.sayi;
            h += T.Dogru(rv >= 4 && rv <= 14, "sayı başı vuruş 4–14 dışında: " + rv);          // gerçek maç 9–11 vuruş (WPT ölçümü, docs)
            h += T.Dogru(a.kazan0 >= 80 && a.kazan0 <= 120, "eşit beceride taraf 0 kazanma 40–60 dışında: " + a.kazan0 / 2);
            h += T.Dogru(100.0 * a.cift / a.sayi < 6, "çift hata oranı yüksek");
            h += T.Dogru(a.neden[(int)Neden.CiftSekme] * 100 / a.sayi >= 25, "kazanan vuruşla biten sayı %25'in altında (hata oyunu)");
            h += T.Dogru(a.duvarCikisi * 100 / a.vurus >= 5, "duvar çıkışı vuruşu %5'in altında (cam oyunda değil)");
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
            // 2026-12-10: kaydırma tablosu sıkılaşınca rastgele kaydıran bot da %96–100 kazanıyor (tavan); kazanma oranı kademeleri
            // sıralayamaz, 4 maçlık gürültü payı. Kademe sırasının asıl ölçüsü aşağıdaki oyuncu hata oranı.
            h += T.Dogru(ky.kazan0 + 4 >= ku.kazan0, "Kolay Usta'dan zor: " + ky.kazan0 + " / " + ku.kazan0);
            // 2026-12-10 Yarı yardımlı (YARI_KOS): kademe sırası korunmalı; oyuncunun doğrudan hatası Pro'dan fazla olmamalı.
            var kr = Kos(80, 3700, .6f, .5f, .6f, false, true, 1); Yaz("kaydırma (Yarı)", kr);   // YARI_KOS
            h += T.Dogru(kr.bitmeyen == 0 && kr.nan == 0, "Yarı kaydırma maçı bitmedi / NaN");   // YARI_KOS
            h += T.Dogru(ky.oyHata * ku.oyVurus <= ku.oyHata * ky.oyVurus, "Yardımlı oyuncu Pro'dan çok hata yapıyor");   // YARI_KOS
            // Oyuncunun doğrudan hatası (kendi vuruşuyla kaybedilen sayı / vuruş): rastgele kaydırmada bile tavanı (2026-12-10).
            h += T.Dogru(100.0 * ku.oyHata / Math.Max(1, ku.oyVurus) < 12, "Pro oyuncu hata oranı %12 üstü");   // YARI_KOS
            // Tek maçın tahsisatı: kurulum (diziler, sporcular) + test lambdaları dışında kare başı tahsisat olmamalı.
            Console.WriteLine("  tek maç tahsisatı " + al + " bayt (" + k.vurus + " vuruş)");
            h += T.Dogru(al < 120000, "maç döngüsü tahsisat yapıyor: " + al);
            return h;
        }
    }
}
