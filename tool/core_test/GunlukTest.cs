// Günlük hediye, görevler, seviye ödülü (2026-12-13, padel tur 3; karar tablosu /mnt/project-files/padel/arge/tur-3.md).
// Kilitler: hediye günde bir, gün kaçırınca sıfırlanmaz; görevler gün numarasından belirli ve her gün bitirilebilir bir maç
// görevi içerir; görev ödülü bir kez alınır; kayıt gidiş-dönüş; bir bot maçında MacOzet sayımları olaylarla tutarlı; seviye
// atlayınca jeton verilir. Sayılar tahmin, yasin onaylamadı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class GunlukTest
    {
        public static int Kos()
        {
            int h = 0;
            // ---- Hediye ----
            var il = new Ilerleme(); var g = new Gunluk();
            h += T.Dogru(g.HediyeHazir(100) && g.HediyeAl(il, 100) == Gunluk.HEDIYE[0] && il.jeton == Gunluk.HEDIYE[0], "ilk hediye");
            h += T.Dogru(!g.HediyeHazir(100) && g.HediyeAl(il, 100) == 0, "aynı gün ikinci hediye yok");
            h += T.Dogru(g.HediyeAl(il, 105) == Gunluk.HEDIYE[1], "gün kaçırınca sıfırlanmaz, sıradaki hediye");
            for (int d = 106; d < 111; d++) g.HediyeAl(il, d);
            h += T.Dogru(g.SiradakiHediye == 0, "7 gün sonra liste başa döner: " + g.SiradakiHediye);

            // ---- Görev seçimi ----
            int farkli = 0;
            for (int d = 0; d < 200; d++)
            {
                var a = new Gunluk(); a.GunuKur(d); var b = new Gunluk(); b.GunuKur(d);
                bool ayni = true, kolay = false, tekrar = false;
                for (int i = 0; i < Gunluk.GOREV_N; i++)
                {
                    if (a.Gorev(i).tur != b.Gorev(i).tur) ayni = false;
                    if (a.Gorev(i).tur == GorevTur.MacKazan || a.Gorev(i).tur == GorevTur.MacOyna) kolay = true;
                    for (int k = 0; k < i; k++) if (a.Gorev(k).tur == a.Gorev(i).tur) tekrar = true;
                }
                if (!ayni || !kolay || tekrar) { h += T.Dogru(false, "gün " + d + " görev seçimi (aynı " + ayni + " kolay " + kolay + " tekrar " + tekrar + ")"); break; }
                var c = new Gunluk(); c.GunuKur(d + 1); if (c.Gorev(1).tur != a.Gorev(1).tur || c.Gorev(2).tur != a.Gorev(2).tur) farkli++;
            }
            h += T.Dogru(farkli > 150, "görevler günden güne değişir: " + farkli + "/200");

            // ---- Bot maçı: MacOzet ----
            var m = new Mac(new MacAyar { tohum = 31, insanBot = true });
            var oz = new MacOzet(); int vurus0 = 0, sayi0 = 0; bool bitti = false;
            for (int kare = 0; kare < 60 * 60 * 40 && !bitti; kare++)
            {
                m.Guncelle(1f / 60f); oz.Isle(m);
                for (int k = 0; k < m.olguN; k++) { var e = m.olgu[k]; if (e.tur == Ev.Vurus && e.kim == 0) vurus0++; if (e.tur == Ev.Sayi && e.kim == 0) sayi0++; if (e.tur == Ev.Mac) bitti = true; }
                m.OlaylariBosalt();
            }
            h += T.Dogru(bitti, "bot maçı bitti");
            oz.Bitti(m.skor.MacKazanan == 0);
            h += T.Dogru(oz.vurus == vurus0 && vurus0 > 20, "özet vuruş sayısı " + oz.vurus + " / " + vurus0);
            h += T.Dogru(oz.kazanan <= sayi0 && oz.voleKazanan <= oz.kazanan && oz.duvarCikisi <= oz.kazanan, "kazanan ≤ sayı");
            h += T.Dogru(oz.bandeja + oz.vibora + oz.smac > 0 && oz.enUzunRalli > 3, "baş üstü vuruş ve ralli sayıldı (b " + oz.bandeja + " v " + oz.vibora + " s " + oz.smac + " ralli " + oz.enUzunRalli + ")");
            Console.WriteLine("  bot maçı özeti: vuruş " + oz.vurus + " bandeja " + oz.bandeja + " víbora " + oz.vibora + " smaç " + oz.smac + " kazanan " + oz.kazanan + " vole kazanan " + oz.voleKazanan + " camdan " + oz.duvarCikisi + " tam " + oz.tamOrta + " en uzun ralli " + oz.enUzunRalli);

            // ---- Görev ilerlemesi ve ödül ----
            var gg = new Gunluk(); var il2 = new Ilerleme(); int gun = 5000; gg.GunuKur(gun);
            int yeni = gg.MacEkle(oz, gun); if (gg.Gorev(0).tur == GorevTur.MacOyna) { h += T.Dogru(!gg.Tamam(0), "2 maç görevi tek maçla bitmez"); yeni += gg.MacEkle(oz, gun); }
            int alinan = 0; for (int i = 0; i < Gunluk.GOREV_N; i++) if (gg.Tamam(i)) { int j0 = il2.jeton; alinan += gg.GorevAl(i, il2, gun); h += T.Dogru(il2.jeton - j0 == gg.Gorev(i).odul && gg.GorevAl(i, il2, gun) == 0, "görev " + i + " ödülü bir kez"); }
            h += T.Dogru(gg.Tamam(0) == (gg.Gorev(0).tur == GorevTur.MacOyna || oz.kazandi) && yeni >= (gg.Tamam(0) ? 1 : 0), "maç görevi oynayınca / kazanınca biter (" + gg.Gorev(0).ad + ")");
            var gk = Gunluk.Yukle(gg.Kaydet());
            bool kayitAyni = gk.Kaydet() == gg.Kaydet(); for (int i = 0; i < Gunluk.GOREV_N; i++) kayitAyni &= gk.Durum(i) == gg.Durum(i) && gk.Alindi(i) == gg.Alindi(i);
            h += T.Dogru(kayitAyni, "kayıt gidiş-dönüş");
            h += T.Dogru(Gunluk.Yukle("bozuk|x").HediyeHazir(1) && Gunluk.Yukle(null).HazirGorevSayisi >= 0, "bozuk kayıt → yeni");
            gk.GunuKur(gun + 1); h += T.Dogru(gk.Durum(0) == 0 && !gk.Alindi(0), "yeni gün görevleri sıfırlar");

            // ---- Bekleyen ödül (2026-12-31, manifesto kural 2): bitmiş ve alınmamış görev gün değişince silinmez ----
            var bk = new Gunluk(); var ib = new Ilerleme(); int g0 = 7000; bk.MacEkle(oz, g0); bk.MacEkle(oz, g0);
            int hak = 0, hakN = 0; for (int i = 0; i < Gunluk.GOREV_N; i++) if (bk.Tamam(i)) { hak += bk.Gorev(i).odul; hakN++; }
            h += T.Dogru(hakN > 0 && bk.BekleyenJeton == 0 && bk.HazirOdulSayisi == hakN, "aynı gün bekleyen yok, ödül bugünün satırında (" + hakN + " görev)");
            bk.GunuKur(g0 + 5);
            h += T.Dogru(bk.BekleyenJeton == hak && bk.BekleyenGorev == hakN && bk.HazirGorevSayisi == 0 && bk.HazirOdulSayisi == 1, "beş gün sonra ödül duruyor: " + bk.BekleyenJeton + " jeton, " + bk.BekleyenGorev + " görev");
            var by = Gunluk.Yukle(bk.Kaydet()); by.GunuKur(g0 + 6);
            h += T.Dogru(by.BekleyenJeton == hak && by.BekleyenGorev == hakN, "bekleyen kayıtta ve sonraki günde durur");
            int jb = ib.jeton; h += T.Dogru(by.BekleyeniAl(ib) == hak && ib.jeton - jb == hak && by.BekleyeniAl(ib) == 0 && by.HazirOdulSayisi == 0, "bekleyen bir kez alınır");
            h += T.Dogru(by.Kaydet().Split('|').Length == 6, "bekleyeni olmayanın kaydı eski biçimde");
            var al = new Gunluk(); al.MacEkle(oz, g0); al.MacEkle(oz, g0); for (int i = 0; i < Gunluk.GOREV_N; i++) al.GorevAl(i, new Ilerleme(), g0);
            al.GunuKur(g0 + 1); h += T.Dogru(al.BekleyenJeton == 0, "alınmış ödül yeniden beklemez");
            var bos = new Gunluk(); bos.GunuKur(g0); bos.GunuKur(g0 + 9); h += T.Dogru(bos.BekleyenJeton == 0, "oynamadan bekleyen ödül doğmaz");
            h += T.Dogru(Gunluk.Yukle("PG1|100|1|7000|0|0,0,0|bozuk").BekleyenJeton == 0 && !Gunluk.Yukle("PG1|100|1|7000|0|0,0,0|bozuk").HediyeHazir(100), "bozuk bekleyen alanı öteki kaydı bozmaz");

            // ---- Seviye ödülü ----
            var sv = new Ilerleme(); int j1 = sv.jeton; var o = sv.MacBitti(true, 1); o = sv.MacBitti(true, 2);
            h += T.Dogru(o.seviyeAtladi && sv.seviye == 2 && o.seviyeJeton == Ilerleme.SeviyeOdul(2) && sv.jeton - j1 == 2 * Ilerleme.JETON_GALIBIYET + Ilerleme.SeviyeOdul(2), "seviye 2 jetonu");
            h += T.Dogru(Ilerleme.AcilanSayisi(3) > 0 && Ilerleme.Acilan(3, 0).kilitSeviye == 3, "seviye yolunda açılan eşya");
            // ---- Setler ve yeni yuvalar (2026-12-13) ----
            var e4 = Ilerleme.Yukle("PI1|7|40|1250|5|30|18|1|1|2|0|2,3,1,2,1|3,5,1,3|1,2,0,1");
            h += T.Dogru(e4.seviye == 7 && e4.Giyili(Slot.Kiyafet) == 2 && e4.Giyili(Slot.Sort) == 0 && e4.Sahip(Slot.Ayakkabi, 0) && !e4.Sahip(Slot.Ayakkabi, 1), "4 yuvalı eski kayıt okunur, yeni yuvalar varsayılan");
            var e6 = Ilerleme.Yukle(e4.Kaydet()); h += T.Dogru(e6.Kaydet() == e4.Kaydet() && e6.seviye == 7, "6 yuvalı kayıt gidiş-dönüş");
            var st = new Ilerleme { seviye = 20, jeton = 10000 };
            for (int k = 0; k < Ilerleme.SETLER.Length; k++)
            {
                int tek = st.SetTekTek(k), f = st.SetFiyat(k);
                h += T.Dogru(f < tek && f > 0 && f % 10 == 0, "set " + k + " indirimli (" + f + " < " + tek + ")");
                int j0 = st.jeton; h += T.Dogru(st.SetAl(k) && st.SetSahip(k) && st.SetGiyili(k) && j0 - st.jeton == f && !st.SetAl(k), "set " + k + " alınır, giyilir, ikinci kez alınmaz");
            }
            var kisi = new Ilerleme { seviye = 20, jeton = 10000 }; kisi.SatinAl(Slot.Kiyafet, 4);
            h += T.Dogru(kisi.SetTekTek(0) == new Ilerleme().SetTekTek(0) - Ilerleme.Katalog(Slot.Kiyafet)[4].fiyat, "sahip olunan parça set fiyatına girmez");
            h += T.Dogru(!new Ilerleme { jeton = 99999 }.SetAlabilir(0), "set kilidi (seviye " + Ilerleme.SetKilit(0) + ")");
            for (int sl = 0; sl < Ilerleme.SLOT_N; sl++) h += T.Dogru(Ilerleme.Katalog((Slot)sl)[0].fiyat == 0 && Ilerleme.Katalog((Slot)sl).Length <= 31, "yuva " + sl + " öğe 0 ücretsiz");
            return h;
        }
    }
}
