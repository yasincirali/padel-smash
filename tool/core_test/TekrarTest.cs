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
            // Kamera: yan camların içinde, arka camın üstünden bakar, vuranın üstünde değil.
            float enAz = 99;
            for (float x = -4.6f; x <= 4.6f; x += .4f) for (float z = -9.6f; z <= -.5f; z += .3f) for (float tx = -4.8f; tx <= 4.8f; tx += .8f)
            {
                float kx, ky, kz; TekrarKurgu.Kamera(x, z, tx, 5, out kx, out ky, out kz); float d = (float)Math.Sqrt((kx - x) * (kx - x) + (ky - 1) * (ky - 1) + (kz - z) * (kz - z)); enAz = Math.Min(enAz, d);
                if (Math.Abs(kx) > 4.6f || ky < 4.4f || kz > z - 1.5f) { h += T.Dogru(false, "tekrar kamerası " + x + " " + z); break; }
            }
            h += T.Dogru(enAz > 4f, "kamera vurana en az 4 m: " + enAz);
            // Süre: temas çevresi ağır; ONCE + SON'un oynatılması tavanın içinde
            float t = -TekrarKurgu.ONCE, sn = 0; while (t < TekrarKurgu.SON + .25f && sn < 10) { t += TekrarKurgu.Hiz(t) / 60; sn += 1f / 60; }
            Console.WriteLine("  tekrar: " + sn.ToString("0.00") + " sn · kameranın vurana en yakını " + enAz.ToString("0.00") + " m");
            h += T.Dogru(sn > 2 && sn <= TekrarKurgu.EN_UZUN + .6f, "tekrar süresi " + sn);
            h += T.Dogru(TekrarKurgu.KritikHiz(0) < .5f && TekrarKurgu.KritikHiz(TekrarKurgu.AGIR_SN) == 1 && TekrarKurgu.KritikHiz(-1) == 1, "kritik sayı ağırlaşır ve açılır");

            // Gerçek maç akışında ne sıklıkta: maç başına en çok 2, güçlü oyuncuda çoğu maçta en az bir kez
            // ve kadraj: her tekrarda (telefon oranı) top ve temas çevresinde vuran ekranda mı
            int mac = 0, olan = 0, top = 0, kare = 0, topVar = 0, temasKare = 0, ikisi = 0; var tk = new System.Collections.Generic.List<float[]>();
            for (int i = 0; i < 24; i++)
            {
                var m = new Mac(new MacAyar { tohum = 5200u + (uint)i, insanBot = true, insanBeceri = .7f }); int n = 0; float bek = -1, temas = 0; tk.Clear();
                for (int k = 0; k < 60 * 60 * 40 && m.faz != Faz.Bitti; k++)
                {
                    m.Guncelle(1f / 60); tk.Add(new[] { m.saat, m.s[0].x, m.s[0].y, m.top.x, m.top.z, m.top.y });
                    if (bek >= 0 && (bek -= 1f / 60) < 0) Kadraj(tk, temas, ref kare, ref topVar, ref temasKare, ref ikisi);
                    for (int j = 0; j < m.olguN; j++) { var e = m.olgu[j]; if (e.tur == Ev.Sayi && TekrarKurgu.Uygun(n, e.kim, m.SonVuran, m.s[0].vurus, e.odul, (int)e.a, m.skor.MacBitti)) { n++; bek = TekrarKurgu.SON; } if (e.tur == Ev.Vurus && e.kim == 0) temas = m.saat; }
                    m.OlaylariBosalt();
                }
                mac++; top += n; if (n > 0) olan++;
            }
            Console.WriteLine("  sıklık: " + mac + " maçın " + olan + "'inde tekrar, maç başına " + (top / (float)mac).ToString("0.0"));
            Console.WriteLine("  kadraj: top karelerin %" + 100 * topVar / Math.Max(1, kare) + "'inde, temas çevresinde ikisi birden %" + 100 * ikisi / Math.Max(1, temasKare));
            h += T.Dogru(topVar > kare * .95f && ikisi > temasKare * .95f, "tekrarda top ve vuran ekranda");
            h += T.Dogru(top <= mac * TekrarKurgu.EN_COK && olan > mac / 3, "tekrar sıklığı");
            return h;
        }
        static void Kadraj(System.Collections.Generic.List<float[]> tk, float temas, ref int kare, ref int topVar, ref int temasKare, ref int ikisi)
        {
            float[] Bul(float t) { int i = tk.Count - 1; while (i > 0 && tk[i][0] > t) i--; return tk[i]; }
            var c = Bul(temas); var ile = Bul(temas + TekrarKurgu.YOL); var k = new FilmKamera { fov = TekrarKurgu.FOV }; TekrarKurgu.Kamera(c[1], c[2], ile[3], ile[5], out k.px, out k.py, out k.pz);
            float son = tk[tk.Count - 1][0], bx = 0, by = 0, bz = 0; bool ilk = true; const float O = 390f / 845;
            for (float t = temas - TekrarKurgu.ONCE; t < son; t += TekrarKurgu.Hiz(t - temas) / 60)
            {
                var a = Bul(t); float x, y, z, ex, ey; TekrarKurgu.Bakis(a[1], a[2], a[3], a[4], a[5], t - temas, out x, out y, out z);
                float w = ilk ? 0 : (float)Math.Exp(-TekrarKurgu.BAKIS_HIZ / 60); ilk = false; bx = x + (bx - x) * w; by = y + (by - y) * w; bz = z + (bz - z) * w; k.bx = bx; k.by = by; k.bz = bz;
                bool tp = MacFilm.Izdus(k, O, a[3], a[4], a[5], out ex, out ey) && ex > .02f && ex < .98f && ey > .02f && ey < .98f; kare++; if (tp) topVar++;
                if (Math.Abs(t - temas) < .2f) { temasKare++; if (tp && MacFilm.Izdus(k, O, a[1], 1f, a[2], out ex, out ey) && ex > .1f && ex < .9f && ey > .05f && ey < .95f) ikisi++; }
            }
        }
    }
}
