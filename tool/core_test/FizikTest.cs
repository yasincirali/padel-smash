// Top fiziği ölçümleri: FIP sekme testi, duvar düzeni, dönüşün sekmeye etkisi, sınır ve NaN taraması.
// 2026-12-10: hıza bağlı geri sekme, dönüşe bağlı sekme yüksekliği/hız kaybı, vuruş hız/uçuş bantları, görünüm ara değeri (6b).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class FizikTest
    {
        static Yuzey[] gor = new Yuzey[64]; static int gorN;
        static void Kos(Top t, float sn) { gorN = 0; int n = (int)(sn / Top.DT); for (int i = 0; i < n; i++) { t.Adim(); for (int k = 0; k < t.temasN && gorN < gor.Length; k++) gor[gorN++] = t.temas[k].yuzey; } }
        static bool Var(Yuzey y) { for (int i = 0; i < gorN; i++) if (gor[i] == y) return true; return false; }

        struct Atisim { public float v, t1, tepe, tepe2, cam; public bool disari; }
        // Çözücünün atışını canlı topla uçurur: ilk hız, ilk sekmeye kadar süre ve tepe, sekmeden sonraki tepe, sekme sonrası cam yüksekliği.
        static Atisim Vur(Vurus v, float x0, float y0, float z0, float tx, float ty)
        {
            float vx, vy, vz, wx, wy, wz; Atis.Coz(v, x0, y0, z0, tx, ty, 1, out vx, out vy, out vz, out wx, out wy, out wz);
            var t = new Top(); t.Koy(x0, y0, z0); t.vx = vx; t.vy = vy; t.vz = vz; t.wx = wx; t.wy = wy; t.wz = wz;
            var a = new Atisim { v = t.Hiz(), tepe = z0, cam = -1 }; int sek = 0; float sure = 0;
            for (int i = 0; i < 240 * 6 && sek < 2 && !t.durdu; i++)
            {
                t.Adim(); sure += Top.DT;
                if (sek == 0 && t.z > a.tepe) a.tepe = t.z; if (sek == 1 && t.z > a.tepe2) a.tepe2 = t.z;
                for (int k = 0; k < t.temasN; k++)
                {
                    var c = t.temas[k];
                    if (c.yuzey == Yuzey.Zemin) { sek++; if (sek == 1) a.t1 = sure; }
                    else if (c.yuzey == Yuzey.Cam && sek == 1 && a.cam < 0) a.cam = c.z;
                    else if (c.yuzey == Yuzey.Disari) a.disari = true;
                }
                if (t.disarda) { a.disari = true; break; }
            }
            return a;
        }

        public static int Kos()
        {
            int h = 0; var t = new Top();
            // 1) FIP sekme testi: 2,54 m'den bırakılan top 1,35–1,45 m sıçrar.
            t.Koy(0, -3, 2.54f + Top.R); float tepe = 0; bool sekti = false;
            for (int i = 0; i < 240 * 3; i++) { t.Adim(); if (t.temasN > 0) { if (sekti) break; sekti = true; } if (sekti && t.z > tepe) tepe = t.z; }
            h += T.Dogru(tepe - Top.R > 1.33f && tepe - Top.R < 1.47f, "sekme testi 1,35–1,45 m dışında: " + (tepe - Top.R));

            // 2) Dönüş: aynı düz atışta topspin sekmeden hızlı, kesik yavaş çıkar; kesik daha alçak kalmaz ama yavaşlar.
            float[] cik = new float[3]; float[] ws = { 250, 0, -250 };   // wx: +y'ye giden topta eksi = topspin (üst ileri döner)
            for (int k = 0; k < 3; k++) { t.Koy(0, -6, 1f); t.vy = 15; t.vz = 0; t.wx = -ws[k]; for (int i = 0; i < 480; i++) { t.Adim(); if (t.temasN > 0) break; } cik[k] = t.vy; }
            h += T.Dogru(cik[0] > cik[1] && cik[1] > cik[2], "dönüş sırası topspin > düz > kesik değil: " + cik[0] + " " + cik[1] + " " + cik[2]);
            // Magnus: topspin erken düşer.
            float[] men = new float[2];
            for (int k = 0; k < 2; k++) { t.Koy(0, -9, 1f); t.vy = 18; t.vz = 5; t.wx = k == 0 ? -300 : 0; for (int i = 0; i < 960; i++) { t.Adim(); if (t.temasN > 0) break; } men[k] = t.y; }
            h += T.Dogru(men[0] < men[1] - .5f, "topspin daha kısa düşmüyor: " + men[0] + " / " + men[1]);

            // 3) Sert smaç: zemin, sonra arka cam; camdan sahaya döner.
            t.Koy(0, -3, 2.6f); t.vy = 26; t.vz = -6; Kos(t, 1.2f);
            h += T.Dogru(gorN >= 2 && gor[0] == Yuzey.Zemin && gor[1] == Yuzey.Cam, "smaç zemin → cam sırası yok");
            // 4) x4: file önünden yere çakılan top arka duvarın üstünden çıkar.
            t.Koy(0, -1, 3f); t.vy = 13; t.vz = -22; Kos(t, 3f);
            h += T.Dogru(gorN >= 2 && gor[0] == Yuzey.Zemin && Var(Yuzey.Disari) && !Var(Yuzey.Cam), "x4 smaç kort dışına çıkmadı");
            // 5) File gövdesi: alçak top geçmez, geldiği tarafta kalır.
            t.Koy(0, -2, .5f); t.vy = 12; t.vz = 0; Kos(t, 1.5f);
            h += T.Dogru(gor[0] == Yuzey.File && t.y < 0, "alçak top fileyi geçti");
            // 6) Yan duvar basamakları: fileye yakın tel, dipte cam, ara panelde 2 m üstü tel.
            t.Koy(4, 3, 1f); t.vx = 10; t.vz = 2; Kos(t, .3f); h += T.Dogru(gor[0] == Yuzey.Tel, "file yanı tel değil");
            t.Koy(4, 9, 1f); t.vx = 10; t.vz = 2; Kos(t, .3f); h += T.Dogru(gor[0] == Yuzey.Cam, "dip yan duvar cam değil");
            t.Koy(4, 7, 2.5f); t.vx = 10; t.vz = 1; Kos(t, .3f); h += T.Dogru(gor[0] == Yuzey.Tel, "ara panel 2 m üstü tel değil");
            t.Koy(4, 7, 1.2f); t.vx = 10; t.vz = 1; Kos(t, .3f); h += T.Dogru(gor[0] == Yuzey.Cam, "ara panel alt kısmı cam değil");
            // Cam canlı: dik gelen top hızının en az %70'iyle döner.
            t.Koy(0, 8, 1.2f); t.vy = 12; t.vz = 1; Kos(t, .25f); h += T.Dogru(t.vy < -12 * .7f * .9f, "arka cam ölü: " + t.vy);

            // 6b) 2026-12-10 fizik turu (yasin build 2: "top mekaniği gerçekçi değil"). Bantlar Top.cs/Atis.cs karar kayıtlarındaki
            // kaynaklardan; kaynaksızlar "tahmin" ve oynanış bandıdır.
            // Hıza bağlı geri sekme: 1 m bırakış FIP oranında (≈ 0,58 m), 20 m/s dik çarpma ölü (Dignall 2005: ≈ 0,6).
            t.Koy(0, -3, 1f + Top.R); tepe = 0; sekti = false;
            for (int i = 0; i < 240 * 2; i++) { t.Adim(); if (t.temasN > 0) { if (sekti) break; sekti = true; } if (sekti && t.z > tepe) tepe = t.z; }
            h += T.Dogru(tepe - Top.R > .53f && tepe - Top.R < .62f, "1 m bırakış 0,53–0,62 m dışında: " + (tepe - Top.R));
            t.Koy(0, -3, 3f); t.vz = -20; float vz0 = 0; for (int i = 0; i < 240; i++) { vz0 = t.vz; t.Adim(); if (t.temasN > 0) break; }
            h += T.Yakin(-t.vz / vz0, .61, .05, "20 m/s dik çarpmada geri sekme");
            // Düz yer vuruşu sekmesi (15 m/s, ≈ 21°): yatay hızın %30–45'i gider (kumlu çim yavaş-orta); topspin daha az kaybeder ve
            // en az düz kadar yüksek seker; kesik daha çok kaybeder ve belirgin alçak kalır (≥ %15).
            float[] kay = new float[3], tp = new float[3];
            for (int k = 0; k < 3; k++)
            {
                t.Koy(0, -6, .5f); t.vy = 15; t.vz = -5; t.wx = -ws[k]; float vyi = 0;
                for (int i = 0; i < 480; i++) { vyi = t.vy; t.Adim(); if (t.temasN > 0) break; }
                kay[k] = 1 - t.vy / vyi; tp[k] = 0;
                for (int i = 0; i < 480; i++) { t.Adim(); if (t.z > tp[k]) tp[k] = t.z; if (t.temasN > 0) break; }
            }
            h += T.Dogru(kay[1] > .3f && kay[1] < .45f, "düz sekmede yatay kayıp %30–45 dışında: " + kay[1]);
            h += T.Dogru(kay[0] < kay[1] && kay[2] > kay[1], "yatay kayıp sırası topspin < düz < kesik değil: " + kay[0] + " " + kay[1] + " " + kay[2]);
            h += T.Dogru(tp[0] >= tp[1] - .01f && tp[2] < tp[1] * .85f, "sekme yüksekliği topspin ≥ düz > kesik (%15) değil: " + tp[0] + " " + tp[1] + " " + tp[2]);

            // Vuruş hız bantları ve yay biçimi (Atis çözücüsü, tipik konumlardan; Remate bandı Rivilla-García 2019 radar ölçümü
            // 105–133 km/h, diğerleri tahmin): yumuşak vuruş yay çizer ve ölür, sert vuruş düz ve hızlı gider.
            var dj = Vur(Vurus.Dejada, 1, -2.7f, 1.1f, -1, 1.6f); var bl = Vur(Vurus.Blok, 1, -2.7f, 1f, 0, 3.2f);
            var ch = Vur(Vurus.Chiquita, 1, -8, .9f, 0, 3f); var bd = Vur(Vurus.Bandeja, 1, -4.5f, 2.3f, -2, 8.2f);
            var vo = Vur(Vurus.Volea, 1, -2.7f, 1.1f, -2, 7.4f); var dr = Vur(Vurus.Drive, 1, -8, .9f, -2, 7.6f);
            var se = Vur(Vurus.Sert, 1, -8, 1f, -2, 7.8f); var re = Vur(Vurus.Remate, 0, -3, 2.6f, 0, 5.2f); var gl = Vur(Vurus.Globo, 1, -8, .9f, -2, 8.3f);
            h += T.Dogru(dj.v < bl.v && bl.v < ch.v && ch.v < bd.v && bd.v < vo.v && vo.v < dr.v && dr.v < se.v && se.v < re.v, "vuruş hız sırası bozuk: drop " + dj.v + " blok " + bl.v + " chiq " + ch.v + " band " + bd.v + " vole " + vo.v + " drive " + dr.v + " sert " + se.v + " smaç " + re.v);
            // Chiquita üst sınırı 14 → 15 m/s (2026-12-12, B7): kesik chiquita dipten 14 m/s (50 km/h) ile alçak yoldan gider; bant tahmindir.
            h += T.Dogru(dj.v < 10 && ch.v > 10 && ch.v < 15 && dr.v > 16 && dr.v < 21 && se.v > 22 && se.v < 28 && re.v >= 29 && re.v <= 37, "vuruş hız bantları dışında");
            h += T.Dogru(se.t1 < dr.t1 && dr.t1 < gl.t1 && se.tepe < 1.6f && gl.t1 > 2f && gl.t1 < 3.2f && gl.tepe > 6 && gl.tepe < 10, "uçuş süresi/tepe bantları: sert " + se.t1 + "/" + se.tepe + " drive " + dr.t1 + " lob " + gl.t1 + "/" + gl.tepe);
            h += T.Dogru(dj.tepe2 < .6f && bd.tepe2 < 1.1f, "kısa/kesik top sekmeden sonra alçak kalmıyor: drop " + dj.tepe2 + " bandeja " + bd.tepe2);
            h += T.Dogru(gl.cam > 1.2f && gl.cam < 3f && gl.tepe2 > 2.5f, "lob sekip arka camdan yüksek dönmüyor: cam " + gl.cam + " tepe " + gl.tepe2);
            // Smaç sekip arka camdan döner (bajada/duvar çıkışı topu); x3 olağan smaçta olmaz (dışarı çıkmaz), testi 4 dik smaçta olur.
            h += T.Dogru(re.cam > 1f && re.cam < 3f && re.tepe2 > 2.5f && re.tepe2 < 6f && !re.disari, "smaç sekmesi: cam " + re.cam + " tepe " + re.tepe2 + " dışarı " + re.disari);

            // Görünüm ara değerlemesi: Adim önceki konumu yazar, Koy ikisini eşitler.
            t.Koy(0, -5, 1); t.vy = 20; float x0 = t.y; t.Adim(); h += T.Dogru(t.onY == x0 && t.y > x0, "önceki konum (onY) yazılmıyor");

            // 7) Tarama: rastgele 4000 atış. NaN yok, kort içindeyken sınır aşılmaz, temasta hız artmaz.
            uint s = 12345; Func<float> r = () => { s = s * 1664525u + 1013904223u; return (s >> 8) / (float)(1 << 24); };
            int nan = 0, sinir = 0, enerji = 0;
            for (int a = 0; a < 4000; a++)
            {
                t.Koy(-4.5f + 9 * r(), -9.5f + 19 * r(), .2f + 3 * r()); t.tohum = s | 1;
                t.vx = -25 + 50 * r(); t.vy = -40 + 80 * r(); t.vz = -15 + 35 * r(); t.wx = -400 + 800 * r(); t.wy = -200 + 400 * r(); t.wz = -400 + 800 * r();
                for (int i = 0; i < 240 * 5; i++)
                {
                    float once = t.Hiz(); t.Adim();
                    if (float.IsNaN(t.x + t.y + t.z + t.vx + t.vy + t.vz + t.wx + t.wy + t.wz)) { nan++; break; }
                    if (!t.disarda && (Math.Abs(t.x) > Kort.YARI_EN + .001f || Math.Abs(t.y) > Kort.YARI_BOY + .001f || t.z < 0)) { sinir++; break; }
                    // Tel sapması ±%20 hız oynatır; dönüş de teğet hıza enerji aktarabilir. Sınır: temasta hız %25 + 2 m/s'den fazla artmaz.
                    if (t.temasN > 0 && t.Hiz() > once * 1.25f + 2f) { enerji++; break; }
                    if (t.durdu) break;
                }
            }
            h += T.Dogru(nan == 0, "NaN: " + nan); h += T.Dogru(sinir == 0, "sınır aşımı: " + sinir); h += T.Dogru(enerji == 0, "temasta hız artışı: " + enerji);

            // 8) Hız: tahmin (ileri benzetim) kare başına yüzlerce adım koşar; adım ucuz kalmalı.
            var sw = System.Diagnostics.Stopwatch.StartNew(); t.Koy(0, -5, 1); t.vy = 20; t.vz = 5; long al0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000000; i++) { if (t.durdu || t.disarda) { t.Koy(0, -5, 1); t.vy = 20; t.vz = 5; t.vx = (i % 7) - 3; } t.Adim(); }
            long al = GC.GetAllocatedBytesForCurrentThread() - al0; sw.Stop();
            Console.WriteLine("  fizik: 1M adım " + sw.ElapsedMilliseconds + " ms, tahsisat " + al + " bayt");
            h += T.Dogru(al == 0, "Adim tahsisat yapıyor: " + al);
            return h;
        }
    }
}
