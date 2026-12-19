// İlerleme çekirdeği testi (2026-12-10): yetenek bedelleri ve tavan, kayıt gidiş-dönüş (bozuk girdi dahil), satın alma kuralları,
// günün ilk galibiyeti, kariyer basamakları, Uygula değerleri, bonusların Mac'te oyuncuya uygulanması ve BotMac satırı:
// tavan yetenek biraz daha çok kazandırır ama zamanlama yetenekten önemlidir (iyi zamanlayan seviye 1, rastgele kaydıran
// tavan oyuncuyu açık farkla geçer). Sayılar tasarım sayfasından, tahmin, yasin onaylamadı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class IlerlemeTest
    {
        static Ilerleme Tavan()
        {
            var p = new Ilerleme { yetenekPuan = 75 };
            for (int y = 0; y < Ilerleme.YETENEK_N; y++) while (p.Yukselt((Yetenek)y)) { }
            return p;
        }

        public static int Kos()
        {
            int h = 0;
            if (Environment.GetEnvironmentVariable("ILERLEME_DENEY") == "1") return Deney();

            // ---- Yetenek bedeli ve tavan ----
            var p = new Ilerleme();
            h += T.Dogru(p.seviye == 1 && p.yetenekPuan == 0 && p.jeton == 0, "yeni oyuncu varsayılanı");
            h += T.Dogru(p.Bedel(Yetenek.Servis) == 2 && !p.Yukseltebilir(Yetenek.Servis) && !p.Yukselt(Yetenek.Servis), "puansız yükseltme");
            p.yetenekPuan = 15; int[] bek = { 2, 3, 4, 6 };
            for (int i = 0; i < 4; i++) { h += T.Dogru(p.Bedel(Yetenek.Kesik) == bek[i], "bedel seviye " + (i + 2)); h += T.Dogru(p.Yukselt(Yetenek.Kesik), "yükselt " + (i + 2)); }
            h += T.Dogru(p.yetenekPuan == 0 && p.YetenekSeviye(Yetenek.Kesik) == Ilerleme.SEVIYE_MAX, "yetenek başı 15 puan");
            p.yetenekPuan = 10;
            h += T.Dogru(p.Bedel(Yetenek.Kesik) == -1 && !p.Yukseltebilir(Yetenek.Kesik) && !p.Yukselt(Yetenek.Kesik) && p.yetenekPuan == 10, "tavan: bedel -1, puan harcanmaz");
            var t = Tavan();
            h += T.Dogru(t.yetenekPuan == 0, "hepsi 75 puan: kalan " + t.yetenekPuan);
            var t2 = new Ilerleme { yetenekPuan = 74 }; for (int y = 0; y < 5; y++) while (t2.Yukselt((Yetenek)y)) { }
            int toplamSv = 0; for (int y = 0; y < 5; y++) toplamSv += t2.YetenekSeviye((Yetenek)y);
            h += T.Dogru(toplamSv == 24, "74 puan tavana yetmez");
            var b3 = new Ilerleme { yetenekPuan = 5 }; b3.Yukselt(Yetenek.Servis); b3.Yukselt(Yetenek.Servis);
            h += T.Yakin(b3.Bonus(Yetenek.Servis), .04, 1e-6, "seviye 3 servis bonusu");
            h += T.Yakin(t.Bonus(Yetenek.Smac), .08, 1e-6, "tavan smaç bonusu");
            h += T.Yakin(t.Bonus(Yetenek.Ayak), .06, 1e-6, "tavan ayak bonusu");
            h += T.Yakin(new Ilerleme().Bonus(Yetenek.Cam), 0, 1e-9, "seviye 1 bonus 0");
            for (int y = 0; y < 5; y++) h += T.Dogru(Ilerleme.YetenekAd((Yetenek)y).Length > 0 && Ilerleme.YetenekAciklama((Yetenek)y).EndsWith("."), "yetenek metni " + y);

            // ---- Katalog ve satın alma ----
            string[] sac = { "kisa", "atkuyrugu", "yan", "topuz" };
            for (int sl = 0; sl < Ilerleme.SLOT_N; sl++)
            {
                var k = Ilerleme.Katalog((Slot)sl);
                h += T.Dogru(k.Length >= 4 && k[0].fiyat == 0 && k[0].kilitSeviye <= 1, "katalog " + sl + ": ≥4 öğe, öğe 0 ücretsiz");
                h += T.Dogru(p.Sahip((Slot)sl, 0) && p.Giyili((Slot)sl) == 0, "öğe 0 baştan sahip ve giyili " + sl);
                for (int i = 0; i < k.Length; i++) h += T.Dogru(k[i].id == i && k[i].slot == (Slot)sl && !string.IsNullOrEmpty(k[i].ad), "katalog id/slot " + sl + "/" + i);
                h += T.Dogru(Ilerleme.SlotAd((Slot)sl).Length > 0, "slot adı");
            }
            var ks = Ilerleme.Katalog(Slot.Sac);
            for (int i = 0; i < ks.Length; i++) h += T.Dogru(Array.IndexOf(sac, ks[i].anahtar) >= 0, "saç anahtarı karakterde yok: " + ks[i].anahtar);
            h += T.Dogru(Ilerleme.Katalog(Slot.Kiyafet)[0].renk == "#0b1630" && Ilerleme.Katalog(Slot.Aksesuar)[0].anahtar == "bant", "öğe 0 konsept görünümü (lacivert forma, limon bant)");
            var a = new Ilerleme();
            h += T.Dogru(!a.Giy(Slot.Raket, 1) && a.Giyili(Slot.Raket) == 0, "sahip olmadan giyilmez");
            h += T.Dogru(!a.Alabilir(Slot.Raket, 1) && !a.SatinAl(Slot.Raket, 1), "jetonsuz alınmaz");
            a.jeton = 5000;
            h += T.Dogru(!a.Alabilir(Slot.Raket, 0), "sahip olunan yeniden alınmaz");
            h += T.Dogru(!a.Alabilir(Slot.Raket, 99) && !a.Alabilir(Slot.Raket, -1) && !a.Sahip(Slot.Raket, 99), "geçersiz id");
            h += T.Dogru(a.SatinAl(Slot.Raket, 1) && a.jeton == 5000 - Ilerleme.Katalog(Slot.Raket)[1].fiyat && a.Giyili(Slot.Raket) == 1 && a.Sahip(Slot.Raket, 1), "satın al: jeton düşer, giyilir");
            h += T.Dogru(a.Giy(Slot.Raket, 0) && a.Giyili(Slot.Raket) == 0 && a.Giy(Slot.Raket, 1), "sahip olunan arası geçiş");
            int kilitli = -1; var kr = Ilerleme.Katalog(Slot.Raket); for (int i = 0; i < kr.Length; i++) if (kr[i].kilitSeviye > 1) { kilitli = i; break; }
            h += T.Dogru(kilitli > 0 && !a.Alabilir(Slot.Raket, kilitli), "seviye kilidi");
            a.seviye = kr[kilitli].kilitSeviye;
            h += T.Dogru(a.Alabilir(Slot.Raket, kilitli), "seviye gelince alınır");

            // ---- Maç ödülü, günün ilki, seviye ----
            var m = new Ilerleme();
            var o1 = m.MacBitti(true, 100);
            h += T.Dogru(o1.kazandi && o1.gununIlki && o1.yetenekPuan == 4 && o1.jeton == 60, "günün ilk galibiyeti 2+2 puan, 60 jeton");
            var o2 = m.MacBitti(true, 100);
            h += T.Dogru(!o2.gununIlki && o2.yetenekPuan == 2, "aynı gün ikinci galibiyet 2 puan");
            var o3 = m.MacBitti(false, 100);
            h += T.Dogru(!o3.gununIlki && o3.yetenekPuan == 1 && o3.jeton == 25, "yenilgi 1 puan, 25 jeton");
            var o4 = m.MacBitti(false, 101);
            h += T.Dogru(!o4.gununIlki && o4.yetenekPuan == 1, "yenilgi günün ilki sayılmaz");
            var o5 = m.MacBitti(true, 101);
            h += T.Dogru(o5.gununIlki && o5.yetenekPuan == 4, "ertesi gün yine günün ilki");
            h += T.Dogru(m.mac == 5 && m.galibiyet == 3 && m.yetenekPuan == 12 && m.jeton == 230 + Ilerleme.SeviyeOdul(2), "toplamlar (Sv 2 ödülü dahil, 2026-12-13): maç " + m.mac + " puan " + m.yetenekPuan + " jeton " + m.jeton);
            h += T.Dogru(m.seviye == 2 && m.xp == 190 - 100, "xp ve seviye: " + m.seviye + "/" + m.xp);
            h += T.Dogru(o2.seviyeAtladi && !o1.seviyeAtladi, "seviye atlama bayrağı (ikinci galibiyette 100 xp)");

            // ---- Kariyer ----
            var c = new Ilerleme();
            h += T.Dogru(Ilerleme.BasamakSayisi >= 5, "basamak sayısı");
            for (int i = 0; i < Ilerleme.BasamakSayisi; i++)
            {
                float r = Ilerleme.BasamakRakip(i);
                h += T.Dogru(r >= .3f - 1e-6f && r <= .9f + 1e-6f && Ilerleme.BasamakKort(i) >= 0 && Ilerleme.BasamakKort(i) <= 4 && Ilerleme.BasamakGalibiyet(i) > 0 && Ilerleme.BasamakAd(i).Length > 0, "basamak " + i);
                if (i > 0) h += T.Dogru(r > Ilerleme.BasamakRakip(i - 1), "rakip basamakla güçlenir " + i);
            }
            int g0 = Ilerleme.BasamakGalibiyet(0);
            for (int i = 0; i < g0 - 1; i++) { var ok = c.MacBitti(true, 200 + i); h += T.Dogru(!ok.basamakAtladi, "erken atlama"); }
            c.MacBitti(false, 300);
            h += T.Dogru(c.basamak == 0 && c.BasamakIlerleme == g0 - 1, "yenilgi ilerlemeyi geri almaz");
            var oc = c.MacBitti(true, 301);
            h += T.Dogru(oc.basamakAtladi && c.basamak == 1 && c.BasamakIlerleme == 0 && c.kort == Ilerleme.BasamakKort(1), "basamak atlama");
            var hz = c.MacBitti(true, 302, false);
            h += T.Dogru(!hz.basamakAtladi && c.BasamakIlerleme == 0 && hz.yetenekPuan > 0, "kariyer dışı maç basamak ilerletmez");
            for (int i = 0; i < 200; i++) c.MacBitti(true, 400 + i);
            h += T.Dogru(c.basamak == Ilerleme.BasamakSayisi - 1, "son basamakta kalır: " + c.basamak);

            // ---- Uygula ----
            var ay = new MacAyar(); var u = Tavan(); u.basamak = 2; u.Uygula(ay);
            h += T.Yakin(ay.rakipBeceri, Ilerleme.BasamakRakip(2), 1e-6, "Uygula rakip");
            h += T.Dogru(ay.ortakBeceri >= .5f && ay.ortakBeceri <= .85f, "Uygula ortak " + ay.ortakBeceri);
            h += T.Yakin(ay.yServis, .08, 1e-6, "Uygula servis"); h += T.Yakin(ay.ySmac, .08, 1e-6, "Uygula smaç");
            h += T.Yakin(ay.yKesik, .08, 1e-6, "Uygula kesik"); h += T.Yakin(ay.yCam, .08, 1e-6, "Uygula cam"); h += T.Yakin(ay.yAyak, .06, 1e-6, "Uygula ayak");
            var ay0 = new MacAyar(); new Ilerleme().Uygula(ay0);
            h += T.Dogru(ay0.yServis == 0 && ay0.ySmac == 0 && ay0.yKesik == 0 && ay0.yCam == 0 && ay0.yAyak == 0, "seviye 1 Uygula bonussuz");

            // ---- Kayıt ----
            var k1 = Tavan(); k1.jeton = 1234; k1.mac = 40; k1.galibiyet = 22; k1.seviye = 7; k1.xp = 55; k1.MacBitti(true, 20500);
            k1.jeton += 2000; k1.SatinAl(Slot.Sac, 3); k1.SatinAl(Slot.Kiyafet, 2); k1.SatinAl(Slot.Aksesuar, 1); k1.Giy(Slot.Kiyafet, 0);
            string s1 = k1.Kaydet(); var k2 = Ilerleme.Yukle(s1);
            h += T.Dogru(k2.Kaydet() == s1, "gidiş-dönüş aynı metin:\n    " + s1 + "\n    " + k2.Kaydet());
            h += T.Dogru(k2.Sahip(Slot.Sac, 3) && k2.Giyili(Slot.Sac) == 3 && k2.Giyili(Slot.Kiyafet) == 0 && k2.Sahip(Slot.Kiyafet, 2) && k2.YetenekSeviye(Yetenek.Ayak) == 5, "gidiş-dönüş alanları");
            h += T.Dogru(!k2.MacBitti(true, 20500).gununIlki, "günün ilki kayıttan sonra da hatırlanır");
            string def = new Ilerleme().Kaydet();
            string[] cop = { null, "", "çöp", "PI0|1|2", "PI2" + s1.Substring(3), s1 + "|9", s1.Replace("|", "||"), "PI1|x|0|0|0|0|0|0|0|0|0|1,1,1,1,1|1,1,1,1|0,0,0,0", s1.Substring(0, s1.Length / 2), "PI1|1|0|0|0|0|0|0|0|0|0|1,1,1|1,1,1,1|0,0,0,0", "\u0000￿|||" };
            foreach (var cs in cop)
            {
                Ilerleme y = null; bool firladi = false;
                try { y = Ilerleme.Yukle(cs); } catch (Exception) { firladi = true; }
                h += T.Dogru(!firladi && y != null && y.Kaydet() == def, "bozuk kayıt varsayılana düşmeli: " + (cs ?? "null"));
            }
            // Aralık dışı değerler sınıra çekilir, fırlatmaz.
            var sinir = Ilerleme.Yukle("PI1|0|999999|-5|-5|3|9|77|99|5|0|9,0,3,1,1|-1,255,0,0|9,5,0,0");
            h += T.Dogru(sinir.seviye == 1 && sinir.xp < sinir.XpHedef && sinir.jeton == 0 && sinir.galibiyet <= sinir.mac && sinir.kort <= 4 && sinir.basamak == Ilerleme.BasamakSayisi - 1, "aralık dışı alanlar");
            h += T.Dogru(sinir.YetenekSeviye(Yetenek.Servis) == 5 && sinir.YetenekSeviye(Yetenek.Smac) == 1 && sinir.Giyili(Slot.Sac) == 0 && sinir.Sahip(Slot.Sac, 3) && sinir.Sahip(Slot.Kiyafet, 4) && sinir.Giyili(Slot.Kiyafet) == 0, "aralık dışı yetenek/sahiplik/giyili");

            // ---- Bonuslar Mac'te yalnız oyuncuya ----
            var mb0 = new Mac(new MacAyar()); var mb1 = new Mac(new MacAyar { yAyak = .06f, yServis = .08f });
            h += T.Yakin(mb1.s[0].hiz, mb0.s[0].hiz * 1.06, 1e-4, "ayak hızı oyuncuda");
            h += T.Dogru(mb1.s[1].hiz == mb0.s[1].hiz && mb1.s[2].hiz == mb0.s[2].hiz, "ayak hızı yalnız oyuncuda");
            float v0 = ServisHizi(new MacAyar()), v1 = ServisHizi(new MacAyar { yServis = .08f });
            Console.WriteLine("  servis hızı seviye 1 " + v0.ToString("0.00") + " m/s, tavan " + v1.ToString("0.00") + " m/s (×" + (v1 / v0).ToString("0.000") + ")");
            h += T.Dogru(v0 > 0 && v1 / v0 > 1.05f && v1 / v0 < 1.11f, "servis bonusu hıza yansımıyor");

            // ---- BotMac: zamanlama > yetenek ----
            // Ölçüm (2026-12-10, tohum 9100, 120 maç, rakip .85): sayı kazanma akıllı seviye 1 %50,6 → tavan %53,2 (maç %55 → %64);
            // rastgele kaydıran tavan %35,3 (maç %2). Yetenek etkisi küçük ve gürültüye yakın: tohum 8100 / 80 maçta fark 0 çıktı
            // (sayı başına standart hata ≈ %0,75). Tek tek (ILERLEME_DENEY=1): ayak +1,1, cam +0,6, servis/smaç/kesik ≈ 0.
            // 2026-12-13 (file önü duruşu 2,0 m): 120 maçta %51,0 → %50,6 çıktı (gürültü), 240 maçta %50,6 → %51,3 (maç %54 → %58),
            // 360 maçta %50,5 → %51,3. Ölçüm 120 → 240 maça çıktı (~2,5 dk); eşik aynı. Etki hâlâ küçük (A4 kararı yasin'de).
            // Bu bilinçli: tasarım "zamanlama yetenekten önemli" der; yetenek hissedilir olsun istenirse oranlar Ilerleme'de büyür.
            bool hizli = Environment.GetEnvironmentVariable("BOTMAC_HIZLI") == "1";
            int n = hizli ? 16 : int.Parse(Environment.GetEnvironmentVariable("ILERLEME_N") ?? "240"); const float R = .85f;
            Action<MacAyar> tavanAyar = x => { var tv = Tavan(); tv.basamak = 0; x.yServis = tv.Bonus(Yetenek.Servis); x.ySmac = tv.Bonus(Yetenek.Smac); x.yKesik = tv.Bonus(Yetenek.Kesik); x.yCam = tv.Bonus(Yetenek.Cam); x.yAyak = tv.Bonus(Yetenek.Ayak); };
            var a1 = BotMac.Kos(n, 9100, .6f, R, .6f, false, false, 0, BotMac.Bot.Akilli); BotMac.Yaz("ilerleme akıllı seviye 1 / .85", a1);
            var a5 = BotMac.Kos(n, 9100, .6f, R, .6f, false, false, 0, BotMac.Bot.Akilli, tavanAyar); BotMac.Yaz("ilerleme akıllı tavan / .85", a5);
            var r5 = BotMac.Kos(n, 9100, .6f, R, .6f, false, false, 0, BotMac.Bot.Rastgele, tavanAyar); BotMac.Yaz("ilerleme rastgele tavan / .85", r5);
            double p1 = 100.0 * a1.sayi0 / a1.sayi, p5 = 100.0 * a5.sayi0 / a5.sayi, pr = 100.0 * r5.sayi0 / r5.sayi;
            Console.WriteLine("  sayı kazanma: akıllı seviye 1 %" + p1.ToString("0.0") + ", akıllı tavan %" + p5.ToString("0.0") + ", rastgele tavan %" + pr.ToString("0.0")
                + " · maç: %" + 100 * a1.kazan0 / a1.mac + " / %" + 100 * a5.kazan0 / a5.mac + " / %" + 100 * r5.kazan0 / r5.mac);
            h += T.Dogru(a5.bitmeyen + a1.bitmeyen + r5.bitmeyen == 0 && a5.nan + r5.nan == 0, "bonuslu maç bitmedi / NaN");
            if (!hizli)
            {
                h += T.Dogru(p5 > p1, "tavan yetenek sayı kazanmayı artırmıyor: %" + p1.ToString("0.0") + " → %" + p5.ToString("0.0"));
                h += T.Dogru(p5 - p1 < 10, "yetenek etkisi çok büyük (zamanlamayı ezer): +" + (p5 - p1).ToString("0.0"));
                h += T.Dogru(p1 > pr + 10 && a1.kazan0 > r5.kazan0, "rastgele kaydıran tavan oyuncu iyi zamanlayan seviye 1'e yaklaşıyor: %" + pr.ToString("0.0") + " / %" + p1.ToString("0.0"));
            }
            return h;
        }

        // Yetenek başına etki (ILERLEME_DENEY=1, iddiasız): tek yetenek tavanda, diğerleri seviye 1; sayı kazanma oranı.
        static int Deney()
        {
            int n = 120; float R = .85f; var bot = Environment.GetEnvironmentVariable("ILERLEME_BOT") == "r" ? BotMac.Bot.Rastgele : BotMac.Bot.Akilli;
            if (bot == BotMac.Bot.Rastgele) R = .5f;
            string[] ad = { "yok", "servis", "smaç", "kesik", "cam", "ayak", "hepsi" };
            for (int k = 0; k < ad.Length; k++)
            {
                int kk = k;
                var o = BotMac.Kos(n, 9100, .6f, R, .6f, false, false, 0, bot, x => { if (kk == 1 || kk == 6) x.yServis = .08f; if (kk == 2 || kk == 6) x.ySmac = .08f; if (kk == 3 || kk == 6) x.yKesik = .08f; if (kk == 4 || kk == 6) x.yCam = .08f; if (kk == 5 || kk == 6) x.yAyak = .06f; });
                Console.WriteLine("  " + ad[k] + ": sayı %" + (100.0 * o.sayi0 / o.sayi).ToString("0.0") + " (" + o.sayi + "), maç %" + 100 * o.kazan0 / o.mac + ", oyuncu hata %" + (100.0 * o.oyHata / Math.Max(1, o.oyVurus)).ToString("0.0") + " kazanan %" + (100.0 * o.oyKazanan / Math.Max(1, o.oyVurus)).ToString("0.0"));
            }
            return 0;
        }

        // Oyuncu servisini aynı tohum ve aynı kaydırmayla at; topun vuruş anındaki hızı.
        static float ServisHizi(MacAyar ay)
        {
            ay.tohum = 77; ay.ilkServis = 0; var m = new Mac(ay);
            for (int i = 0; i < 600 && m.faz == Faz.ServisBekle; i++)
            {
                m.Guncelle(1f / 60f);
                if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0 && m.KaydirServis(0, -160, 1.2f))
                {   // 2026-12-12: kaydırma topu bırakır, vuruş sekmeden sonra (Mac.ServisBirak); hız vuruş adımında okunur
                    for (int j = 0; j < 240 && m.faz == Faz.ServisBekle; j++) m.Guncelle(1f / 240f);
                    return m.faz == Faz.Ralli && m.ralliVurus == 1 ? m.top.Hiz() : -1;
                }
            }
            return -1;
        }
    }
}
