// Uygulamalı öğretici beslemesi (2026-12-11, tur-1 fikir 12 ve 4). Game/Ogretici.cs'nin beş adımı aynı Besle parametrelerini
// kullanır (OgreticiAdim tablosu oradan kopya DEĞİL, buradaki sayılar oradakiyle aynı tutulur; değişirse ikisi birlikte).
// İddialar, her adım için:
//  1) Besle topu oyuncuya planlar (alan 0, yetişir) ve tam orta aralığı vardır (gösterge halkası oturur).
//  2) Adımın öğrettiği kaydırma planlanan temasta (halka hedefe oturunca) yapılınca öğretilen vuruş çıkar (Drive, Globo, kesik, Remate).
//  3) Normal maç bayrağı kapalıyken Besle hiçbir şey yapmaz (false).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class OgreticiTest
    {
        const float DT = 1f / 60f;
        // ox, oy, bx, by, bz, tür, tx, ty, güç (Game/Ogretici.cs BESLE ile aynı)
        public static readonly float[][] BESLE =
        {
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },   // 1: kolay top, bel hizası
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },   // 2: globo
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },   // 3: kesik
            new[] { .8f, -3.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Globo, .8f, -5.5f, 1f },       // 4: file önünde baş üstü top, smaç
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },   // 5: mükemmel vuruş (2026-12-13): halka oturunca, altın halkadan
        };
        static Kaydirma Sw(int adim)
        {
            switch (adim)
            {
                case 1: return new Kaydirma { dx = 0, dy = -160, speed = .5f, dist = 0, R = 46 };                  // yavaş yukarı
                case 2: return new Kaydirma { dx = 0, dy = -160, speed = 1.2f, dist = 0, R = 46, curved = true };  // yay
                case 3: return new Kaydirma { dx = 0, dy = -160, speed = 2.4f, dist = 0, R = 46 };                 // hızlı yukarı
                default: return new Kaydirma { dx = 0, dy = -160, speed = 1.2f, dist = 0, R = 46 };                // orta
            }
        }

        public static int Kos()
        {
            int h = 0;
            var kapali = new Mac(new MacAyar { tohum = 5 });
            h += T.Dogru(!kapali.Besle(1, -8, 0, 8, 1, Vurus.Drive, 1, -6, 1), "ogretici kapalıyken Besle false");
            for (int adim = 0; adim < BESLE.Length; adim++)
            {
                var b = BESLE[adim];
                var m = new Mac(new MacAyar { tohum = 11, yardim = Yardim.Yardimli, ogretici = true });
                for (int k = 0; k < 30; k++) { m.Guncelle(DT); m.OlaylariBosalt(); }
                bool ok = m.Besle(b[0], b[1], b[2], b[3], b[4], (Vurus)(int)b[5], b[6], b[7], b[8]);
                h += T.Dogru(ok, "adım " + adim + " Besle true");
                h += T.Dogru(m.alan == 0 && m.planYetisir && m.planTamVar, "adım " + adim + " oyuncuya planlı (alan " + m.alan + " yetisir " + m.planYetisir + " tam " + m.planTamVar + ")");
                float tz = m.planZ; bool vurdu = false; Vurus tur = Vurus.Yok; bool kesik = false; Isabet isb = Isabet.Kotu;
                for (int k = 0; k < 60 * 6 && m.faz == Faz.Ralli; k++)
                {
                    m.Guncelle(DT); m.OlaylariBosalt();
                    if (m.InsanAlici && m.saat >= m.planT - .01f)   // halkanın hedefe oturduğu an (gösterge)
                    {
                        tz = m.top.z;
                        vurdu = m.Kaydir(Sw(adim)); tur = m.s[0].vurus; kesik = m.s[0].kesik;
                        for (int o = 0; o < m.olguN; o++) if (m.olgu[o].tur == Ev.Vurus && m.olgu[o].kim == 0) isb = m.olgu[o].isabet;
                        break;
                    }
                }
                Console.WriteLine("  ogretici adım " + adim + " plan z " + m.planZ.ToString("0.00") + " y " + m.planY.ToString("0.00") + " baski " + m.planBaski.ToString("0.00") + " temas z " + tz.ToString("0.00") + " vurdu " + vurdu + " " + tur + (kesik ? " kesik" : "") + " " + isb);
                h += T.Dogru(vurdu, "adım " + adim + " vurdu");
                bool beklenen = adim == 0 ? tur == Vurus.Drive : adim == 1 ? tur == Vurus.Globo : adim == 2 ? kesik : adim == 3 ? tur == Vurus.Remate : isb == Isabet.TamOrta;
                h += T.Dogru(beklenen, "adım " + adim + " öğretilen vuruş (gelen " + tur + (kesik ? " kesik" : "") + " " + isb + ")");
                // rakip ve ortak vurmaz: top ölür, ralli biter (öğretici sonraki beslemeyi bekler)
                int rv = m.ralliVurus;
                for (int k = 0; k < 60 * 8 && m.faz == Faz.Ralli; k++) { m.Guncelle(DT); m.OlaylariBosalt(); }
                h += T.Dogru(m.faz != Faz.Ralli && m.ralliVurus == rv, "adım " + adim + " rakip dönmedi, sayı bitti");
            }
            return h;
        }
    }
}
