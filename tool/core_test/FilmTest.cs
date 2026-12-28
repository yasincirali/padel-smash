// Maç filmi kadrajı (tur 5b, Core/MacFilm.cs): dört ekran oranında, filmin her karesinde çift ekranda mı, kamera kortun kendi
// yarısında mı, plan içinde sıçrama var mı, raketler tokuşurken erimde mi, yazının yeri (üst %12) boş mu.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class FilmTest
    {
        public static int Kos()
        {
            int h = 0, kare = 0, tasan = 0, yazi = 0, file = 0, sicra = 0; float enKucuk = 9, enDar = 9;
            float[] oranlar = { 390f / 845, 440f / 956, 320f / 568, 768f / 1024 };
            var r = new Random(5);
            foreach (var tur in new[] { FilmTur.Kazan, FilmTur.Kaybet }) foreach (float oran in oranlar) for (int n = 0; n < 60; n++)
            {
                float x0 = (float)r.NextDouble() * 9 - 4.5f, z0 = -.5f - (float)r.NextDouble() * 9, x1 = (float)r.NextDouble() * 9 - 4.5f, z1 = -.5f - (float)r.NextDouble() * 9;
                bool azalt = n % 5 == 4; FilmPlan son = FilmPlan.Genel; float t0 = 0, opx = 0, opz = 0, ofov = 0, ox = 0;
                for (float t = MacFilm.KES; t < MacFilm.Sure(tur); t += 1f / 30)
                {
                    var p = MacFilm.Plan(tur, t); bool yeni = p != son; if (yeni) { son = p; t0 = t; }
                    int f = MacFilm.Yari(p); float cx, cz, pt = t - t0; MacFilm.Orta(x0, z0 * f, x1, z1 * f, f, out cx, out cz);
                    var k = MacFilm.Kamera(p, pt, cx, cz, oran, azalt); kare++;
                    if (k.pz * f > -.99f || Math.Abs(k.px) > Kort.YARI_EN - .3f || Math.Abs(k.pz) > Kort.YARI_BOY) file++;
                    for (int i = 0; i < 2; i++)
                    {
                        var s = MacFilm.Sporcu(p, pt, i == 0, cx, cz, azalt); float ex, ey, ex2, ey2;
                        float tepe = (s.kollar > .5f ? 2.85f : s.tokus > .5f ? 2.55f : 2.1f) + s.zipla;
                        bool a = MacFilm.Izdus(k, oran, s.x + (s.x > cx ? 1 : -1) * (s.kollar > .5f ? .58f : .42f), 0, s.z, out ex, out ey), b = MacFilm.Izdus(k, oran, s.x, tepe, s.z, out ex2, out ey2);
                        float disari = pt < .35f && p == FilmPlan.Cift ? .06f : 0;   // çift ekrana yürürken kenar bir an taşabilir
                        if (!a || !b || ex < -disari || ex > 1 + disari || ey < .02f || ey2 > .985f) tasan++;
                        if (ey2 > .9f && oran < .7f) yazi++;
                        enKucuk = Math.Min(enKucuk, (ey2 - ey) * 2.1f / tepe); enDar = Math.Min(enDar, Math.Min(ex, 1 - ex));
                        if (!yeni && i == 0 && Math.Abs(s.x - ox) > .13f) sicra++; if (i == 0) ox = s.x;
                    }
                    if (!yeni && (Math.Abs(k.px - opx) + Math.Abs(k.pz - opz) > .12f || Math.Abs(k.fov - ofov) > 1.2f)) sicra++;
                    opx = k.px; opz = k.pz; ofov = k.fov;
                }
            }
            Console.WriteLine("  film: " + kare + " kare · figür boyu en az %" + (enKucuk * 100).ToString("0") + " · kenar payı en az %" + (enDar * 100).ToString("0"));
            h += T.Dogru(tasan == 0, "çift her karede ekranda (" + tasan + ")");
            h += T.Dogru(yazi == 0, "telefonda üst %10 yazıya kalır (" + yazi + ")");
            h += T.Dogru(file == 0, "kamera kendi yarısında, kortun içinde (" + file + ")");
            h += T.Dogru(sicra == 0, "plan içinde sıçrama yok (" + sicra + ")");
            h += T.Dogru(enKucuk > .3f, "figür ekranın en az %30'u");
            // Raketler tokuşurken her iki sağ omuz buluşma noktasına kol + raket boyunda (0,62 + 0,5 m) erişir.
            for (int i = 0; i < 2; i++)
            {
                var s = MacFilm.Sporcu(FilmPlan.Cift, MacFilm.TOKUS_AN, i == 0, 0, -7, false); float x, y, z; MacFilm.Tokus(FilmPlan.Cift, i == 0, 0, -7, out x, out y, out z);
                double a = s.yon * Math.PI / 180, ox = s.x + .2 * Math.Cos(a), oz = s.z - .2 * Math.Sin(a), d = Math.Sqrt((x - ox) * (x - ox) + (y - 1.33) * (y - 1.33) + (z - oz) * (z - oz));
                h += T.Dogru(s.tokus > .95f && d < 1.05 && d > .6, "tokuş erimi " + i + ": " + d.ToString("0.00") + " m");
                h += T.Dogru(y + .17f < 1.6f, "raketler yüzlerin altında");
            }
            return h;
        }
    }
}
