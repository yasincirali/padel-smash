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
            h += KlipTablo();
            h += Vuruslar(); h += PorTres(); h += HizDerinlik(); h += Hareket(); h += File(); h += Fizik(); h += Maclar();
            return h;
        }

        // ---------------------------------------------------------------- 0) Klip temas tablosu (2026-12-12, B1/B2)
        // Core'daki KlipTemas.T, tool/karakter/raket_temas.py'nin ürettiği Resources/karakter/oyuncak_temas.json ile aynı olmalı
        // (klip değişip betik koşulunca tablo elle güncellenir; unutulursa burada kırılır).
        static int KlipTablo()
        {
            int h = 0; string yol = System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../unity/PadelSmash/Assets/PadelSmash/Resources/karakter/oyuncak_temas.json");
            if (!System.IO.File.Exists(yol)) yol = "unity/PadelSmash/Assets/PadelSmash/Resources/karakter/oyuncak_temas.json";
            using (var d = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(yol)))
            {
                var k = d.RootElement.GetProperty("klipler"); string s = "  [0] klip raket teması (ekran m; z / yan / ileri):";
                foreach (var c in KlipTemas.T)
                {
                    System.Text.Json.JsonElement e; bool var_ = k.TryGetProperty(c.ad, out e);
                    bool ayni = var_ && Math.Abs(e.GetProperty("z").GetSingle() - c.z) < .002f && Math.Abs(e.GetProperty("yan").GetSingle() - c.yan) < .002f && Math.Abs(e.GetProperty("ileri").GetSingle() - c.ileri) < .002f;
                    h += T.Dogru(ayni, "KlipTemas." + c.ad + " oyuncak_temas.json ile aynı değil (raket_temas.py yeniden koşuldu mu?)");
                    s += " " + c.ad + " " + F(c.z) + "/" + F(c.yan, "+0.00;-0.00") + "/" + F(c.ileri);
                }
                Console.WriteLine(s);
            }
            return h;
        }

        // Görünümün 2026-12-12 öncesi klip seçimi (SporcuView.VurusKlibi, sabit klip, harman ve kök kaydırması yok): "önce" ölçümü.
        static int EskiKlip(Vurus v, bool ters, bool duvar)
        {
            string a;
            switch (v)
            {
                case Vurus.Servis: a = "p_servis"; break;
                case Vurus.Drive: case Vurus.Sert: a = duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "bh_drive" : "drive"; break;
                case Vurus.Globo: a = duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "p_globo_bh" : "p_globo"; break;
                case Vurus.Chiquita: a = ters ? "p_chiquita_bh" : "p_chiquita"; break;
                case Vurus.Volea: case Vurus.Blok: a = ters ? "p_volea_bh" : "p_volea"; break;
                case Vurus.Dejada: a = ters ? "p_dejada_bh" : "p_dejada"; break;
                case Vurus.Bandeja: a = ters ? "p_alto_bh" : "p_bandeja"; break;
                case Vurus.Vibora: a = ters ? "p_alto_bh" : "p_vibora"; break;
                case Vurus.Remate: a = ters ? "p_alto_bh" : "p_remate"; break;
                default: a = ters ? "p_alto_bh" : "p_bajada"; break;
            }
            for (int i = 0; i < KlipTemas.T.Length; i++) if (KlipTemas.T[i].ad == a) return i;
            return 0;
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
            // Kilit (2026-12-12, B7): chiquita file önündekinin ayağına; sekme tepesi ≤ 0,6 m (önce 1,18), fileyi geçer.
            h += T.Dogru(u["chiquita dip"].tepe2 <= .6f && !u["chiquita dip"].fileTakildi && u["chiquita dip"].filePay > .05f, "chiquita yüksek sekiyor: " + F(u["chiquita dip"].tepe2) + " m");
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

        // ---------------------------------------------------------------- 1b) Por tres (2026-12-12, B4)
        // Gerçek akış: öğretici beslemesiyle (Mac.Besle, normal çözücü + gerçek fizik) oyuncuya file önünde lob gelir; "iyi oyuncu"
        // planlanan temasta (halka oturunca) hızlı smaç kaydırır (hız 1,9–2,8 px/ms, %75 tam orta, kalan halka içi). Sayılan: file önü
        // (fileye < 3,5 m) ve yüksek (z > 2,3) temaslı smaçlar; kaçında top sekip arka duvarı (4 m) aştı ve Odul.PorTres geldi.
        // Hedef: iyi oyuncu 4–6 smaçta bir (%15–28). YZ maçının x3 sayısı [M] satırında (nadir kalmalı).
        public static float porTresOran = float.NaN;
        static int PorTres()
        {
            int h = 0, n = 0, x3 = 0, odul = 0, uzak = 0, uzakX3 = 0; uint rs = 4242u; Func<float> r = () => { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; };
            var hizX3 = new int[5]; var hizN = new int[5];
            for (int k = 0; k < 240; k++)
            {
                var m = new Mac(new MacAyar { tohum = 300u + (uint)k, yardim = Yardim.YariYardimli, ogretici = true });
                for (int j = 0; j < 30; j++) { m.Guncelle(1f / 60f); m.OlaylariBosalt(); }
                float ox = (r() - .5f) * 4f, oy = -(1.6f + r() * 3.4f), tx = ox + (r() - .5f) * 1f, ty = oy - .3f - r() * 1.2f;
                if (!m.Besle(ox, oy, (r() - .5f) * 3f, 8.6f, 1.0f, Vurus.Globo, tx, ty, .9f + r() * .2f)) continue;
                float hiz = 1.9f + r() * .9f; bool vurdu = false, nitelik = false; int hb = Math.Min(4, (int)((hiz - 1.9f) / .18f));
                for (int j = 0; j < 60 * 6 && m.faz == Faz.Ralli; j++)
                {
                    m.Guncelle(1f / 60f);
                    for (int i = 0; i < m.olguN; i++)
                    {
                        var e = m.olgu[i];
                        if (e.tur == Ev.Sayi && vurdu && nitelik) { if (e.neden == Neden.DisariCikti && Math.Abs(e.y) > Kort.YARI_BOY - .05f) { x3++; hizX3[hb]++; } if (e.odul == Odul.PorTres) odul++; }
                        if (e.tur == Ev.Sayi && vurdu && !nitelik && e.neden == Neden.DisariCikti && Math.Abs(e.y) > Kort.YARI_BOY - .05f) uzakX3++;
                    }
                    m.OlaylariBosalt();
                    if (!vurdu && m.InsanAlici && m.saat >= m.planT - .01f)
                    {
                        float dist = r() < .75f ? r() * 15 : 15 + r() * 28;
                        float yf = Math.Abs(m.top.y), z = m.top.z;
                        vurdu = m.Kaydir(new Kaydirma { dx = (r() - .5f) * 80, dy = -160, speed = hiz, dist = dist, R = 46 });
                        if (vurdu && m.s[0].vurus == Vurus.Remate) { if (yf < 3.5f && z > 2.3f) { nitelik = true; n++; hizN[hb]++; } else uzak++; }
                    }
                }
            }
            porTresOran = n > 0 ? (float)x3 / n : 0;
            string hs = ""; for (int b = 0; b < 5; b++) hs += " " + F(1.9 + b * .18, "0.0") + "+:" + hizX3[b] + "/" + hizN[b];
            Console.WriteLine("  [1b] por tres: file önü yüksek hızlı smaç " + n + " → sekip arka duvarı aştı " + x3 + " (%" + F(100f * porTresOran, "0.0") + "), Odul.PorTres " + odul + " · hız (px/ms) dilimleri x3/n:" + hs + " · file önü dışı smaç " + uzak + " → x3 " + uzakX3);
            // Kilit (2026-12-12, B4): önce 0/107 (%0); POR_TRES_HIZ 2,3 / POR_TRES_DERIN 1,6 ile ~%21 (5 smaçta bir). Bant %12–32:
            // altı "imza an hiç gelmiyor", üstü "her smaç x3, ödül ucuzladı". Ödül olayı x3 ile birebir; yavaş dilim (1,9+) nadir.
            if (porTresOran < .12f || porTresOran > .32f) { Console.WriteLine("HATA dinamik: por tres oranı %" + F(100f * porTresOran, "0.0") + " (bant %12–32)"); h++; }
            if (odul != x3) { Console.WriteLine("HATA dinamik: Odul.PorTres " + odul + " ≠ x3 " + x3); h++; }
            if (hizX3[0] > 2) { Console.WriteLine("HATA dinamik: yavaş smaç (1,9+) x3 " + hizX3[0]); h++; }
            return h;
        }

        // ---------------------------------------------------------------- 1c) Kaydırma hızı → derinlik (2026-12-12, B5)
        // Aynı yerden aynı jest, bant içinde farklı hız: KaydirmaPlani'nın hedefi (isabet etkisiz, plan) çözücüyle uçurulur, ilk
        // sekmenin fileye uzaklığı yazılır. Önce (B5 öncesi) bandın her hızı aynı hedefe gidiyordu (ör. drive 7,6 m), yalnız güç oynuyordu.
        static int HizDerinlik()
        {
            int h = 0;
            var satir = new (string ad, float y0, float z0, int sek, float dy, float[] hiz)[]
            {
                ("globo (yavaş)", -8f, .9f, 1, -160, new[] { .35f, .55f, .74f }),
                ("drive (orta)", -8f, .9f, 1, -160, new[] { .8f, 1.2f, 1.65f }),
                ("sert (hızlı)", -8f, 1f, 1, -160, new[] { 1.8f, 2.2f, 2.7f }),
                ("chiquita (aşağı)", -8f, .9f, 1, 160, new[] { .8f, 1.2f, 1.65f }),
                ("volea (orta)", -3f, 1.1f, 0, -160, new[] { .8f, 1.2f, 1.65f }),
                ("bandeja (orta)", -6f, 2.3f, 1, -160, new[] { .8f, 1.2f, 1.65f }),
                ("remate dip (hızlı)", -6.5f, 2.6f, 1, -160, new[] { 1.8f, 2.2f, 2.7f }),
            };
            Console.WriteLine("  [1c] kaydırma hızı → ilk sekme (fileye m; plan hedefi parantezde) · Pro | Yarı | Yardımlı");
            foreach (var sa in satir)
            {
                string l = "    " + sa.ad.PadRight(19);
                for (int y = 2; y >= 0; y--)
                {
                    float onceki = -1, ilk = 0, son = 0; bool artan = true;
                    foreach (float sp in sa.hiz)
                    {
                        var m = new Mac(new MacAyar { tohum = 11, yardim = (Yardim)y, ogretici = true });
                        m.top.Koy(.5f, sa.y0, sa.z0); m.kural.sek = sa.sek; m.kural.duvarSonrasi = false;
                        var p = m.KaydirmaPlani(new Kaydirma { dx = 0, dy = sa.dy, speed = sp, dist = 0, R = 46 });
                        var a = Uc(p.tur, .5f, sa.y0, sa.z0, p.tx, p.ty, p.guc);
                        float d = Math.Abs(a.y1);
                        if (y == 2) l += " " + F(sp, "0.00") + "→" + F(d, "0.0") + "(" + F(p.ty, "0.0") + ")";
                        if (onceki >= 0 && d < onceki - .05f) artan = false;
                        if (onceki < 0) ilk = d; son = d; onceki = d;
                    }
                    if (y < 2) l += " | " + F(son - ilk, "+0.0;-0.0");
                    else l += " fark " + F(son - ilk, "+0.0;-0.0");
                    // Kilit: bant içinde yavaştan hızlıya derinlik azalmaz; Pro'da yay en az 0,5 m (kısa vuruşta 0,3 m).
                    if (!artan) { Console.WriteLine("HATA dinamik: " + sa.ad + " kademe " + y + " hızla derinlik azalıyor"); h++; }
                    if (y == 2 && son - ilk < (sa.ad.StartsWith("chiquita") ? .3f : .5f)) { Console.WriteLine("HATA dinamik: " + sa.ad + " hız derinliği seçmiyor (" + F(son - ilk) + " m)"); h++; }
                }
                Console.WriteLine(l);
            }
            return h;
        }

        // ---------------------------------------------------------------- 2) Hareket
        static Mac Bos() { var m = new Mac(new MacAyar { tohum = 7, ogretici = true }); return m; }
        static int Hareket()
        {
            int h = 0;
            // İvme profili: dururken 4 m ileri (y 8 → 4), 2 m yana, sonra tam hızda ters yön.
            float t90Ileri = 0, t90Split = 0, asmaEn = 0;
            foreach (var (ad, x0, y0, x1, y1, sp) in new[] { ("4 m ileri", 0f, 8f, 0f, 4f, 0f), ("4 m ileri split", 0f, 8f, 0f, 4f, 1f), ("2 m yana", -1f, 3f, 1f, 3f, 0f), ("1 m yana", 0f, 3f, 1f, 3f, 0f), ("6 m geri", 0f, 2f, 0f, 8f, 0f) })
            {
                var m = Bos(); var p = m.s[2]; p.x = x0; p.y = y0; p.vx = p.vy = 0; p.tx = x1; p.ty = y1; p.split = sp;
                float t = 0, vmax = 0, t90 = -1, tVar = -1, asma = 0, D = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                for (int i = 0; i < 240 * 4; i++)
                {
                    m.Guncelle(Top.DT); m.OlaylariBosalt(); t += Top.DT; p.tx = x1; p.ty = y1;
                    float v = (float)Math.Sqrt(p.vx * p.vx + p.vy * p.vy); if (v > vmax) vmax = v;
                    if (t90 < 0 && v > .9f * p.hiz) t90 = t;
                    float yol = ((p.x - x0) * (x1 - x0) + (p.y - y0) * (y1 - y0)) / D; if (yol - D > asma) asma = yol - D;
                    if (tVar < 0 && Math.Abs(yol - D) < .05f && v < .3f) tVar = t;
                }
 if (ad == "4 m ileri") t90Ileri = t90; if (ad == "4 m ileri split") t90Split = t90; asmaEn = Math.Max(asmaEn, asma);
                Console.WriteLine("  [2] koşu " + ad + ": azami " + F(vmax) + " m/s, %90 hıza " + (t90 < 0 ? "—" : F(t90) + " sn") + ", varış (5 cm, <0,3 m/s) " + F(tVar) + " sn, aşma " + F(asma * 100, "0") + " cm, ort. hız " + F(D / Math.Max(.01f, tVar)) + " m/s");
            }
            {   // Ters dönüş: +x'e tam hızda giderken hedef −x'e.
                var m = Bos(); var p = m.s[2]; p.x = -3; p.y = 3; p.vx = Mac.YonHiz(p, 1, 0); p.vy = 0; p.tx = 4.5f; p.ty = 3;
                for (int i = 0; i < 24; i++) { m.Guncelle(Top.DT); m.OlaylariBosalt(); p.tx = 4.5f; }
                float t = 0, tSifir = -1, tTers = -1;
                float vYan = Mac.YonHiz(p, -1, 0);   // 2026-12-19 tur-4a: yan koşunun azami hızı ileri koşununkinden düşük (Mac.YAN_K)
                for (int i = 0; i < 480; i++) { p.tx = -4.5f; m.Guncelle(Top.DT); m.OlaylariBosalt(); t += Top.DT; if (tSifir < 0 && p.vx <= 0) tSifir = t; if (tTers < 0 && p.vx < -.9f * vYan) tTers = t; }
                Console.WriteLine("  [2] ters dönüş (tam hız → ters tam hız): durma " + F(tSifir) + " sn, ters %90 " + F(tTers) + " sn (ivme " + Mac.IVME + " fren " + Mac.FREN + " m/s²)");
                // İddia (2026-12-12, B3): gerçekçi ivme. Önce: %90 hıza 0,24 sn, ters %90 0,51 sn (18 m/s² her yönde). Sonra: kalkış
                // 0,4 sn'den uzun, ters dönüş 0,65 sn'den uzun, aşma yok; split step ilk adımı hızlandırır.
                h += T.Dogru(t90Ileri > .4f && tTers > .65f && asmaEn < .03f, "koşu ivmesi gerçekçi değil: %90 hıza " + F(t90Ileri) + " sn, ters " + F(tTers) + " sn, aşma " + F(asmaEn * 100, "0") + " cm");
                h += T.Dogru(t90Split > 0 && t90Split < t90Ileri - .03f, "split step ilk adımı hızlandırmıyor: " + F(t90Split) + " / " + F(t90Ileri));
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

        static float Ort(List<float> l) { double t = 0; foreach (var v in l) t += v; return l.Count == 0 ? float.NaN : (float)(t / l.Count); }
        // Ekrandaki raket kafası (gövde + klip ofseti, taraf 1 ters yöne bakar) ile topun vuruş anındaki yeri arasındaki uzaklık.
        // kaydir: görünümün kök kaydırması uygulanmış hâli (SporcuView, aynı sınırlar).
        static float RaketFark(Sporcu a, Olgu e, float kz, float yan, float ileri, bool kaydir)
        {
            float sag = a.taraf == 0 ? 1 : -1, dx = e.x - (a.x + sag * yan), dy = e.y - (a.y + sag * ileri), dz = e.z - kz;
            if (kaydir)
            {
                float d = (float)Math.Sqrt(dx * dx + dy * dy), k = d > KlipTemas.KAYMA_AZAMI ? (d - KlipTemas.KAYMA_AZAMI) / d : 0; dx *= k; dy *= k;
                if (dz > 0 && KlipTemas.SicrarMi(e.vurus, e.z)) dz = Math.Max(0, dz - KlipTemas.SICRA_AZAMI);
            }
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        static float[] otx = new float[4], oty = new float[4];
        static float Hyp2(float a, float b) { return (float)Math.Sqrt(a * a + b * b); }

        static int Maclar()
        {
            int h = 0;
            foreach (var (ad, insanBot, yardim) in new[] { ("YZ maçı", true, Yardim.Yardimli), ("akıllı oyuncu Pro", false, Yardim.Pro), ("akıllı oyuncu Yardımlı", false, Yardim.Yardimli) })
            {
                var grup = new Dictionary<string, Dag> { { "baş üstü", Yeni() }, { "vole", Yeni() }, { "yer", Yeni() }, { "oyuncu", Yeni() }, { "YZ", Yeni() } };
                var turZ = new Dictionary<Vurus, List<float>>();
                var rkOnce = new List<float>(); var rkHam = new List<float>(); var rkSon = new List<float>(); var rkSonOy = new List<float>(); var rkSonYz = new List<float>(); var rkZ = new List<float>();
                int planYet = 0, planVurdu = 0, planYetme = 0, planYetmeVurdu = 0;
                int sayi = 0, fileSayi = 0, fileOy = 0, fileYz = 0, bant = 0, fileEv = 0, let = 0, vurus = 0; float servisUzak = 0, servisUzakOy = 0; int servisN = 0, servisOyN = 0, x3 = 0, x4 = 0, disari = 0, isin = 0; float isinMax = 0;
                for (int mn = 0; mn < 8; mn++)
                {
                    var m = new Mac(new MacAyar { tohum = 9100u + (uint)mn, insanBot = insanBot, yardim = yardim, ilkServis = mn % 2 });
                    uint rs = 77u + (uint)mn * 31u | 1u; Func<float> r = () => { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; };
                    int sonVuran = -1, planNo0 = m.planNo, pAlan = -1; bool pYet = false, pAcik = false;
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
                        float[] ox = new float[4], oy = new float[4]; for (int i = 0; i < 4; i++) { ox[i] = m.s[i].x; oy[i] = m.s[i].y; otx[i] = m.s[i].tx; oty[i] = m.s[i].ty; } float oPlanT = m.planT, oSaat = m.saat, oBaski = m.planBaski; int oAlan = m.alan;
                        m.Guncelle(1f / 60f);
                        // Plan sonucu (2026-12-12, B3): "yetişir" denen planın alıcısı topa gerçekten vurdu mu (ivme gerçekçileşince
                        // planlayıcı yetişemeyeceği topa koşmaya başlamamalı). Olaylardan önce: bu karede vuruş olduysa eski plan kapanır.
                        for (int i = 0; i < m.olguN; i++)
                        {
                            var e = m.olgu[i];
                            if (pAcik && e.tur == Ev.Vurus && e.vurus != Vurus.Servis) { pAcik = false; if (pYet) { planYet++; if (e.kim == pAlan) planVurdu++; } else { planYetme++; if (e.kim == pAlan) planYetmeVurdu++; } }
                            else if (pAcik && e.tur == Ev.Sayi) { pAcik = false; if (pYet) planYet++; else planYetme++; }
                        }
                        if (m.planNo != planNo0) { planNo0 = m.planNo; if (m.alan >= 0 && m.faz == Faz.Ralli) { pAcik = true; pAlan = m.alan; pYet = m.planYetisir; } }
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
                                // Raket–top (2026-12-12, B1): ekrandaki raket kafasının temas karesindeki yeri (KlipTemas tablosu) ile topun
                                // Core vuruş anındaki yeri. Önce: eski sabit klip, kaydırmasız. Sonra: yüksekliğe göre seçilen/harmanlanan klip,
                                // ham fark ve görünümün kök kaydırmasından (yatay ≤ KAYMA_AZAMI, baş üstünde yukarı ≤ SICRA_AZAMI) sonra kalan.
                                {
                                    var ek = KlipTemas.T[EskiKlip(e.vurus, a.ters, a.duvarCikisi)];
                                    rkOnce.Add(RaketFark(a, e, ek.z, ek.yan, ek.ileri, false));
                                    float kz, ky, ki; KlipTemas.Nokta(e.vurus, a.ters, a.duvarCikisi, e.z, out kz, out ky, out ki);
                                    rkHam.Add(RaketFark(a, e, kz, ky, ki, false)); float son = RaketFark(a, e, kz, ky, ki, true); rkSon.Add(son); rkZ.Add(Math.Abs(e.z - kz));
                                    (a.insan && !insanBot ? rkSonOy : rkSonYz).Add(son);
                                    if (Environment.GetEnvironmentVariable("RK_HATA") == "1" && son > .6f) Console.WriteLine("RKH " + e.vurus + " ters " + a.ters + " duvar " + a.duvarCikisi + " z " + F(e.z) + " kz " + F(kz) + " body→ball yan " + F((e.x - a.x) * (a.taraf == 0 ? 1 : -1)) + " ileri " + F((e.y - a.y) * (a.taraf == 0 ? 1 : -1)) + " klip yan " + F(ky) + " ileri " + F(ki) + " stance err " + F(Hyp2(otx[e.kim] - a.x, oty[e.kim] - a.y)) + " alan " + (oAlan == e.kim) + " planT-saat " + F(oPlanT - oSaat) + " baski " + F(oBaski) + " son " + F(son));
                                }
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
                // İddia (2026-12-12, B3): ivmeli koşuyu hesaba katan planlayıcının "yetişir" dediği topa planlanan sporcu vurur (≥ %90;
                // önce, 18 m/s² ile %94,3–94,7; KosuSure'süz 9,5 m/s²'de %89).
                h += T.Dogru(planVurdu >= .9f * planYet, ad + ": yetişir planının vuruş oranı %" + F(100f * planVurdu / Math.Max(1, planYet), "0.0"));
                Console.WriteLine("      plan: yetişir " + planYet + " → planlanan vurdu %" + F(100f * planVurdu / Math.Max(1, planYet), "0.0") + " · yetişemez " + planYetme + " (%" + F(100f * planYetme / Math.Max(1, planYet + planYetme), "0.0") + ") → yine vurdu " + planYetmeVurdu);
                Console.WriteLine("      sporcu ışınlanması (kare hızı > 12 m/s): " + isin + " kez, en hızlı kare " + F(isinMax, "0.0") + " m/s");
                h += T.Dogru(isin == 0, ad + ": sporcu ışınlanıyor (" + isin + " kare, " + F(isinMax, "0") + " m/s)");
                Console.WriteLine("      servis topu–sporcu uzaklığı en çok: YZ " + F(servisUzak) + " m (" + servisN + "), oyuncu " + (servisOyN > 0 ? F(servisUzakOy) + " m (" + servisOyN + ")" : "—"));
                foreach (var kv in grup)
                {
                    var D = kv.Value; if (D.d.Count == 0) continue;
                    Console.WriteLine("      temas " + kv.Key.PadRight(8) + " n " + D.d.Count + " · yatay uzaklık med " + F(Yuzde(D.d, .5f)) + " p90 " + F(Yuzde(D.d, .9f)) + " >1,0 m %" + F(Oran(D.d, v => v > 1f), "0") + " >1,3 m %" + F(Oran(D.d, v => v > 1.3f), "0")
                        + " · yan med " + F(Yuzde(D.yan, .5f)) + " ileri med " + F(Yuzde(D.ileri, .5f)) + " · z p10/med/p90 " + F(Yuzde(D.z, .1f)) + "/" + F(Yuzde(D.z, .5f)) + "/" + F(Yuzde(D.z, .9f)));
                }
                Console.WriteLine("      raket–top (m, ort/p90): eski klip " + F(Ort(rkOnce)) + "/" + F(Yuzde(rkOnce, .9f)) + " · yeni klip ham " + F(Ort(rkHam)) + "/" + F(Yuzde(rkHam, .9f))
                    + " · kök kaydırmalı " + F(Ort(rkSon)) + "/" + F(Yuzde(rkSon, .9f)) + " (oyuncu " + (rkSonOy.Count > 0 ? F(Ort(rkSonOy)) + "/" + F(Yuzde(rkSonOy, .9f)) : "—") + ", YZ " + F(Ort(rkSonYz)) + "/" + F(Yuzde(rkSonYz, .9f)) + ")"
                    + " · yükseklik farkı med/p90 " + F(Yuzde(rkZ, .5f)) + "/" + F(Yuzde(rkZ, .9f)));
                // İddia (2026-12-12, B1): görünümün sınırlı kök kaydırmasıyla raket–top p90 < 0,35 m (tablo tahmini; cihazda EkranTuru
                // "temas_mesafe" gerçek raketi ölçer). Önce (eski klip + eski duruş, aynı 8 maç): ort 1,04 m, p90 1,99 m.
                h += T.Dogru(Yuzde(rkSon, .9f) < .35f, ad + ": raket–top p90 " + F(Yuzde(rkSon, .9f)) + " m (hedef < 0,35)");
                string tz = "      tür z med:"; foreach (var kv in turZ) tz += " " + kv.Key + " " + F(Yuzde(kv.Value, .5f)) + " (" + kv.Value.Count + ")"; Console.WriteLine(tz);
                if (!insanBot) h += T.Dogru(servisUzakOy < .8f, ad + ": oyuncu servisi topu gövdesinden uzakta atıyor: " + F(servisUzakOy) + " m");
            }
            return h;
        }
    }
}
