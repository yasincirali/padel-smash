// Kaydırma → vuruş tablosu (2026-12-10, yasin "tek parmakla rahat kontrol; vuruşları ayırt edebilmeliyiz"): Mac.KaydirmaPlani'nin
// her satırı yapay kaydırmalarla, üç bölgede (file önü, dip, baş üstü) ve cam sonrası topta denenir; tür, jest, kesik, yön ve
// "Iyi isabetle top karşı sahaya düşüyor mu" ölçülür. Sonra isabet kademelerinin hız/isabet etkisi ve üç yardım kademesi.
// Sahne elle kurulur (maç akışından bağımsız): oyuncu bir noktada, top erişimde, hakem "rakip vurdu" durumunda.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class KaydirmaTest
    {
        public enum Bolge { On, OnDerin, Dip, Ust, DipCam, UstCam }

        static Mac Kur(Bolge b, Yardim y, uint tohum, bool rakipFilede = false, float topYan = .45f)
        {
            var m = new Mac(new MacAyar { tohum = tohum, yardim = y });
            Hazirla(m, b, rakipFilede, topYan);
            return m;
        }

        // Aynı maçta sahneyi yeniden kur (maç durumu, ör. zincir, korunur).
        static void Hazirla(Mac m, Bolge b, bool rakipFilede = false, float topYan = .45f)
        {
            float px, py, bz; int sek; bool cam = false;
            switch (b)
            {
                case Bolge.On: px = .6f; py = -2.6f; bz = 1.1f; sek = 0; break;
                case Bolge.OnDerin: px = -.8f; py = -5.6f; bz = 1.0f; sek = 0; break;   // servis çizgisi önünde vole (geçiş bölgesi)
                case Bolge.Dip: px = 1.0f; py = -8.3f; bz = .95f; sek = 1; break;
                case Bolge.Ust: px = .3f; py = -3.8f; bz = 2.4f; sek = 0; break;
                case Bolge.DipCam: px = -1.0f; py = -8.6f; bz = 1.7f; sek = 1; cam = true; break;
                default: px = .3f; py = -8.0f; bz = 2.3f; sek = 1; cam = true; break;   // UstCam: arka camdan dönen yüksek top
            }
            m.faz = Faz.Ralli; m.kural.ServisBasla(1, true); m.kural.servis = false; m.kural.sek = sek; m.kural.gecti = true; m.kural.duvarSonrasi = cam;
            m.filede[1] = rakipFilede;
            var a = m.s[0]; a.x = a.tx = px; a.y = a.ty = py; a.vx = a.vy = 0;
            m.top.Koy(px + topYan, py + .3f, bz); m.top.vy = -6; m.top.vz = -1;
        }

        // Yukarı kaydırma (dy < 0). sp px/ms; dx yan bileşen.
        static Kaydirma Sw(Jest j, float dx = 0, float dist = 25, float R = 46)
        {
            switch (j)
            {
                case Jest.Dokunus: return new Kaydirma { dx = 0, dy = -1, speed = 0, dist = dist, R = R, tap = true };
                case Jest.Asagi: return new Kaydirma { dx = dx * .5f, dy = 140, speed = 1.1f, dist = dist, R = R };
                case Jest.Kavis: return new Kaydirma { dx = dx, dy = -150, speed = 1.2f, dist = dist, R = R, curved = true };
                case Jest.Hizli: return new Kaydirma { dx = dx, dy = -200, speed = 2.3f, dist = dist, R = R };
                case Jest.Yavas: return new Kaydirma { dx = dx, dy = -170, speed = .5f, dist = dist, R = R };
                default: return new Kaydirma { dx = dx, dy = -160, speed = 1.2f, dist = dist, R = R };
            }
        }

        struct Sonuc { public bool vurdu, icerde; public Vurus tur; public Jest jest; public bool kesik; public Isabet isabet; public float kalite, v0, x, y, x0; }

        // Vuruşu yap, topu hakemle birlikte ilk karşı zemin sekmesine kadar uçur.
        static Sonuc Vur(Mac m, Kaydirma sw)
        {
            var r = new Sonuc { x0 = m.top.x };
            m.OlaylariBosalt();
            if (!m.Kaydir(sw)) return r;
            r.vurdu = true; r.v0 = m.top.Hiz();
            for (int i = 0; i < m.olguN; i++) if (m.olgu[i].tur == Ev.Vurus) { var e = m.olgu[i]; r.tur = e.vurus; r.jest = e.jest; r.kesik = e.kesik; r.isabet = e.isabet; r.kalite = e.kalite; }
            for (int k = 0; k < 240 * 6; k++)
            {
                m.top.Adim();
                for (int j = 0; j < m.top.temasN; j++)
                {
                    var t = m.top.temas[j]; var kr = m.kural.TemasAl(ref t);
                    if (kr != Karar.Yok) return r;
                    if (t.yuzey == Yuzey.Zemin && t.y > 0) { r.icerde = true; r.x = t.x; r.y = t.y; return r; }
                }
            }
            return r;
        }

        public static int Kos()
        {
            int h = 0;
            h += Tablo(); h += Yon(); h += El(); h += Kademe(); h += Yardimlar(); h += Arcade(); h += Uyum();
            return h;
        }

        // 1) Tablo: her bölge × jest → beklenen tür; Iyi isabetle (dist .6R) 24 tohumda içeri düşme oranı.
        static int Tablo()
        {
            int h = 0;
            var J = new[] { Jest.Dokunus, Jest.Hizli, Jest.Orta, Jest.Yavas, Jest.Asagi, Jest.Kavis };
            var B = new[] { Bolge.On, Bolge.OnDerin, Bolge.Dip, Bolge.Ust, Bolge.DipCam, Bolge.UstCam };
            var E = new Vurus[6, 6]
            {   //          Dokunus        Hizli          Orta           Yavas          Asagi           Kavis
                /* On   */ { Vurus.Blok,    Vurus.Volea,   Vurus.Volea,   Vurus.Volea,   Vurus.Dejada,   Vurus.Volea },
                /* OnD  */ { Vurus.Blok,    Vurus.Volea,   Vurus.Volea,   Vurus.Volea,   Vurus.Dejada,   Vurus.Volea },
                /* Dip  */ { Vurus.Drive,   Vurus.Sert,    Vurus.Drive,   Vurus.Globo,   Vurus.Chiquita, Vurus.Drive },
                /* Ust  */ { Vurus.Bandeja, Vurus.Remate,  Vurus.Bandeja, Vurus.Bandeja, Vurus.Dejada,   Vurus.Vibora },
                /* DipC */ { Vurus.Drive,   Vurus.Bajada,  Vurus.Drive,   Vurus.Globo,   Vurus.Chiquita, Vurus.Drive },
                /* UstC */ { Vurus.Bandeja, Vurus.Bajada,  Vurus.Bandeja, Vurus.Bandeja, Vurus.Dejada,   Vurus.Vibora },
            };
            Console.WriteLine("  tablo (Yarı yardımlı, Iyi isabet, 24 tohum: içeri %, ilk hız m/s)");
            for (int bi = 0; bi < B.Length; bi++)
            {
                string satir = "    " + B[bi].ToString().PadRight(7);
                for (int ji = 0; ji < J.Length; ji++)
                {
                    int ic = 0, n = 24; float v = 0; Sonuc s0 = default(Sonuc);
                    for (int t = 0; t < n; t++)
                    {
                        var m = Kur(B[bi], Yardim.YariYardimli, 40 + (uint)t);
                        var s = Vur(m, Sw(J[ji], t % 2 == 0 ? 60 : -60, 28)); if (t == 0) s0 = s;
                        if (s.icerde) ic++; v += s.v0;
                    }
                    bool kesikBek = J[ji] == Jest.Kavis && E[bi, ji] != Vurus.Vibora;
                    h += T.Dogru(s0.vurdu, B[bi] + "/" + J[ji] + ": vuruş olmadı (erişim)");
                    h += T.Dogru(s0.tur == E[bi, ji], B[bi] + "/" + J[ji] + ": beklenen " + E[bi, ji] + ", gelen " + s0.tur);
                    h += T.Dogru(s0.jest == J[ji], B[bi] + "/" + J[ji] + ": jest " + s0.jest);
                    h += T.Dogru(s0.kesik == kesikBek, B[bi] + "/" + J[ji] + ": kesik " + s0.kesik);
                    // Iyi isabetle tablodaki her vuruş oynanabilir olmalı: en az %80 içeri (kötü konum yok, sahne kanonik).
                    h += T.Dogru(ic * 100 / n >= 80, B[bi] + "/" + J[ji] + " (" + s0.tur + "): içeri yalnız %" + ic * 100 / n);
                    satir += " " + (J[ji] + ":" + s0.tur).PadRight(17) + ("%" + ic * 100 / n).PadLeft(4) + " " + (v / n).ToString("0.0").PadLeft(4);
                }
                Console.WriteLine(satir);
            }
            // Rehber tablosu (2026-12-13): oyuncuya gösterilen tablo Mac.TabloTuru'dan çizilir; aynı beklenen tabloyla gerçek vuruşla
            // birebir aynı olmalı (rehber hiçbir hücrede yalan söylemez).
            for (int bi = 0; bi < B.Length; bi++)
            {
                var rb = B[bi] == Bolge.Ust || B[bi] == Bolge.UstCam ? Mac.VurusBolge.BasUstu : B[bi] == Bolge.Dip || B[bi] == Bolge.DipCam ? Mac.VurusBolge.Dip : Mac.VurusBolge.FileOnu;
                bool camY = B[bi] == Bolge.DipCam || B[bi] == Bolge.UstCam;
                for (int ji = 0; ji < J.Length; ji++)
                {
                    bool rk; var rt = Mac.TabloTuru(J[ji], rb, camY, false, out rk);
                    h += T.Dogru(rt == E[bi, ji], "rehber " + B[bi] + "/" + J[ji] + ": tablo " + rt + ", oyun " + E[bi, ji]);
                    h += T.Dogru(rk == (J[ji] == Jest.Kavis && E[bi, ji] != Vurus.Vibora), "rehber " + B[bi] + "/" + J[ji] + ": kesik " + rk);
                }
            }
            { bool rk; h += T.Dogru(Mac.TabloTuru(Jest.Dokunus, Mac.VurusBolge.Dip, false, true, out rk) == Vurus.Globo, "rehber: dipte dokunuş, rakip filede Globo"); }
            // Bağlam jesti değiştirmez: dipte dokunuş, rakip filedeyse lob (güvenli dönüş), değilse drive. Başka bağlam farkı yok.
            var mf = Kur(Bolge.Dip, Yardim.YariYardimli, 7, true);
            h += T.Dogru(mf.KaydirmaTuru(Sw(Jest.Dokunus)) == Vurus.Globo, "dipte dokunuş, rakip filede: Globo değil");
            h += T.Dogru(mf.KaydirmaTuru(Sw(Jest.Orta)) == Vurus.Drive, "rakip filede orta kaydırma artık Drive olmalı (eskiden Chiquita)");
            // Jest sınırları: eşik değerleri ve "neredeyse yatay" kaydırma.
            h += T.Dogru(Mac.JestOku(new Kaydirma { dx = 200, dy = 40, speed = 1.2f }) == Jest.Orta, "hafif aşağı kayan yan kaydırma aşağı sayıldı");
            h += T.Dogru(Mac.JestOku(new Kaydirma { dx = 100, dy = 100, speed = 1.2f }) == Jest.Asagi, "45° aşağı kaydırma aşağı değil");
            h += T.Dogru(Mac.JestOku(new Kaydirma { dy = -100, speed = 1.71f }) == Jest.Hizli && Mac.JestOku(new Kaydirma { dy = -100, speed = 1.69f }) == Jest.Orta, "hızlı eşiği 1,7");
            h += T.Dogru(Mac.JestOku(new Kaydirma { dy = -100, speed = .74f }) == Jest.Yavas && Mac.JestOku(new Kaydirma { dy = -100, speed = .76f }) == Jest.Orta, "yavaş eşiği 0,75");
            h += T.Dogru(Mac.JestOku(new Kaydirma { dy = -100, speed = 2.5f, curved = true }) == Jest.Kavis, "kavis hızdan önce gelmeli");
            h += T.Dogru(Mac.JestOku(new Kaydirma { dy = 100, speed = 1f, curved = true }) == Jest.Asagi, "aşağı kavisten önce gelmeli");
            // Sert ile derin voleyi ayıran şey hız: file önünde hızlı vole yavaş voleden en az 5 m/s hızlı çıkar; ikisi de derine (≥ 7,5 m) düşer.
            float vH = 0, vY = 0, dH = 0, dY = 0; int nH = 0, nY = 0;
            for (int t = 0; t < 20; t++)
            {
                var a = Vur(Kur(Bolge.On, Yardim.YariYardimli, 300 + (uint)t), Sw(Jest.Hizli, 0, 5)); vH += a.v0; if (a.icerde) { dH += a.y; nH++; }
                var b = Vur(Kur(Bolge.On, Yardim.YariYardimli, 300 + (uint)t), Sw(Jest.Yavas, 0, 5)); vY += b.v0; if (b.icerde) { dY += b.y; nY++; }
            }
            Console.WriteLine("  file önü vole: hızlı " + (vH / 20).ToString("0.0") + " m/s, ilk sekme " + (dH / Math.Max(1, nH)).ToString("0.0") + " m · yavaş " + (vY / 20).ToString("0.0") + " m/s, " + (dY / Math.Max(1, nY)).ToString("0.0") + " m");
            h += T.Dogru(vH / 20 - vY / 20 >= 5, "hızlı vole yavaş voleden belirgin hızlı değil");
            h += T.Dogru(dY / Math.Max(1, nY) >= 7.5f && dH / Math.Max(1, nH) >= 7.5f, "sert/derin vole derine düşmüyor");
            return h;
        }

        // 2) Yön: yatay bileşen topun gideceği yanı seçer (her bölgede, tam orta isabetle).
        static int Yon()
        {
            int h = 0;
            foreach (var b in new[] { Bolge.On, Bolge.Dip, Bolge.Ust })
                foreach (var j in new[] { Jest.Hizli, Jest.Orta, Jest.Yavas, Jest.Asagi, Jest.Kavis })
                {
                    var sag = Vur(Kur(b, Yardim.Pro, 11), Sw(j, 150, 0)); var sol = Vur(Kur(b, Yardim.Pro, 11), Sw(j, -150, 0));
                    h += T.Dogru(sag.icerde && sol.icerde && sag.x > sol.x + 1.5f, b + "/" + j + ": sağa ve sola kaydırma yanı seçmiyor (" + sag.x.ToString("0.0") + " / " + sol.x.ToString("0.0") + ")");
                }
            return h;
        }

        // 3) Forehand/backhand seçim değildir: topun gövdenin hangi yanına geldiği belirler (aynı jest, iki yan).
        static int El()
        {
            int h = 0;
            var f = Kur(Bolge.Dip, Yardim.YariYardimli, 3, false, .45f); f.Kaydir(Sw(Jest.Orta)); h += T.Dogru(!f.s[0].ters, "sağdaki top backhand oldu");
            var bh = Kur(Bolge.Dip, Yardim.YariYardimli, 3, false, -.45f); bh.Kaydir(Sw(Jest.Orta)); h += T.Dogru(bh.s[0].ters, "soldaki top forehand oldu");
            h += T.Dogru(f.s[0].vurus == bh.s[0].vurus, "el türü değiştirdi");
            return h;
        }

        // 4) İsabet kademeleri: tam orta daha hızlı ve isabetli, kötü daha zayıf ve dağınık ama hâlâ çoğunlukla içeri (Pro, dip, hızlı).
        static int Kademe()
        {
            int h = 0; const int n = 60;
            var dist = new[] { 5f, 30f, 62f };   // R = 46: .11 (TamOrta) · .65 (Iyi) · 1.35 (Kotu, Pro)
            var ad = new[] { "TamOrta", "Iyi", "Kotu" };
            float[] v = new float[3], sx = new float[3], ic = new float[3], ort = new float[3];
            foreach (var j in new[] { Jest.Hizli, Jest.Orta })
            {
                for (int q = 0; q < 3; q++)
                {
                    float s1 = 0, s2 = 0, vv = 0, oy = 0; int ii = 0; Isabet beklenen = (Isabet)(2 - q); Isabet gelen = Isabet.Iyi; float kal = 0;
                    for (int t = 0; t < n; t++)
                    {
                        var r = Vur(Kur(Bolge.Dip, Yardim.Pro, 900 + (uint)t), Sw(j, 0, dist[q])); vv += r.v0; gelen = r.isabet; kal = r.kalite;
                        if (r.icerde) { ii++; s1 += r.x; s2 += r.x * r.x; oy += r.y; }
                    }
                    h += T.Dogru(gelen == beklenen, j + " " + ad[q] + ": isabet " + gelen);
                    h += T.Dogru(q == 0 ? kal >= .75f : q == 1 ? kal >= .4f && kal < .75f : kal < .4f, j + " " + ad[q] + ": kalite bandı dışında " + kal);
                    float mu = s1 / Math.Max(1, ii); v[q] = vv / n; sx[q] = (float)Math.Sqrt(Math.Max(0, s2 / Math.Max(1, ii) - mu * mu)); ic[q] = 100f * ii / n; ort[q] = oy / Math.Max(1, ii);
                }
                Console.WriteLine("  isabet (" + j + ", Pro, dip): " + ad[0] + " " + v[0].ToString("0.0") + " m/s ±" + sx[0].ToString("0.00") + " m %" + ic[0] + " derin " + ort[0].ToString("0.0")
                    + " · " + ad[1] + " " + v[1].ToString("0.0") + " ±" + sx[1].ToString("0.00") + " %" + ic[1] + " " + ort[1].ToString("0.0")
                    + " · " + ad[2] + " " + v[2].ToString("0.0") + " ±" + sx[2].ToString("0.00") + " %" + ic[2] + " " + ort[2].ToString("0.0"));
                h += T.Dogru(v[0] > v[1] + .3f && v[1] > v[2] + .3f, j + ": hız sırası TamOrta > Iyi > Kotu değil");
                h += T.Dogru(sx[0] < sx[1] && sx[1] < sx[2], j + ": dağılım sırası TamOrta < Iyi < Kotu değil");
                h += T.Dogru(ort[2] < ort[1] - .7f, j + ": kötü vuruş kısa düşmüyor (rakibe hazır top)");
                h += T.Dogru(ic[0] >= 95 && ic[1] >= 85, j + ": tam orta / iyi vuruş içeri düşmüyor");
                h += T.Dogru(ic[2] >= 75, j + ": kötü vuruş fazla dışarı/fileye (haksız ıska): %" + ic[2]);
            }
            // Kısa vuruşta kötü isabet topu kaldırır (uzun düşer), fileye gömmez: drop file önünden.
            float dTo = 0, dKo = 0; int iKo = 0;
            for (int t = 0; t < n; t++)
            {
                var a = Vur(Kur(Bolge.On, Yardim.Pro, 500 + (uint)t), Sw(Jest.Asagi, 0, 5)); dTo += a.y;
                var b = Vur(Kur(Bolge.On, Yardim.Pro, 500 + (uint)t), Sw(Jest.Asagi, 0, 62)); if (b.icerde) { dKo += b.y; iKo++; }
            }
            Console.WriteLine("  drop: tam orta ilk sekme " + (dTo / n).ToString("0.0") + " m · kötü " + (dKo / Math.Max(1, iKo)).ToString("0.0") + " m, içeri %" + iKo * 100 / n);
            h += T.Dogru(dKo / Math.Max(1, iKo) > dTo / n + .5f && iKo * 100 / n >= 80, "kötü drop kalkmıyor ya da fileye gidiyor");
            return h;
        }

        // 5) Yardım kademeleri: erişim, yavaşlama tabanı, tam orta halkası, "kötü yok" notu, yön düzeltmesi.
        static int Yardimlar()
        {
            int h = 0;
            var Y = new[] { Yardim.Yardimli, Yardim.YariYardimli, Yardim.Pro };
            float[] ux = new float[3]; float[] taban = new float[3];
            for (int i = 0; i < 3; i++)
            {
                var m = Kur(Bolge.Dip, Y[i], 1); taban[i] = m.PencereTaban();
                // Erişim: omuz hizasında (uzanma yok) gövdeden 1,4 m'deki top.
                var e = Kur(Bolge.Dip, Y[i], 1, false, 1.3f); e.top.z = 1.6f; bool uz; bool er = e.Erisim(e.s[0], out uz);
                h += T.Dogru(er == (Y[i] != Yardim.Pro), Y[i] + ": 1,4 m'deki top erişim " + er);
                // Halka dışı (1,35 R): Yardımlı'da Iyi, diğerlerinde Kotu. Halka .35 R: Pro'da tam orta değil.
                var k = Vur(Kur(Bolge.Dip, Y[i], 2), Sw(Jest.Orta, 0, 62)); h += T.Dogru(k.isabet == (Y[i] == Yardim.Yardimli ? Isabet.Iyi : Isabet.Kotu), Y[i] + ": halka dışı " + k.isabet);
                var o = Vur(Kur(Bolge.Dip, Y[i], 2), Sw(Jest.Orta, 0, 16)); h += T.Dogru(o.isabet == (Y[i] == Yardim.Pro ? Isabet.Iyi : Isabet.TamOrta), Y[i] + ": .35R " + o.isabet);
                // Yön düzeltmesi: uç sağa kaydırma (r = 1,3), 30 tohumun ortalama enine düşüşü.
                float sxx = 0; int n = 0;
                for (int t = 0; t < 30; t++) { var r = Vur(Kur(Bolge.Dip, Y[i], 60 + (uint)t), new Kaydirma { dx = 260, dy = -100, speed = 1.2f, dist = 10, R = 46 }); if (r.icerde) { sxx += r.x; n++; } }
                ux[i] = sxx / Math.Max(1, n);
                h += T.Dogru(n >= 24, Y[i] + ": uç yön kaydırması çoğunlukla dışarı (" + n + "/30)");
            }
            Console.WriteLine("  yardım: pencere tabanı " + taban[0] + " / " + taban[1] + " / " + taban[2] + " · uç sağa kaydırmada ortalama düşüş x " + ux[0].ToString("0.0") + " / " + ux[1].ToString("0.0") + " / " + ux[2].ToString("0.0") + " m");
            h += T.Dogru(taban[0] < taban[1] && taban[1] < taban[2], "pencere tabanı kademeyle artmıyor (Yardımlı en yavaş)");
            h += T.Dogru(ux[0] < ux[1] - .3f && ux[1] < ux[2] - .3f, "yön düzeltmesi kademeyle azalmıyor");
            h += T.Dogru(ux[0] <= Mac.YON_SINIR[0] + .4f, "Yardımlı uç kaydırmayı çizgiye yakın bırakıyor");
            // Eski bayrak uyumu: kolay = true → Yardımlı, false → Pro.
            h += T.Dogru(new MacAyar { kolay = false }.yardim == Yardim.Pro && new MacAyar().kolay, "MacAyar.kolay uyumu");
            return h;
        }

        // 6) Arcade (2026-12-10): tam orta zinciri, güç vuruşu, zincirin sıfırlanması.
        static int Arcade()
        {
            int h = 0;
            var m = Kur(Bolge.Dip, Yardim.Pro, 77);
            h += T.Dogru(m.zincir == 0 && !m.gucHazir, "yeni maçta zincir boş değil");
            for (int i = 0; i < Mac.ZINCIR_GUC; i++) { Hazirla(m, Bolge.Dip); m.OlaylariBosalt(); m.Kaydir(Sw(Jest.Orta, 0, 5)); }
            h += T.Dogru(m.zincir == Mac.ZINCIR_GUC && m.gucHazir, "üç tam orta güç hazırlamadı: zincir " + m.zincir + " hazır " + m.gucHazir);
            Hazirla(m, Bolge.Dip); m.OlaylariBosalt(); m.Kaydir(Sw(Jest.Orta, 0, 5)); float vGuc = m.top.Hiz();
            bool gucOlgu = false; for (int i = 0; i < m.olguN; i++) if (m.olgu[i].tur == Ev.Vurus) gucOlgu = m.olgu[i].guc;
            h += T.Dogru(gucOlgu, "güç vuruşu olayda işaretli değil");
            h += T.Dogru(m.zincir == 0 && !m.gucHazir, "güç vuruşu zinciri tüketmedi");
            var n = Kur(Bolge.Dip, Yardim.Pro, 77); n.Kaydir(Sw(Jest.Orta, 0, 5)); float vNormal = n.top.Hiz();
            bool olguYok = true; for (int i = 0; i < n.olguN; i++) if (n.olgu[i].tur == Ev.Vurus && n.olgu[i].guc) olguYok = false;
            h += T.Dogru(olguYok, "sıradan vuruş güç işaretli");
            Console.WriteLine("  güç vuruşu " + vGuc.ToString("0.0") + " m/s · aynı tam orta " + vNormal.ToString("0.0") + " m/s");
            h += T.Dogru(vGuc > vNormal * 1.05f, "güç vuruşu belirgin hızlı değil");
            // Tam orta olmayan vuruş ve dokunuş zinciri sıfırlar.
            var k = Kur(Bolge.Dip, Yardim.Pro, 78); k.Kaydir(Sw(Jest.Orta, 0, 5)); Hazirla(k, Bolge.Dip); k.Kaydir(Sw(Jest.Orta, 0, 5));
            h += T.Dogru(k.zincir == 2, "iki tam orta zincir 2 değil: " + k.zincir);
            Hazirla(k, Bolge.Dip); k.Kaydir(Sw(Jest.Orta, 0, 30)); h += T.Dogru(k.zincir == 0, "iyi isabet zinciri sıfırlamadı");
            Hazirla(k, Bolge.Dip); k.Kaydir(Sw(Jest.Orta, 0, 5)); Hazirla(k, Bolge.Dip); k.Kaydir(Sw(Jest.Dokunus)); h += T.Dogru(k.zincir == 0, "dokunuş zinciri sıfırlamadı");
            // Kaybedilen sayı zinciri ve hazır gücü düşürür: top oyuncunun yarısında iki kez seker (rakip kazanır).
            var l = Kur(Bolge.Dip, Yardim.Pro, 79);
            for (int i = 0; i < Mac.ZINCIR_GUC; i++) { Hazirla(l, Bolge.Dip); l.Kaydir(Sw(Jest.Orta, 0, 5)); }
            h += T.Dogru(l.gucHazir, "kayıp sayı sahnesi: güç hazır değil");
            l.kural.ServisBasla(1, true); l.kural.servis = false; l.kural.sek = 1; l.kural.gecti = true; l.alan = -1;
            l.top.Koy(3.5f, -5f, .4f); l.top.vy = -1; l.top.vz = -2; l.OlaylariBosalt();
            for (int i = 0; i < 600 && l.faz == Faz.Ralli; i++) l.Guncelle(1f / 60f);
            h += T.Dogru(l.sonKazanan == 1 && l.zincir == 0 && !l.gucHazir, "kaybedilen sayı zinciri sıfırlamadı (kazanan " + l.sonKazanan + ", zincir " + l.zincir + ")");
            h += T.Dogru(l.sonOdul == Odul.Yok, "rakibin sayısında ödül");
            return h;
        }

        // 7) Uyumsuz jest (2026-12-10 denge): diz altındaki topa sert vuruş ve dipten smaç, aynı zamanlamayla uygun jestten zayıf;
        // Yardımlı'da "kötü" yazılmaz.
        static int Uyum()
        {
            int h = 0;
            var a = Kur(Bolge.Dip, Yardim.Pro, 5); a.top.z = .5f; a.OlaylariBosalt(); a.Kaydir(Sw(Jest.Hizli, 0, 5));
            Isabet qa = Isabet.TamOrta; for (int i = 0; i < a.olguN; i++) if (a.olgu[i].tur == Ev.Vurus) qa = a.olgu[i].isabet;
            h += T.Dogru(qa != Isabet.TamOrta, "diz altındaki topa sert vuruş hâlâ tam orta");
            var b = Kur(Bolge.Dip, Yardim.Yardimli, 5); b.top.z = .5f; b.OlaylariBosalt(); b.Kaydir(Sw(Jest.Hizli, 0, 62));
            Isabet qb = Isabet.Kotu; for (int i = 0; i < b.olguN; i++) if (b.olgu[i].tur == Ev.Vurus) qb = b.olgu[i].isabet;
            h += T.Dogru(qb == Isabet.Iyi, "Yardımlı'da uyumsuz jest kötü yazıldı: " + qb);
            var c = Kur(Bolge.UstCam, Yardim.Pro, 5); c.kural.duvarSonrasi = false; c.OlaylariBosalt(); c.Kaydir(Sw(Jest.Hizli, 0, 5));
            Isabet qc = Isabet.TamOrta; Vurus vc = Vurus.Yok; for (int i = 0; i < c.olguN; i++) if (c.olgu[i].tur == Ev.Vurus) { qc = c.olgu[i].isabet; vc = c.olgu[i].vurus; }
            h += T.Dogru(vc == Vurus.Remate && qc != Isabet.TamOrta, "dipten smaç uyumsuz sayılmadı: " + vc + " " + qc);
            return h;
        }
    }
}
