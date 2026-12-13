// Arcade katmanı (2026-12-13, yasin: "Gerçekçilik korunsun ama arcade eğlenceli de olsun").
// Kilitler: Mac.seri çiftin art arda kazandığı sayıya eşit (kaybedilen sayı sıfırlar), enIyiSeri maç içi en büyüğü; SonVuran son
// vuruşu yapan sporcu (sayı sevinci onu okur); seri oyunu değiştirmez (aynı tohumla aynı maç). Ilerleme rekorları ve galibiyet
// serisi: yalnız var olan rekor geçilince "rekor" işareti, kayıp seriyi sıfırlar, 15 alanlı kayıt gidiş-dönüş, 14 alanlı eski
// kayıt okunur (rekorlar 0), bozuk 15. alan ilerlemeyi silmez.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class ArcadeTest
    {
        public static int Kos()
        {
            int h = 0;
            uint[] tohum = { 3, 11, 42 };
            int toplamSayi = 0, enBuyuk = 0;
            foreach (var th in tohum)
            {
                var m = new Mac(new MacAyar { tohum = th, insanBot = true });
                int bek = 0, bekEn = 0, hataSeri = 0, hataVuran = 0;
                for (int k = 0; k < 240 * 60 * 20 && m.faz != Faz.Bitti; k++)
                {
                    m.Guncelle(1f / 240);
                    int sonVurusKim = -1;
                    for (int e = 0; e < m.olguN; e++)
                    {
                        var o = m.olgu[e];
                        if (o.tur == Ev.Vurus) sonVurusKim = o.kim;
                        else if (o.tur == Ev.Sayi) { toplamSayi++; if (o.kim == 0) { bek++; if (bek > bekEn) bekEn = bek; } else bek = 0; }
                    }
                    if (m.seri != bek || m.enIyiSeri != bekEn) hataSeri++;
                    if (sonVurusKim >= 0 && m.SonVuran != sonVurusKim) hataVuran++;
                    m.OlaylariBosalt();
                }
                h += T.Dogru(hataSeri == 0, "tohum " + th + ": seri sayı olaylarıyla tutarlı (" + hataSeri + " kare farklı)");
                h += T.Dogru(hataVuran == 0, "tohum " + th + ": SonVuran son vuruşu yapan (" + hataVuran + " kare farklı)");
                h += T.Dogru(m.enIyiSeri >= m.seri, "tohum " + th + ": en iyi seri şimdikinden küçük değil");
                if (bekEn > enBuyuk) enBuyuk = bekEn;
            }
            h += T.Dogru(toplamSayi > 30, "bot maçlarında sayı oynanır: " + toplamSayi);
            h += T.Dogru(enBuyuk >= 2, "en az bir maçta 2+ sayı serisi: " + enBuyuk);

            // seri yalnız gösterilir: aynı tohumla iki maç aynı vuruş sayısında biter
            var a = new Mac(new MacAyar { tohum = 5, insanBot = true }); var b = new Mac(new MacAyar { tohum = 5, insanBot = true });
            for (int k = 0; k < 240 * 60 * 10; k++) { a.Guncelle(1f / 240); b.Guncelle(1f / 240); a.OlaylariBosalt(); b.OlaylariBosalt(); }
            h += T.Dogru(a.toplamVurus == b.toplamVurus && a.seri == b.seri && a.sayiNo == b.sayiNo, "seri belirlenimci, oyunu değiştirmez");

            // Rekorlar
            var il = new Ilerleme(); var od = il.MacBitti(true, 100);
            h += T.Dogru(od.galibiyetSerisi == 1 && il.galSeri == 1 && !od.rekorGalibiyet, "ilk galibiyet: seri 1, rekor işareti yok");
            il.Rekorla(ref od, 9, 4, 3);
            h += T.Dogru(!od.rekorRalli && !od.rekorTamOrta && !od.rekorSeri && il.rekorRalli == 9 && il.rekorTamOrta == 4 && il.rekorSeri == 3, "ilk maçın sayıları rekor olur ama işaretlenmez");
            var od2 = il.MacBitti(true, 101); il.Rekorla(ref od2, 12, 4, 2);
            h += T.Dogru(od2.galibiyetSerisi == 2 && od2.rekorGalibiyet && od2.rekorRalli && !od2.rekorTamOrta && !od2.rekorSeri && il.rekorRalli == 12, "geçilen rekor işaretlenir, eşit ya da küçük işaretlenmez");
            var od3 = il.MacBitti(false, 102);
            h += T.Dogru(od3.galibiyetSerisi == 0 && il.galSeri == 0 && il.rekorGalSeri == 2, "kayıp seriyi sıfırlar, en iyi seri kalır");

            string s1 = il.Kaydet(); var y = Ilerleme.Yukle(s1);
            h += T.Dogru(s1.Split('|').Length == 15 && y.Kaydet() == s1 && y.rekorRalli == 12 && y.rekorGalSeri == 2 && y.galSeri == 0, "rekorlu kayıt gidiş-dönüş: " + s1);
            var eski = Ilerleme.Yukle("PI1|7|40|1250|5|30|18|1|1|2|0|2,3,1,2,1|3,5,1,3|1,2,0,1");
            h += T.Dogru(eski.seviye == 7 && eski.rekorRalli == 0 && eski.galSeri == 0, "14 alanlı eski kayıt okunur, rekorlar 0");
            var bozuk = Ilerleme.Yukle("PI1|7|40|1250|5|30|18|1|1|2|0|2,3,1,2,1|3,5,1,3|1,2,0,1|x,1");
            h += T.Dogru(bozuk.seviye == 7 && bozuk.jeton == 1250 && bozuk.rekorRalli == 0, "bozuk rekor alanı ilerlemeyi silmez");
            var tasma = Ilerleme.Yukle("PI1|7|40|1250|5|30|18|1|1|2|0|2,3,1,2,1|3,5,1,3|1,2,0,1|5,5,5,99,1");
            h += T.Dogru(tasma.galSeri == 18 && tasma.rekorGalSeri == 99, "seri galibiyet sayısını aşamaz, en iyi seri şimdikinden küçük olamaz");
            return h;
        }
    }
}
