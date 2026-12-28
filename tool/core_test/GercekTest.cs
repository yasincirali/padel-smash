// Gerçek padelle karşılaştırma ölçüsü (2026-12-19, tur-4; yasin: "oyun dinamiklerine odaklanalım: adımlamalar, vuruşlar, bu
// spora özel duvar kullanımı, top fiziği; iteratif sürekli iyileştirelim"). Her turda aynı tohumlarla koşar ve dört alanın
// sayılarını kaynaklı gerçek değerlerin yanına yazar; tur raporu bu satırlardan çıkar. İddialar yalnız bu turda değişeni kilitler.
// Kaynaklar (docs/vurus-ve-animasyon.md §2 ve §7'ye eklendi):
//  [K20] Martín-Miguel ve ark. 2024, WPT 2020, 3.239 sayı: sayı 10–11 vuruş, 13,5–14,8 sn, 0,80 vuruş/sn. Sayıda en az bir kez
//        (erkek, Tablo 3–4, set aralığı): lob %76–81, vole %58–78, bandeja %44–48, düz smaç %30–33, arka cam forehand %42–45,
//        arka cam backhand %34–36, yan cam %7–26, bajada %14–17, direkt (sekip camsız) forehand %60–64, backhand %67–71. (2026-12-20 düzeltme: özetteki "%30–48" arka cam ve düz smacın birlikte
//        aralığıdır; ilk sürüm bunu duvar vuruşunun tamamı sanıp duvar payını "fazla" buluyordu.)
//  [K31] Bates, geri koşu: azami geri koşu hızı ileri koşunun ort. %69,8'i (%60–79).
//  [K32] Movement patterns and player load in professional padel (Biol Sport 2025, 83 oyuncu, WIMU): azami hız medyan 15,2 km/h,
//        azami ivme 4,61 m/s², azami yavaşlama −4,54 m/s²; ivmelerin ~%80'i 1–2 m'lik.
using System;
using System.Collections.Generic;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class GercekTest
    {
        static string F(double v, string f = "0.0") { return v.ToString(f, System.Globalization.CultureInfo.InvariantCulture); }

        public struct Olcu
        {
            public int sayi, vurus, mac; public double sure, ralliSure;
            public int pVole, pLob, pBandeja, pSmac, pDuvar, pBajada;            // en az bir kez görülen sayı sayısı
            public int[] tur;
            public double geriYol, ileriYol, yanYol, geriHizT; public int geriN;   // hareket (kare kare, sporcunun bakış çerçevesinde)
            public List<float> azamiHiz, azamiIvme; public double yolSayi;
            public int camSans, camDondu, camKazan;                        // sekip arka cama giden top: savunan çift geri döndürdü mü
            public int sertDurus;                                          // sayı içinde (servis hatası sonrası kurulum dahil) 0,1 sn'de > 25 m/s²
        }

        // Dört YZ (insanBot) maçı; tohumlar sabit. Ölçü yalnız olaylardan ve sporcu konumlarından (Core'a dokunmaz).
        public static Olcu Olc(int n, uint tohum0, float beceri)
        {
            var o = new Olcu { tur = new int[16], azamiHiz = new List<float>(), azamiIvme = new List<float>() };
            for (int mn = 0; mn < n; mn++)
            {
                var m = new Mac(new MacAyar { tohum = tohum0 + (uint)mn, insanBot = true, ortakBeceri = beceri, rakipBeceri = beceri, insanBeceri = beceri, ilkServis = mn % 2 });
                const float dt = 1f / 60f;
                var ox = new float[4]; var oy = new float[4]; var ovx = new float[4]; var ovy = new float[4]; var vmax = new float[4]; var amax = new float[4];
                var hx = new float[4, 6]; var hy = new float[4, 6]; int hk = 0;   // 0,1 sn'lik pencere (6 kare): ivme cihaz ölçüsü gibi yumuşak
                for (int i = 0; i < 4; i++) { ox[i] = m.s[i].x; oy[i] = m.s[i].y; }
                bool ralli = false, vole = false, lob = false, bandeja = false, smac = false, duvar = false, bajada = false; double bas = 0;
                int sonVuranTaraf = -1, ralliKare = 0; bool sekti = false, camBekle = false; int camTaraf = -1; var camSayi = new int[2];
                for (int kare = 0; kare < 60 * 60 * 40 && m.faz != Faz.Bitti; kare++)
                {
                    m.Guncelle(dt);
                    for (int i = 0; i < 4; i++)
                    {
                        var a = m.s[i]; float vx = (a.x - ox[i]) / dt, vy = (a.y - oy[i]) / dt, v = (float)Math.Sqrt(vx * vx + vy * vy);
                        if (ralli)
                        {
                            float ileri = (a.taraf == 0 ? 1 : -1) * vy, yol = v * dt;
                            if (v > .3f) { float c = ileri / v; if (c < -.5f) { o.geriYol += yol; o.geriHizT += v; o.geriN++; } else if (c > .5f) o.ileriYol += yol; else o.yanYol += yol; }
                            o.yolSayi += yol;
                            if (v > vmax[i]) vmax[i] = v;
                            if (ralliKare >= 6) { int j0 = hk % 6; float ax = (vx - hx[i, j0]) / (6 * dt), ay = (vy - hy[i, j0]) / (6 * dt), am = (float)Math.Sqrt(ax * ax + ay * ay); if (am > amax[i]) amax[i] = am; if (am > 25) o.sertDurus++; }
                        }
                        hx[i, hk % 6] = vx; hy[i, hk % 6] = vy;
                        ox[i] = a.x; oy[i] = a.y; ovx[i] = vx; ovy[i] = vy;
                    }
                    hk++; ralliKare = ralli ? ralliKare + 1 : 0;
                    for (int k = 0; k < m.olguN; k++)
                    {
                        var e = m.olgu[k];
                        if (e.tur == Ev.Vurus)
                        {
                            if (e.vurus == Vurus.Servis) { ralli = true; bas = m.saat; vole = lob = bandeja = smac = duvar = bajada = false; }
                            o.vurus++; o.tur[(int)e.vurus]++;
                            if (e.vurus == Vurus.Volea || e.vurus == Vurus.Blok || e.vurus == Vurus.Dejada) vole = true;
                            if (e.vurus == Vurus.Globo) lob = true;
                            if (e.vurus == Vurus.Bandeja) bandeja = true;
                            if (e.vurus == Vurus.Remate) smac = true;
                            if (e.vurus == Vurus.Bajada) bajada = true;
                            if (m.s[e.kim].duvarCikisi) duvar = true;
                            int vt = m.s[e.kim].taraf;
                            if (camBekle && vt == camTaraf) { o.camDondu++; camBekle = false; }
                            sonVuranTaraf = vt; sekti = false;
                        }
                        else if (e.tur == Ev.Zemin && sonVuranTaraf >= 0 && Kort.TarafOf(e.y) != sonVuranTaraf) sekti = true;
                        else if (e.tur == Ev.Cam && sekti && !camBekle && Math.Abs(e.y) > Kort.YARI_BOY - .2f && Kort.TarafOf(e.y) != sonVuranTaraf)
                        { camBekle = true; camTaraf = Kort.TarafOf(e.y); o.camSans++; camSayi[camTaraf]++; }
                        else if (e.tur == Ev.Sayi)
                        {
                            o.camKazan += camSayi[e.kim];   // cama giden topun savunanı sayıyı sonunda aldı mı (cam topu başına)
                            camBekle = false; camSayi[0] = camSayi[1] = 0;
                            if (ralli) { o.sayi++; o.ralliSure += m.saat - bas; if (vole) o.pVole++; if (lob) o.pLob++; if (bandeja) o.pBandeja++; if (smac) o.pSmac++; if (duvar) o.pDuvar++; if (bajada) o.pBajada++; }
                            ralli = false; sonVuranTaraf = -1;
                        }
                    }
                    m.OlaylariBosalt();
                }
                o.mac++; o.sure += m.saat;
                for (int i = 0; i < 4; i++) { o.azamiHiz.Add(vmax[i]); o.azamiIvme.Add(amax[i]); }
            }
            return o;
        }

        static float Med(List<float> l) { var a = l.ToArray(); Array.Sort(a); return a.Length == 0 ? float.NaN : a[a.Length / 2]; }
        static string P(int a, int b) { return "%" + F(100.0 * a / Math.Max(1, b), "0"); }

        public static void Yaz(string ad, Olcu o)
        {
            int s = Math.Max(1, o.sayi), v = Math.Max(1, o.vurus); double yol = Math.Max(1e-3, o.geriYol + o.ileriYol + o.yanYol);
            Console.WriteLine("  [" + ad + "] " + o.mac + " maç, " + o.sayi + " sayı");
            Console.WriteLine("    ritim: vuruş/sayı " + F((double)o.vurus / s) + " [K20 10–11] · sayı " + F(o.ralliSure / s) + " sn [K20 13,5–14,8] · tempo " + F(o.vurus / Math.Max(1e-3, o.ralliSure), "0.00") + " vuruş/sn [K20 0,80]");
            Console.WriteLine("    sayıda en az bir kez: vole " + P(o.pVole, s) + " [K20 58–78] · lob " + P(o.pLob, s) + " [K20 76–81] · bandeja " + P(o.pBandeja, s) + " [K20 44–48] · duvar vuruşu " + P(o.pDuvar, s) + " [K20 arka cam FH 42–45, BH 34–36, yan 7–26] · smaç " + P(o.pSmac, s) + " [K20 düz 30–33] · bajada " + P(o.pBajada, s) + " [K20 14–17]");
            string t = "    vuruş payı:"; foreach (Vurus u in Enum.GetValues(typeof(Vurus))) if (o.tur[(int)u] > 0) t += " " + u + " " + P(o.tur[(int)u], v); Console.WriteLine(t);
            Console.WriteLine("    hareket: sayı başı yol " + F(o.yolSayi / s / 4, "0.0") + " m/sporcu · yön payı ileri " + F(100 * o.ileriYol / yol, "0") + "% yan " + F(100 * o.yanYol / yol, "0") + "% geri " + F(100 * o.geriYol / yol, "0") + "% · geri koşu ort. hız " + F(o.geriHizT / Math.Max(1, o.geriN), "0.00") + " m/s"
                + " · azami hız med " + F(Med(o.azamiHiz) * 3.6, "0.0") + " km/h [K32 15,2] · azami ivme (0,1 sn) med " + F(Med(o.azamiIvme), "0.0") + " m/s² [K32 4,6] · sert duruş " + o.sertDurus + " kare");
            Console.WriteLine("    duvar: sekip arka cama giden top " + o.camSans + " (sayı başı " + F((double)o.camSans / s, "0.00") + ") → savunan döndürdü " + P(o.camDondu, o.camSans) + ", sayıyı sonunda aldı " + P(o.camKazan, o.camSans));
        }

        // Cam sekmesinde dönüşün etkisi (tur-4b). Gerçek vuruşlar (Atis.Coz + canlı Top): file önünden (y −4) dibe atılan top sekip
        // arka cama gider; camdan sonraki ilk zemin sekmesinin cama uzaklığı ("salida" payı: küçükse top camda ölür) ve camdan
        // sonraki tepe. Víbora köşeye: yan cama değince çıkış açısı (cama göre) ve hız.
        public struct Cam { public float zCam, vOut, tepe, mesafe, yanAci, yanV; public bool yanCam; }
        public static Cam CamOlc(Vurus tur, float x0, float y0, float z0, float tx, float ty)
        {
            float vx, vy, vz, wx, wy, wz; Atis.Coz(tur, x0, y0, z0, tx, ty, 1, out vx, out vy, out vz, out wx, out wy, out wz);
            var t = new Top(); t.Koy(x0, y0, z0); t.vx = vx; t.vy = vy; t.vz = vz; t.wx = wx; t.wy = wy; t.wz = wz;
            var c = new Cam { mesafe = float.NaN, zCam = float.NaN, yanAci = float.NaN }; bool sek = false, cam = false;
            for (int i = 0; i < 240 * 6 && !t.durdu && !t.disarda; i++)
            {
                float ovx = t.vx, ovy = t.vy; t.Adim();
                if (cam && t.z > c.tepe) c.tepe = t.z;
                for (int k = 0; k < t.temasN; k++)
                {
                    var e = t.temas[k];
                    if (e.yuzey == Yuzey.Zemin) { if (cam) { c.mesafe = Kort.YARI_BOY - Math.Abs(e.y); return c; } sek = true; }
                    else if (e.yuzey == Yuzey.Cam && sek)
                    {
                        if (Math.Abs(e.y) > Kort.YARI_BOY - .1f) { if (!cam) { cam = true; c.zCam = e.z; c.vOut = t.Hiz(); c.tepe = e.z; } }
                        else if (!c.yanCam) { c.yanCam = true; c.yanAci = (float)(Math.Atan2(Math.Abs(t.vx), Math.Abs(t.vy)) * 180 / Math.PI); c.yanV = t.Hiz(); }
                    }
                }
            }
            return c;
        }
        public static void CamYaz()
        {
            string s = "  [cam] MU_CAM " + F(Top.MU_CAM, "0.00") + " · arka cam, salida (cama uzaklık m / camdan sonra tepe m / çıkış m/s):";
            foreach (var (ad, tur) in new[] { ("bandeja", Vurus.Bandeja), ("víbora", Vurus.Vibora), ("volea", Vurus.Volea), ("drive", Vurus.Drive), ("sert", Vurus.Sert), ("smaç", Vurus.Remate) })
            {
                var c = CamOlc(tur, -1, -4, tur == Vurus.Bandeja || tur == Vurus.Vibora || tur == Vurus.Remate ? 2.4f : 1f, 1.5f, 8.6f);
                s += " " + ad + " " + F(c.mesafe, "0.00") + "/" + F(c.tepe, "0.00") + "/" + F(c.vOut, "0.0");
            }
            Console.WriteLine(s);
            s = "    yan cam (köşeye, temas y −4): cama göre çıkış açısı / hız:";
            foreach (var (ad, tur) in new[] { ("víbora", Vurus.Vibora), ("bandeja", Vurus.Bandeja), ("volea", Vurus.Volea) })
            { var c = CamOlc(tur, -2, -4, tur == Vurus.Volea ? 1f : 2.4f, 3.9f, 7.2f); s += " " + ad + " " + (c.yanCam ? F(c.yanAci, "0") + "° " + F(c.yanV, "0.0") : "yan cama değmedi"); }
            Console.WriteLine(s);
            var u = new Top(); s = "    yan cam 45° (15 m/s, z 1,2) yan dönüş yok/+170/−170 → çıkış açısı:";
            foreach (float wz in new[] { 0f, 170f, -170f }) { u.Koy(4f, 7f, 1.2f); u.vx = 10.6f; u.vy = 10.6f; u.vz = 0; u.wz = wz; for (int i = 0; i < 240; i++) { u.Adim(); if (u.temasN > 0) break; } s += " " + F(Math.Atan2(u.vy, -u.vx) * 57.3, "0") + "°"; }
            Console.WriteLine(s);
        }

        static Olcu son;
        public static Olcu Son { get { return son; } }

        public static int Kos()
        {
            int h = 0;
            CamYaz();
            son = Olc(30, 4400, .6f); Yaz("eşit YZ .6", son);
            var g = Olc(16, 4500, .85f); Yaz("güçlü YZ .85", g);
            h += Iddialar(son);
            // Usta lobu (tur 5h): güçlü YZ'de tempo K20'ye (0,80) yakın kalır ve bajada kaybolmaz. Önce 0,71 / %17.
            h += T.Dogru(g.vurus >= .75f * g.ralliSure, "güçlü YZ temposu 0,75 vuruş/sn altında: " + F(g.vurus / g.ralliSure, "0.00"));
            h += T.Dogru(g.pBajada * 100 >= 8 * g.sayi && g.pBajada * 100 <= 30 * g.sayi, "güçlü YZ bajadalı sayı %8–30 dışında: %" + F(100.0 * g.pBajada / Math.Max(1, g.sayi), "0"));
            return h;
        }

        // Bu turda değişenin kilidi (tur-4a): geri koşu ileri koşudan yavaş (K31), yan koşu arada.
        static int Iddialar(Olcu o)
        {
            int h = 0;
            var m = new Mac(new MacAyar { tohum = 7, ogretici = true }); var p = m.s[2];
            float ileri = Mac.YonHiz(p, 0, -1), geri = Mac.YonHiz(p, 0, 1), yan = Mac.YonHiz(p, 1, 0);   // taraf 1 −y'ye bakar
            Console.WriteLine("    yön hızı (taraf 1): ileri " + F(ileri, "0.00") + " yan " + F(yan, "0.00") + " geri " + F(geri, "0.00") + " m/s");
            h += T.Dogru(geri < .8f * ileri && geri > .6f * ileri, "geri koşu ileri koşunun %60–80'i değil (K31): " + F(geri / ileri, "0.00"));
            h += T.Dogru(yan < ileri && yan > geri, "yan koşu ileri ile geri arasında değil");
            // Cama çakılma (tur-4a): önce 30 maçta rallide 0,1 sn'lik azami ivme medyanı 46,9 m/s² (9,6 m sınırında tek karede duruş).
            // Bajada (tur-4f): önce sayıların %0'ı (planlayıcı cam sonrası yüksek topu hep beklerdi). K20 erkek %14–17.
            h += T.Dogru(o.pBajada * 100 >= 8 * o.sayi && o.pBajada * 100 <= 30 * o.sayi, "bajadalı sayı %8–30 dışında: %" + F(100.0 * o.pBajada / Math.Max(1, o.sayi), "0"));
            h += T.Dogru(o.sertDurus == 0, "sporcu rallide hareket sınırına çakılıyor: " + o.sertDurus + " kare > 25 m/s²");
            return h;
        }
    }
}
