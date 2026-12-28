// Temas anı (tur 5a, Core/VurusHis.cs): raket girer → ses/halka → tutuş → top tam hızla çıkar. Gerçek maç akışında, 60 fps'te,
// çizilen topun yolunu sınar: temas karesinde top tam temas noktasında mı, çıkışta geri gidiyor ya da sıçrıyor mu, ne kadar sürede
// fizik topuna yetişiyor. Ayrıca temas dönüşü: gövde topa dönünce raket–top uzaklığı hiçbir yerde artmamalı, geç vuruşta azalmalı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class TemasTest
    {
        const float DT = 1f / 60f;
        static double Uz(double x, double y, double z) { return Math.Sqrt(x * x + y * y + z * z); }

        public static int Kos()
        {
            int h = 0;
            // 1) tablo
            h += T.Dogru(VurusHis.Giris(.2f) == 0 && VurusHis.Giris(float.NaN) == 0, "yakın raket: giriş yok");
            h += T.Dogru(VurusHis.Giris(.31f) >= .016f && Math.Abs(VurusHis.Giris(5f) - VurusHis.GIRIS_COK) < 1e-6f, "giriş 1–3 kare arasında");
            h += T.Dogru(VurusHis.TutusMs(VurusSinif.Zayif, 72) == 0, "zayıf vuruşta tutuş yok");
            h += T.Dogru(VurusHis.TutusMs(VurusSinif.Temiz, 0) < VurusHis.TutusMs(VurusSinif.Mukemmel, 0) && VurusHis.TutusMs(VurusSinif.Mukemmel, 0) < VurusHis.TutusMs(VurusSinif.Mukemmel, 72), "tutuş: temiz < mükemmel < mükemmel smaç");

            // 2) 60 fps'te gerçek maç: taraf 0'ın her vuruşu sırayla 0/17/34/50 ms giriş ve üç sınıfla çizilir
            int n = 0, geri = 0, sicrama = 0, cift = 0, sesOnce = 0; double enYetis = 0, enTemas = 0, enHiz = 0;
            for (int t0 = 0; t0 < 6; t0++)
            {
                var m = new Mac(new MacAyar { tohum = 7000u + (uint)t0, insanBot = true }); var a = new TemasAni(); float durak = 0; int sayac = 0;
                double ox = 0, oy = 0, oz = 0, gx = 0, gy = 0, gz = 0; bool izle = false; float temasT = 0; int ses = 0, temas = 0;
                for (int k = 0; k < 60 * 240 && m.faz != Faz.Bitti; k++)
                {
                    float sdt = durak > 0 ? 0 : DT; m.Guncelle(sdt); bool ilk = false, baska = false;
                    for (int i = 0; i < m.olguN; i++)
                    {
                        var e = m.olgu[i];
                        if (e.tur == Ev.Vurus && e.vurus != Vurus.Servis && e.kim < 2)
                        {
                            a.Basla(e.kim, (sayac % 4) * VurusHis.GIRIS_COK / 3, e.x, e.y, e.z, m.saat - Math.Max(0, (1 - m.s[e.kim].sw) / 3.2f));
                            ilk = true; izle = true; ses = temas = 0; temasT = 0; ox = e.x; oy = e.y; oz = e.z; gx = m.top.vx; gy = m.top.vy; gz = m.top.vz; sayac++; n++;
                        }
                        else if (e.tur != Ev.OyuncuTemas) baska = true;   // sekme, cam, başka vuruş: yol kırılır, adım ölçüsü o karede anlamsız
                    }
                    m.OlaylariBosalt(); a.Ilerle(DT, sdt, m.saat, ilk);
                    if (a.SesKare) ses++; if (a.TemasKare) { temas++; if (ses == 0) sesOnce++; durak = VurusHis.TutusMs((VurusSinif)(sayac % 3), 0) / 1000f; }
                    if (durak > 0) durak -= DT;
                    if (izle)
                    {
                        float p = a.Pay; var b = m.top; double ar = Math.Max(0, Math.Min(1, b.araOran));
                        double x = b.onX + (b.x - b.onX) * ar, y = b.onY + (b.y - b.onY) * ar, z = b.onZ + (b.z - b.onZ) * ar;
                        x = a.X + (x - a.X) * p; y = a.Y + (y - a.Y) * p; z = a.Z + (z - a.Z) * p;
                        if (a.TemasKare) enTemas = Math.Max(enTemas, Uz(x - a.X, y - a.Y, z - a.Z));
                        double dx = x - ox, dy = y - oy, dz = z - oz, adim = Uz(dx, dy, dz), v = Uz(gx, gy, gz);
                        if (!baska && adim > 1e-6 && dx * gx + dy * gy + dz * gz < -1e-4) geri++;
                        if (!baska) { double oran = adim / (v * DT); enHiz = Math.Max(enHiz, oran); if (oran > 1 + VurusHis.ITIS + .35) sicrama++; }
                        if (a.Vardi && sdt > 0) temasT += DT;
                        ox = x; oy = y; oz = z; gx = b.vx; gy = b.vy; gz = b.vz;
                        if (a.Pay >= 1 || baska) { if (a.Pay >= 1) enYetis = Math.Max(enYetis, temasT); if (ses > 1 || temas > 1) cift++; izle = false; }
                    }
                }
            }
            Console.WriteLine("  temas: " + n + " vuruş · temas karesinde top–temas noktası en çok " + (enTemas * 100).ToString("0.0") + " cm · yetişme en çok " + (enYetis * 1000).ToString("0") + " ms · çizilen/fizik hız en çok " + enHiz.ToString("0.00"));
            h += T.Dogru(n > 60, "yeterli vuruş");
            h += T.Dogru(enTemas < 1e-3, "temas karesinde top temas noktasında");
            h += T.Dogru(geri == 0, "çizilen top geri gitmez (" + geri + ")");
            h += T.Dogru(sicrama == 0, "çizilen top sıçramaz (" + sicrama + ")");
            h += T.Dogru(cift == 0 && sesOnce == 0, "ses ve temas birer kez, ses temastan geç değil");
            h += T.Dogru(enYetis < .22, "top 220 ms içinde fizik topuna yetişir");

            // 3) temas dönüşü: raket noktası (yan .45, ileri .95) ve ters el; her top yönü ve uzaklığı
            double once = 0, sonra = 0, gecOnce = 0, gecSonra = 0; int c = 0, g = 0, kotu = 0;
            foreach (float yan in new[] { .45f, -.45f })
                for (int d = -180; d < 180; d += 10) for (float r = .3f; r <= 2.0f; r += .1f)
                {
                    double tx = Math.Sin(d * Math.PI / 180) * r, ti = Math.Cos(d * Math.PI / 180) * r;
                    double b = VurusHis.TemasDonus(yan, .95f, (float)tx, (float)ti) * Math.PI / 180;
                    double rx = yan * Math.Cos(b) + .95 * Math.Sin(b), ri = -yan * Math.Sin(b) + .95 * Math.Cos(b);
                    double u0 = Uz(yan - tx, .95 - ti, 0), u1 = Uz(rx - tx, ri - ti, 0); if (u1 > u0 + 1e-3) kotu++;
                    once += u0; sonra += u1; c++;
                    if (tx * yan > 0 && ti < .2 && r > .7) { gecOnce += u0; gecSonra += u1; g++; }
                }
            Console.WriteLine("  temas dönüşü: raket–top ort " + (once / c).ToString("0.00") + " → " + (sonra / c).ToString("0.00") + " m · geç vuruş (top yanda/arkada) " + (gecOnce / g).ToString("0.00") + " → " + (gecSonra / g).ToString("0.00") + " m");
            h += T.Dogru(kotu == 0, "dönüş raketi toptan uzaklaştırmaz (" + kotu + ")");
            h += T.Dogru(gecSonra < gecOnce * .8, "geç vuruşta raket en az %20 yaklaşır");

            // 4) tahsisat
            var ani = new TemasAni(); long by = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++) { ani.Basla(0, .05f, 1, 2, 1, 0); for (int j = 0; j < 4; j++) ani.Ilerle(DT, DT, j * DT, j == 0); }
            h += T.Dogru(GC.GetAllocatedBytesForCurrentThread() - by < 64, "karede tahsisat yok");
            return h;
        }
    }
}
