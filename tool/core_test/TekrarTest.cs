// Anında tekrar ve kritik sayı kuralları (tur 5e, Core/TekrarKurgu.cs).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class TekrarTest
    {
        public static int Kos()
        {
            int h = 0;
            h += T.Dogru(TekrarKurgu.Uygun(0, 0, 0, Vurus.Remate, Odul.PorTres, 5, false), "x3 tekrar edilir");
            h += T.Dogru(TekrarKurgu.Uygun(1, 0, 0, Vurus.Drive, Odul.Yok, 14, false), "uzun ralli tekrar edilir");
            h += T.Dogru(!TekrarKurgu.Uygun(2, 0, 0, Vurus.Remate, Odul.PorTres, 5, false), "maçta en çok iki");
            h += T.Dogru(!TekrarKurgu.Uygun(0, 1, 2, Vurus.Remate, Odul.PorTres, 20, false) && !TekrarKurgu.Uygun(0, 0, 1, Vurus.Bajada, Odul.Yok, 20, false), "rakibin ve ortağın sayısı tekrar edilmez");
            h += T.Dogru(!TekrarKurgu.Uygun(0, 0, 0, Vurus.Remate, Odul.PorTres, 5, true), "maçın son sayısı filmin");
            // Kamera: kortun içinde, arka camın önünde, vuranın önünde değil, vuran ekranda (yakın ama üstünde değil).
            float enAz = 99;
            for (float x = -4.6f; x <= 4.6f; x += .2f) for (float z = -9.6f; z <= -.5f; z += .1f)
            {
                float kx, ky, kz; TekrarKurgu.Kamera(x, z, out kx, out ky, out kz); float d = (float)Math.Sqrt((kx - x) * (kx - x) + (kz - z) * (kz - z)); enAz = Math.Min(enAz, d);
                if (kz < -9.6f || Math.Abs(kx) > 4.5f || kz > z + .1f || d > 5) { h += T.Dogru(false, "tekrar kamerası " + x + " " + z); break; }
            }
            h += T.Dogru(enAz > 1.3f, "kamera vurana en az 1,3 m: " + enAz);
            // Süre: temas çevresi ağır; ONCE + SON'un oynatılması tavanın içinde
            float t = -TekrarKurgu.ONCE, sn = 0; while (t < TekrarKurgu.SON + .25f && sn < 10) { t += TekrarKurgu.Hiz(t) / 60; sn += 1f / 60; }
            Console.WriteLine("  tekrar: " + sn.ToString("0.00") + " sn · kameranın vurana en yakını " + enAz.ToString("0.00") + " m");
            h += T.Dogru(sn > 2 && sn <= TekrarKurgu.EN_UZUN + .6f, "tekrar süresi " + sn);
            h += T.Dogru(TekrarKurgu.KritikHiz(0) < .5f && TekrarKurgu.KritikHiz(TekrarKurgu.AGIR_SN) == 1 && TekrarKurgu.KritikHiz(-1) == 1, "kritik sayı ağırlaşır ve açılır");

            // Gerçek maç akışında ne sıklıkta: maç başına en çok 2, güçlü oyuncuda çoğu maçta en az bir kez
            int mac = 0, olan = 0, top = 0;
            for (int i = 0; i < 24; i++)
            {
                var m = new Mac(new MacAyar { tohum = 5200u + (uint)i, insanBot = true, insanBeceri = .7f }); int n = 0;
                for (int k = 0; k < 60 * 60 * 40 && m.faz != Faz.Bitti; k++)
                {
                    m.Guncelle(1f / 60);
                    for (int j = 0; j < m.olguN; j++) { var e = m.olgu[j]; if (e.tur == Ev.Sayi && TekrarKurgu.Uygun(n, e.kim, m.SonVuran, m.s[0].vurus, e.odul, (int)e.a, m.skor.MacBitti)) n++; }
                    m.OlaylariBosalt();
                }
                mac++; top += n; if (n > 0) olan++;
            }
            Console.WriteLine("  sıklık: " + mac + " maçın " + olan + "'inde tekrar, maç başına " + (top / (float)mac).ToString("0.0"));
            h += T.Dogru(top <= mac * TekrarKurgu.EN_COK && olan > mac / 3, "tekrar sıklığı");
            return h;
        }
    }
}
