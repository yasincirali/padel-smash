// Orta alan açığı (2026-12-13, ML ölçümü e11): eğitilen model topu ortaya, fileden ~5 m'ye atıp kural YZ'sine karşı sayıların
// %79'unu aldı, kazandığı sayıların %85'i çift sekme. Bu test aynı vuruşu ML'siz üretir: taraf 0 hep ortaya drive atar
// (hedef x 0, fileden ORTA_Y), taraf 1 kural YZ'si. Kilit: düz orta top tek başına sayı makinesi olmamalı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class OrtaTest
    {
        public static float ORTA_Y = 5f;
        class Orta : Mac.IBeyin
        {
            public Vurus tur = Vurus.Drive; public float x;
            public bool Sec(Mac m, int i, bool saldir, out Vurus t, out float tx, out float ty)
            {
                t = tur; tx = x; ty = (m.s[i].taraf == 0 ? 1 : -1) * ORTA_Y;
                if (m.s[i].taraf != 0 || !m.BolgedeGecerli(t)) return false;
                return true;
            }
        }

        public static int Kos()
        {
            int h = 0;
            foreach (var cx in new[] { 0f, 3.5f })
            foreach (var tur in new[] { Vurus.Drive, Vurus.Sert })
            {
                int k0 = 0, n = 0, cift = 0; long vur = 0; bool ayr = Environment.GetEnvironmentVariable("ORTA_AYRINTI") == "1";
                int yetisYok = 0, yetisVar = 0; float zTop = 0, dTop = 0, baskiTop = 0; bool bekle = false; string pTani = ""; int yaz = 0; bool pY = false; float pZ = 0, pD = 0, pB = 0; int pA = 0, aIst0 = 0;
                for (uint tohum = 1; tohum <= 30; tohum++)
                {
                    var m = new Mac(new MacAyar { tohum = tohum, insanBot = true, insanBeceri = .6f, ortakBeceri = .6f, rakipBeceri = .6f }); m.beyin = new Orta { tur = tur, x = cx };
                    for (int k = 0; k < 240 * 60 * 30 && m.faz != Faz.Bitti; k++)
                    {
                        m.Guncelle(1f / 240);
                        if (bekle && m.alan >= 0) { bekle = false; pY = m.planYetisir; pZ = m.planZ; pB = m.planBaski; pA = m.alan; var al = m.s[m.alan]; pD = (float)Math.Sqrt((al.x - m.planX) * (al.x - m.planX) + (al.y - m.planY) * (al.y - m.planY));
                            pTani = "fl" + (m.filede[1] ? 1 : 0) + " s2(" + m.s[2].x.ToString("0.0") + "," + m.s[2].y.ToString("0.0") + ") s3(" + m.s[3].x.ToString("0.0") + "," + m.s[3].y.ToString("0.0") + ") alan " + m.alan + " plan t+" + (m.planT - m.saat).ToString("0.00") + " (" + m.planX.ToString("0.0") + "," + m.planY.ToString("0.0") + "," + m.planZ.ToString("0.0") + ") v" + (m.planVole ? 1 : 0) + " b" + m.planBaski.ToString("0.00") + "\n    " + m.TahminTani(); }
                        for (int e = 0; e < m.olguN; e++)
                        {
                            var o = m.olgu[e];
                            if (o.tur == Ev.Vurus && o.kim < 2) bekle = true;
                            if (o.tur != Ev.Sayi) continue;
                            n++; vur += (int)o.a; if (o.kim == 0) { k0++; if (o.neden == Neden.CiftSekme) { cift++; if (pY) yetisVar++; else yetisYok++; zTop += pZ; dTop += pD; baskiTop += pB; if (pA == 2) aIst0++; if (ayr && yaz++ < 6) Console.WriteLine("  " + pTani); } }
                        }
                        m.OlaylariBosalt();
                    }
                }
                float p = 100f * k0 / Math.Max(1, n);
                Console.WriteLine("orta x" + cx + " " + tur + ": taraf0 sayı %" + p.ToString("0") + " (" + k0 + "/" + n + "), çift sekme " + cift + ", sayı başı vuruş " + (vur / (float)Math.Max(1, n)).ToString("0.0"));
                if (ayr && cift > 0) Console.WriteLine("  çift sekmede plan: yetişir " + yetisVar + " / yetişmez " + yetisYok + ", ort temas z " + (zTop / cift).ToString("0.00") + ", alıcının plana uzaklığı " + (dTop / cift).ToString("0.0") + " m, baskı " + (baskiTop / cift).ToString("0.00") + ", alıcı s2 oranı " + (100 * aIst0 / cift) + "%");
                h += T.Dogru(p < 62, "x " + cx + " " + tur + " sayı makinesi değil (< %62): %" + p.ToString("0"));
            }
            return h;
        }
    }
}
