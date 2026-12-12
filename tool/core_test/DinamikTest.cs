// Oyun dinamiği ölçümü (2026-12-12, tur-2; yasin: "vuruşlar, kortta hareket, file vuruşları ve top fiziği sürekli iyileşsin").
// Dört bölüm; sayılar /mnt/project-files/padel/arge/tur-2-olcum.md tablolarına gider. İddialar yalnız bu turda düzeltilen
// kusurları kilitler (file bandı, servis topunun konumu); geri kalanı ölçüm satırıdır.
//  1) Vuruşlar: çözücü + canlı uçuş (duvarlı) — ilk hız, açı, tepe, file payı, ilk sekme, sekme sonrası, arka cam, hedef hatası.
//  2) Hareket: ivme, azami hız, varış/aşma, dönüş; maçta vuruş anında topun gövdeye uzaklığı ve yüksekliği (YZ ve oyuncu).
//  3) File: bant (üst kablo) taraması, tünelleme, maçta file sonuçları.
//  4) Top fiziği: cam/tel/köşe sekmesi, hız bağımlılığı, ağır çekimde görünen yerçekimi, servis topunun sporcuya uzaklığı.
using System;
using System.Collections.Generic;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class DinamikTest
    {
        static string F(double v, string f = "0.00") { return v.ToString(f, System.Globalization.CultureInfo.InvariantCulture); }

        struct Ucus { public float v0, aci, w, tepe, filePay, t1, x1, y1, v1, tepe2, camZ, camVin, camVout, tepe3; public Yuzey duvar; public bool disari, fileTakildi; }

        // Çözücünün atışını canlı (duvarlı) topla uçurur; ilk iki zemin sekmesine ya da dışarıya kadar.
        static Ucus Uc(Vurus tur, float x0, float y0, float z0, float tx, float ty, float guc = 1, float payEk = 0)
        {
            float vx, vy, vz, wx, wy, wz; Atis.Coz(tur, x0, y0, z0, tx, ty, guc, float.NaN, payEk, out vx, out vy, out vz, out wx, out wy, out wz);
            var t = new Top(); t.Koy(x0, y0, z0); t.vx = vx; t.vy = vy; t.vz = vz; t.wx = wx; t.wy = wy; t.wz = wz;
            var u = new Ucus { v0 = t.Hiz(), aci = (float)(Math.Atan2(vz, Math.Sqrt(vx * vx + vy * vy)) * 180 / Math.PI), w = (float)Math.Sqrt(wx * wx + wy * wy + wz * wz), tepe = z0, filePay = float.NaN, camZ = -1 };
            int sek = 0; bool camGordu = false; float sure = 0;
            for (int i = 0; i < 240 * 8 && !t.durdu; i++)
            {
                float oy = t.y, oz = t.z, ox = t.x, ov = t.Hiz(); t.Adim(); sure += Top.DT;
                if ((oy < 0) != (t.y < 0) && float.IsNaN(u.filePay)) { float k = oy / (oy - t.y); u.filePay = oz + (t.z - oz) * k - Kort.FileYuk(ox + (t.x - ox) * k); }
                if (sek == 0 && t.z > u.tepe) u.tepe = t.z;
                if (sek == 1 && !camGordu && t.z > u.tepe2) u.tepe2 = t.z;
                if (camGordu && t.z > u.tepe3) u.tepe3 = t.z;
                for (int k = 0; k < t.temasN; k++)
                {
                    var c = t.temas[k];
                    if (c.yuzey == Yuzey.File || c.yuzey == Yuzey.Bant) u.fileTakildi |= c.yuzey == Yuzey.File;
                    if (c.yuzey == Yuzey.Zemin) { sek++; if (sek == 1) { u.t1 = sure; u.x1 = c.x; u.y1 = c.y; u.v1 = t.Hiz(); } }
                    else if ((c.yuzey == Yuzey.Cam || c.yuzey == Yuzey.Tel) && sek == 1 && !camGordu) { camGordu = true; u.duvar = c.yuzey; u.camZ = c.z; u.camVin = ov; u.camVout = c.hiz; }
                    else if (c.yuzey == Yuzey.Disari) u.disari = true;
                }
                if (t.disarda || sek >= 2) break;
            }
            return u;
        }

        public static int Kos()
        {
            int h = 0;
            h += Vuruslar(); h += Hareket(); h += File(); h += Fizik(); h += Maclar();
            return h;
        }

        // ---------------------------------------------------------------- 1) Vuruşlar
        static int Vuruslar()
        {
            Console.WriteLine("  [1] vuruş            km/h  açı°  ω    tepe  file+  t1s  ilk sekme(y) hata(x,y)  sekme sonrası v/tepe  arka duvar z/vin→vout tepe3 dışarı");
            var satir = new (string ad, Vurus v, float x0, float y0, float z0, float tx, float ty, float guc, float pay)[]
            {
                ("servis", Vurus.Servis, 2.2f, -7.3f, .85f, -2.5f, 5.0f, 1, 0),
                ("drive dip", Vurus.Drive, 1, -8, .9f, -2, 7.6f, 1, 0),
                ("drive dip yavaş .92", Vurus.Drive, 1, -8, .9f, -2, 7.6f, .92f, 0),
                ("drive dip hızlı 1.04", Vurus.Drive, 1, -8, .9f, -2, 7.6f, 1.04f, 0),
                ("drive kötü", Vurus.Drive, 1, -8, .9f, -2, 6.2f, .82f, .5f),
                ("sert dip", Vurus.Sert, 1, -8, 1f, -2, 7.8f, 1, 0),
                ("sert dip 1.15", Vurus.Sert, 1, -8, 1f, -2, 7.8f, 1.15f, 0),
                ("sert alçak z.45", Vurus.Sert, 1, -8, .45f, -2, 7.8f, 1, 0),
                ("globo dip", Vurus.Globo, 1, -8, .9f, -2, 8.3f, 1, 0),
                ("globo cam önü", Vurus.Globo, 1, -9.3f, 1.1f, -2, 8.3f, 1, 0),
                ("chiquita dip", Vurus.Chiquita, 1, -8, .9f, 0, 3f, 1, 0),
                ("volea file", Vurus.Volea, 1, -2.7f, 1.1f, -2, 7.4f, 1, 0),
                ("volea sert 1.27", Vurus.Volea, 1, -2.7f, 1.1f, -2, 8.4f, 1.27f, 0),
                ("volea alçak z.6", Vurus.Volea, 1, -2.7f, .6f, -2, 7.4f, 1, 0),
                ("blok file", Vurus.Blok, 1, -2.7f, 1f, 0, 3.2f, 1, 0),
                ("dejada file", Vurus.Dejada, 1, -2.7f, 1.1f, -1, 1.6f, 1, 0),
                ("bandeja", Vurus.Bandeja, 1, -6f, 2.3f, -2, 8.2f, 1, 0),
                ("víbora", Vurus.Vibora, 1, -6f, 2.3f, -3.6f, 7.6f, 1, 0),
                ("víbora sola", Vurus.Vibora, -1, -6f, 2.3f, 3.6f, 7.6f, 1, 0),
                ("remate file", Vurus.Remate, 0, -3, 2.6f, 0, 5.2f, 1, 0),
                ("remate 1.15 derin", Vurus.Remate, 0, -3, 2.8f, 0, 6.5f, 1.15f, 0),
                ("remate servis ç.", Vurus.Remate, 0, -6.5f, 2.6f, 0, 5.2f, 1, 0),
                ("bajada cam", Vurus.Bajada, 1, -8.5f, 1.8f, -2, 7f, 1, 0),
            };
            int h = 0; var u = new Dictionary<string, Ucus>();
            foreach (var s in satir)
            {
                var a = Uc(s.v, s.x0, s.y0, s.z0, s.tx, s.ty, s.guc, s.pay); u[s.ad] = a;
                Console.WriteLine("    " + s.ad.PadRight(20) + F(a.v0 * 3.6, "0").PadLeft(4) + F(a.aci, "0").PadLeft(6) + F(a.w, "0").PadLeft(5) + " " + F(a.tepe).PadLeft(5) + " " + F(a.filePay).PadLeft(5) + " " + F(a.t1).PadLeft(5)
                    + "  " + F(Math.Abs(a.y1)).PadLeft(5) + "  " + F(a.x1 - s.tx, "+0.0;-0.0") + "," + F(Math.Abs(a.y1) - s.ty, "+0.0;-0.0")
                    + "   " + F(a.v1 * 3.6, "0").PadLeft(4) + "/" + F(a.tepe2)
                    + "   " + (a.camZ < 0 ? "  —" : a.duvar + " " + F(a.camZ) + " " + F(a.camVin * 3.6, "0") + "→" + F(a.camVout * 3.6, "0") + " " + F(a.tepe3)) + (a.disari ? " DIŞARI" : "") + (a.fileTakildi ? " FİLE" : ""));
            }
            // İddia (bu tur, víbora yan dönüşü): çözücü yan dönüşün Magnus sapmasını hesaba katar, víbora hedefe ±0,6 m düşer.
            h += T.Dogru(Math.Abs(u["víbora"].x1 - -3.6f) < .6f && Math.Abs(u["víbora sola"].x1 - 3.6f) < .6f, "víbora yan dönüşü hedeften saptırıyor: " + F(u["víbora"].x1) + " / " + F(u["víbora sola"].x1));
            // Vuruşların ayırt edilebilirliği (uçuş süresi ve hız sırası; FizikTest hız bandını kilitler).
            h += T.Dogru(u["sert dip"].t1 < u["drive dip"].t1 && u["drive dip"].t1 < u["globo dip"].t1, "uçuş süresi sırası sert < drive < lob değil");

            // Por tres / por cuatro taraması: hangi smaç sekip duvarın üstünden çıkar? (Kural: sekip arka duvarı (4 m) ya da yan duvarı aşan top vuranın.)
            string px = "    x3 taraması (temas y; z 2,7; hedef derinlik × güç → dışarı mı, arka duvarda z):";
            int x3 = 0, x3n = 0;
            foreach (float y0 in new[] { -1.5f, -3f, -4.5f, -6f })
                foreach (float ty in new[] { 4.5f, 6f })
                    foreach (float g in new[] { 1f, 1.15f })
                    {
                        var a = Uc(Vurus.Remate, 0, y0, 2.7f, 0, ty, g); x3n++; if (a.disari) x3++;
                        px += " " + F(y0, "0.0") + "/" + F(ty, "0.0") + "×" + F(g) + (a.disari ? ":OUT" : ":" + F(a.camZ, "0.0"));
                    }
            Console.WriteLine(px);
            Console.WriteLine("    x3 oranı tarama: " + x3 + "/" + x3n);
            var x4 = Uc(Vurus.Remate, 1, -2.5f, 2.8f, 3.8f, 4.5f, 1.15f);
            Console.WriteLine("    x4 denemesi (yan köşeye smaç, temas 2,8 m, ×1,15): ilk sekme " + F(x4.x1) + "," + F(x4.y1) + " duvar " + x4.duvar + " z " + F(x4.camZ) + (x4.disari ? " DIŞARI" : ""));
            return h;
        }

        // ---------------------------------------------------------------- 2) Hareket
        static Mac Bos() { var m = new Mac(new MacAyar { tohum = 7, ogretici = true }); return m; }
        static int Hareket()
        {
            int h = 0;
            // İvme profili: dururken 4 m ileri (y 8 → 4), 2 m yana, sonra tam hızda ters yön.
            foreach (var (ad, x0, y0, x1, y1) in new[] { ("4 m ileri", 0f, 8f, 0f, 4f), ("2 m yana", -1f, 3f, 1f, 3f), ("1 m yana", 0f, 3f, 1f, 3f), ("6 m geri", 0f, 2f, 0f, 8f) })
            {
                var m = Bos(); var p = m.s[2]; p.x = x0; p.y = y0; p.vx = p.vy = 0; p.tx = x1; p.ty = y1;
                float t = 0, vmax = 0, t90 = -1, tVar = -1, asma = 0, D = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                for (int i = 0; i < 240 * 4; i++)
                {
                    m.Guncelle(Top.DT); m.OlaylariBosalt(); t += Top.DT; p.tx = x1; p.ty = y1;
                    float v = (float)Math.Sqrt(p.vx * p.vx + p.vy * p.vy); if (v > vmax) vmax = v;
                    if (t90 < 0 && v > .9f * p.hiz) t90 = t;
                    float yol = ((p.x - x0) * (x1 - x0) + (p.y - y0) * (y1 - y0)) / D; if (yol - D > asma) asma = yol - D;
                    if (tVar < 0 && Math.Abs(yol - D) < .05f && v < .3f) tVar = t;
                }
                Console.WriteLine("  [2] koşu " + ad + ": azami " + F(vmax) + " m/s, %90 hıza " + (t90 < 0 ? "—" : F(t90) + " sn") + ", varış (5 cm, <0,3 m/s) " + F(tVar) + " sn, aşma " + F(asma * 100, "0") + " cm, ort. hız " + F(D / Math.Max(.01f, tVar)) + " m/s");
            }
            {   // Ters dönüş: +x'e tam hızda giderken hedef −x'e.
                var m = Bos(); var p = m.s[2]; p.x = -3; p.y = 3; p.vx = p.hiz; p.vy = 0; p.tx = 4.5f; p.ty = 3;
                for (int i = 0; i < 24; i++) { m.Guncelle(Top.DT); m.OlaylariBosalt(); p.tx = 4.5f; }
                float t = 0, tSifir = -1, tTers = -1;
                for (int i = 0; i < 480; i++) { p.tx = -4.5f; m.Guncelle(Top.DT); m.OlaylariBosalt(); t += Top.DT; if (tSifir < 0 && p.vx <= 0) tSifir = t; if (tTers < 0 && p.vx < -.9f * p.hiz) tTers = t; }
                Console.WriteLine("  [2] ters dönüş (tam hız → ters tam hız): durma " + F(tSifir) + " sn, ters %90 " + F(tTers) + " sn (ivme 18 m/s² sabit)");
            }
            return h;
        }

        // ---------------------------------------------------------------- 3) File
        static int File()
        {
            int h = 0; var t = new Top();
            float hF = Kort.FileYuk(0);
            // Bant taraması: top file düzlemini merkezi zc yüksekliğinde geçecek biçimde yatay gelir. Sonuç: geçti mi, vy oranı.
            foreach (float v in new[] { 8f, 20f, 33f })
            {
                string s = "  [3] bant v " + F(v, "0") + " m/s (zc − h cm → geçti/vy oranı/vz):";
                for (int c = -7; c <= 4; c++)
                {
                    float zc = hF + c * .01f; t.Koy(0, -.5f, zc); t.vy = v; t.vz = 0;
                    // yerçekimi düşüşünü önceden telafi et: düzleme varışta merkez zc'de olsun
                    float tt = .5f / v; t.z = zc + .5f * Top.G * tt * tt; t.onZ = t.z;
                    Yuzey ilk = Yuzey.Yok; float vyOran = 1, vzS = 0;
                    for (int i = 0; i < 240 * 2 && !t.durdu; i++)
                    {
                        t.Adim();
                        for (int k = 0; k < t.temasN; k++)
                        {
                            if (ilk == Yuzey.Yok && (t.temas[k].yuzey == Yuzey.Bant || t.temas[k].yuzey == Yuzey.File)) { ilk = t.temas[k].yuzey; vyOran = t.vy / v; vzS = t.vz; }
                        }
                        if (t.temasN > 0 && t.temas[0].yuzey == Yuzey.Zemin) break;
                    }
                    s += " " + c + ":" + (t.y > 0 ? "G" : "D") + (ilk == Yuzey.Yok ? "-" : ilk == Yuzey.Bant ? "b" : "f") + F(vyOran, "0.00") + "/" + F(vzS, "0.0");
                }
                Console.WriteLine(s);
            }
            // İddia (bu tur): bant teması geometriktir. Üstten sıyıran top (merkez kablonun 2,5 cm üstü) hızının çoğunu korur ve geçer;
            // merkezi kablonun altında çarpan top geçmez (kendi yarısına düşer).
            {
                float v = 20; Func<float, (bool gecti, float oran)> at = (dz) =>
                {
                    float zc = hF + dz; t.Koy(0, -.5f, zc); t.vy = v; t.vz = 0; float tt = .5f / v; t.z = zc + .5f * Top.G * tt * tt; float or = 1; bool deg = false;
                    for (int i = 0; i < 240 * 2 && !t.durdu; i++) { t.Adim(); for (int k = 0; k < t.temasN; k++) { if (!deg && (t.temas[k].yuzey == Yuzey.Bant || t.temas[k].yuzey == Yuzey.File)) { deg = true; or = t.vy / v; } } if (t.temasN > 0 && t.temas[0].yuzey == Yuzey.Zemin) break; }
                    return (t.y > 0, or);
                };
                var ust = at(.025f); var alt = at(-.012f); var orta = at(0f);
                h += T.Dogru(ust.gecti && ust.oran > .75f, "kabloyu üstten sıyıran top hızını koruyup geçmiyor: geçti " + ust.gecti + " oran " + F(ust.oran));
                h += T.Dogru(!alt.gecti, "merkezi kablonun altında çarpan top karşıya geçiyor (oran " + F(alt.oran) + ")");
                Console.WriteLine("  [3] bant iddiaları: üst sıyırma geçti " + ust.gecti + " vy×" + F(ust.oran) + " · tam kablo geçti " + orta.gecti + " vy×" + F(orta.oran) + " · alt geçti " + alt.gecti);
            }
            // Tünelleme: 33 ve 45 m/s, file altı yükseklikler, düz ve çapraz; hiçbiri karşı yarıya düşmemeli.
            int tunel = 0, n = 0;
            foreach (float v in new[] { 33f, 45f })
                foreach (float vxo in new[] { 0f, .5f })
                    for (float z = .1f; z < hF - Top.R - .005f; z += .05f)
                    {
                        t.Koy(-2, -1.2f, z); t.vy = v; t.vx = v * vxo; t.vz = 0; n++; bool karsi = false;
                        for (int i = 0; i < 240 && !t.durdu; i++) { t.Adim(); if (t.temasN > 0 && t.temas[0].yuzey == Yuzey.Zemin) { karsi = t.y > 0; break; } }
                        if (karsi) tunel++;
                    }
            Console.WriteLine("  [3] tünelleme: " + tunel + "/" + n + " file altı atış karşıya geçti");
            h += T.Dogru(tunel == 0, "file tünelleme: " + tunel);
            return h;
        }

        // ---------------------------------------------------------------- 4) Top fiziği (duvar)
        static int Fizik()
        {
            var t = new Top();
            string s = "  [4] arka cam dik (vy in → out, oran):";
            foreach (float v in new[] { 5f, 10f, 15f, 20f, 25f, 30f }) { t.Koy(0, 9.3f, 1.5f); t.vy = v; t.vz = 0; float vin = 0; for (int i = 0; i < 240; i++) { vin = t.vy; t.Adim(); if (t.temasN > 0) break; } s += " " + F(vin, "0.0") + "→" + F(-t.vy, "0.0") + " (" + F(-t.vy / vin) + ")"; }
            Console.WriteLine(s);
            s = "  [4] tel dik (vy in → |v| out, 5 tohum):";
            for (uint k = 0; k < 5; k++) { t.Koy(0, 9.3f, 3.5f); t.tohum = 1000 + k * 77; t.vy = 15; t.vz = 0; for (int i = 0; i < 240; i++) { t.Adim(); if (t.temasN > 0) break; } s += " " + F(t.Hiz(), "0.0") + "@" + F(Math.Atan2(t.vx, -t.vy) * 57.3, "0") + "°"; }
            Console.WriteLine(s);
            // 45° cam: topspin / kesik / yan dönüş çıkış açısı
            s = "  [4] yan cam 45° geliş (15 m/s) çıkış açısı / hız, dönüş:";
            foreach (var (ad, wz) in new[] { ("yok", 0f), ("yan +170", 170f), ("yan −170", -170f) })
            { t.Koy(4f, 7f, 1.2f); t.vx = 10.6f; t.vy = 10.6f; t.vz = 0; t.wz = wz; for (int i = 0; i < 240; i++) { t.Adim(); if (t.temasN > 0) break; } s += " " + ad + ": " + F(Math.Atan2(t.vy, -t.vx) * 57.3, "0") + "° " + F(t.Hiz(), "0.0"); }
            Console.WriteLine(s);
            // Köşe: arka + yan cama aynı anda gelen top
            t.Koy(4.2f, 9.2f, 1.2f); t.vx = 10; t.vy = 10; t.vz = 1; int tem = 0; string sira = "";
            for (int i = 0; i < 120; i++) { t.Adim(); for (int k = 0; k < t.temasN; k++) { tem++; sira += t.temas[k].yuzey + " "; } }
            Console.WriteLine("  [4] köşe (10,10 m/s): temaslar " + sira + "→ v (" + F(t.vx, "0.0") + "," + F(t.vy, "0.0") + ") konum (" + F(t.x) + "," + F(t.y) + ")");
            // Ağır çekim: görünen yerçekimi = g·k² (k pencere tabanı)
            Console.WriteLine("  [4] ağır çekim tabanı Yardımlı/Yarı/Pro " + Mac.PENCERE_KOLAY + "/" + Mac.PENCERE_YARI + "/" + Mac.PENCERE_USTA + " → görünen g %" + F(100 * Mac.PENCERE_KOLAY * Mac.PENCERE_KOLAY, "0") + "/%" + F(100 * Mac.PENCERE_YARI * Mac.PENCERE_YARI, "0") + "/%" + F(100 * Mac.PENCERE_USTA * Mac.PENCERE_USTA, "0"));
            return 0;
        }

        // ---------------------------------------------------------------- Maç ölçümleri (2 ve 3'ün maç tarafı, 4'ün servis topu)
        struct Dag { public List<float> d, z, yan, ileri; }
        static Dag Yeni() { return new Dag { d = new List<float>(), z = new List<float>(), yan = new List<float>(), ileri = new List<float>() }; }
        static float Yuzde(List<float> l, float q) { if (l.Count == 0) return float.NaN; var a = l.ToArray(); Array.Sort(a); return a[Math.Min(a.Length - 1, (int)(q * a.Length))]; }
        static float Oran(List<float> l, Func<float, bool> f) { int n = 0; foreach (var v in l) if (f(v)) n++; return l.Count == 0 ? 0 : 100f * n / l.Count; }

        static int Maclar()
        {
            int h = 0;
            foreach (var (ad, insanBot, yardim) in new[] { ("YZ maçı", true, Yardim.Yardimli), ("akıllı oyuncu Pro", false, Yardim.Pro), ("akıllı oyuncu Yardımlı", false, Yardim.Yardimli) })
            {
                var grup = new Dictionary<string, Dag> { { "baş üstü", Yeni() }, { "vole", Yeni() }, { "yer", Yeni() }, { "oyuncu", Yeni() }, { "YZ", Yeni() } };
                var turZ = new Dictionary<Vurus, List<float>>();
                int sayi = 0, fileSayi = 0, fileOy = 0, fileYz = 0, bant = 0, fileEv = 0, let = 0, vurus = 0; float servisUzak = 0, servisUzakOy = 0; int servisN = 0, servisOyN = 0, x3 = 0, x4 = 0, disari = 0, isin = 0; float isinMax = 0;
                for (int mn = 0; mn < 8; mn++)
                {
                    var m = new Mac(new MacAyar { tohum = 9100u + (uint)mn, insanBot = insanBot, yardim = yardim, ilkServis = mn % 2 });
                    uint rs = 77u + (uint)mn * 31u | 1u; Func<float> r = () => { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; };
                    int sonVuran = -1;
                    for (int kare = 0; kare < 60 * 60 * 30 && m.faz != Faz.Bitti; kare++)
                    {
                        if (!insanBot)
                        {
                            if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0)
                            {   // servis anında topun sporcuya uzaklığı (KaydirServis öncesi)
                                float d0 = (float)Math.Sqrt((m.top.x - m.s[0].x) * (m.top.x - m.s[0].x) + (m.top.y - m.s[0].y) * (m.top.y - m.s[0].y));
                                if (m.KaydirServis((r() - .5f) * 120, -160, 1f)) { servisUzakOy = Math.Max(servisUzakOy, d0); servisOyN++; }
                            }
                            bool uz;
                            if (m.faz == Faz.Ralli && m.Erisim(m.s[0], out uz) && (m.alan != 0 || m.saat >= m.planT - .03f)) m.Kaydir(BotMac.Akilli(m, r));
                        }
                        float[] ox = new float[4], oy = new float[4]; for (int i = 0; i < 4; i++) { ox[i] = m.s[i].x; oy[i] = m.s[i].y; }
                        m.Guncelle(1f / 60f);
                        for (int i = 0; i < 4; i++) { float sp = (float)Math.Sqrt((m.s[i].x - ox[i]) * (m.s[i].x - ox[i]) + (m.s[i].y - oy[i]) * (m.s[i].y - oy[i])) * 60f; if (sp > 12f) isin++; if (sp > isinMax) isinMax = sp; }
                        for (int i = 0; i < m.olguN; i++)
                        {
                            var e = m.olgu[i];
                            if (e.tur == Ev.Vurus)
                            {
                                var a = m.s[e.kim]; sonVuran = e.kim;
                                float sag = a.taraf == 0 ? 1 : -1, dx = e.x - a.x, dy = e.y - a.y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                                if (e.vurus == Vurus.Servis) { if (a.insan && !insanBot) { } else { servisUzak = Math.Max(servisUzak, d); servisN++; } continue; }
                                vurus++;
                                string g = e.vurus == Vurus.Remate || e.vurus == Vurus.Bandeja || e.vurus == Vurus.Vibora || e.vurus == Vurus.Bajada ? "baş üstü" : e.vurus == Vurus.Volea || e.vurus == Vurus.Blok || e.vurus == Vurus.Dejada ? "vole" : "yer";
                                foreach (var gg in new[] { g, a.insan && !insanBot ? "oyuncu" : "YZ" }) { var D = grup[gg]; D.d.Add(d); D.z.Add(e.z); D.yan.Add(dx * sag); D.ileri.Add(dy * sag); }
                                if (!turZ.ContainsKey(e.vurus)) turZ[e.vurus] = new List<float>(); turZ[e.vurus].Add(e.z);
                            }
                            else if (e.tur == Ev.Bant) bant++;
                            else if (e.tur == Ev.File) fileEv++;
                            else if (e.tur == Ev.Let) let++;
                            else if (e.tur == Ev.Sayi)
                            {
                                sayi++;
                                if (e.neden == Neden.File) { fileSayi++; if (sonVuran == 0 && !insanBot) fileOy++; else fileYz++; }
                                if (e.neden == Neden.DisariCikti) { disari++; if (Math.Abs(e.y) > Kort.YARI_BOY - .05f) x3++; else x4++; }
                            }
                        }
                        m.OlaylariBosalt();
                    }
                }
                Console.WriteLine("  [M] " + ad + ": sayı " + sayi + ", vuruş " + vurus + ", file ile biten %" + F(100f * fileSayi / Math.Max(1, sayi), "0.0") + " (oyuncu " + fileOy + ", YZ " + fileYz + "), bant teması " + bant + ", file gövdesi " + fileEv + ", let " + let
                    + ", sekip dışarı %" + F(100f * disari / Math.Max(1, sayi), "0.0") + " (x3 " + x3 + ", x4 " + x4 + ")");
                Console.WriteLine("      sporcu ışınlanması (kare hızı > 12 m/s): " + isin + " kez, en hızlı kare " + F(isinMax, "0.0") + " m/s");
                h += T.Dogru(isin == 0, ad + ": sporcu ışınlanıyor (" + isin + " kare, " + F(isinMax, "0") + " m/s)");
                Console.WriteLine("      servis topu–sporcu uzaklığı en çok: YZ " + F(servisUzak) + " m (" + servisN + "), oyuncu " + (servisOyN > 0 ? F(servisUzakOy) + " m (" + servisOyN + ")" : "—"));
                foreach (var kv in grup)
                {
                    var D = kv.Value; if (D.d.Count == 0) continue;
                    Console.WriteLine("      temas " + kv.Key.PadRight(8) + " n " + D.d.Count + " · yatay uzaklık med " + F(Yuzde(D.d, .5f)) + " p90 " + F(Yuzde(D.d, .9f)) + " >1,0 m %" + F(Oran(D.d, v => v > 1f), "0") + " >1,3 m %" + F(Oran(D.d, v => v > 1.3f), "0")
                        + " · yan med " + F(Yuzde(D.yan, .5f)) + " ileri med " + F(Yuzde(D.ileri, .5f)) + " · z p10/med/p90 " + F(Yuzde(D.z, .1f)) + "/" + F(Yuzde(D.z, .5f)) + "/" + F(Yuzde(D.z, .9f)));
                }
                string tz = "      tür z med:"; foreach (var kv in turZ) tz += " " + kv.Key + " " + F(Yuzde(kv.Value, .5f)) + " (" + kv.Value.Count + ")"; Console.WriteLine(tz);
                if (!insanBot) h += T.Dogru(servisUzakOy < .8f, ad + ": oyuncu servisi topu gövdesinden uzakta atıyor: " + F(servisUzakOy) + " m");
            }
            return h;
        }
    }
}
