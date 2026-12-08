// Top fiziği ölçümleri: FIP sekme testi, duvar düzeni, dönüşün sekmeye etkisi, sınır ve NaN taraması.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class FizikTest
    {
        static Yuzey[] gor = new Yuzey[64]; static int gorN;
        static void Kos(Top t, float sn) { gorN = 0; int n = (int)(sn / Top.DT); for (int i = 0; i < n; i++) { t.Adim(); for (int k = 0; k < t.temasN && gorN < gor.Length; k++) gor[gorN++] = t.temas[k].yuzey; } }
        static bool Var(Yuzey y) { for (int i = 0; i < gorN; i++) if (gor[i] == y) return true; return false; }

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
