// Dış YZ beyni kancası (2026-12-13, ML-Agents eğitim hattı; rapor /mnt/project-files/padel/arge/ml-agents.md).
// Kilitler: beyin varken her YZ vuruş kararı ona sorulur (dört sporcu, insanBot'ta oyuncu da), seçtiği tür sahaya çıkar, sayılar
// biter; false dönen beyinde maç kural YZ'siyle birebir aynı akar (aynı tohum, aynı skor ve vuruş sayısı).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class BeyinTest
    {
        class Sabit : Mac.IBeyin
        {
            public bool kabul; public int n; public readonly int[] kisi = new int[4];
            public bool Sec(Mac m, int i, bool saldir, out Vurus tur, out float tx, out float ty)
            {
                n++; kisi[i]++; tur = m.BolgedeGecerli(Vurus.Globo) ? Vurus.Globo : Vurus.Volea; tx = 0; ty = (m.s[i].taraf == 0 ? 1 : -1) * 8f;
                return kabul;
            }
        }

        class Smac : Mac.IBeyin
        {
            public bool Sec(Mac m, int i, bool saldir, out Vurus tur, out float tx, out float ty)
            { tur = Vurus.Remate; tx = 0; ty = (m.s[i].taraf == 0 ? 1 : -1) * 5f; return true; }
        }

        static Mac Oyna(Mac.IBeyin b, out int globo, out int vurus)
        {
            var m = new Mac(new MacAyar { tohum = 7, insanBot = true }); m.beyin = b; globo = 0; vurus = 0;
            for (int k = 0; k < 240 * 60 * 30 && m.faz != Faz.Bitti; k++)
            {
                m.Guncelle(1f / 240);
                for (int e = 0; e < m.olguN; e++) if (m.olgu[e].tur == Ev.Vurus) { vurus++; if (m.olgu[e].vurus == Vurus.Globo || m.olgu[e].vurus == Vurus.Volea) globo++; }
                m.OlaylariBosalt();
            }
            return m;
        }

        public static int Kos()
        {
            int h = 0, g, v;
            var b = new Sabit { kabul = true }; var m = Oyna(b, out g, out v);
            h += T.Dogru(m.sayiNo > 10, "beyinli maçta sayılar oynanır: " + m.sayiNo);   // hep lob atan dört oyuncu 30 dk içinde maçı bitirmeyebilir
            h += T.Dogru(b.n > 20 && b.kisi[0] > 0 && b.kisi[1] > 0 && b.kisi[2] > 0 && b.kisi[3] > 0, "dört sporcu da beyne sorar: " + string.Join(",", b.kisi));
            h += T.Dogru(g > v / 3, "beynin seçtiği tür sahada (lob/vole " + g + " / " + v + ")");

            int g0, v0, g1, v1;
            var a = Oyna(null, out g0, out v0); var r = Oyna(new Sabit { kabul = false }, out g1, out v1);
            h += T.Dogru(v0 == v1 && a.skor.MacKazanan == r.skor.MacKazanan, "reddeden beyin kural YZ'siyle aynı: " + v0 + " / " + v1);
            // Bölge kuralı: hep smaç isteyen beyin yalnız yüksek topta smaç atar, alçak topta kural YZ'si seçer.
            var sm = new Mac(new MacAyar { tohum = 9, insanBot = true }); sm.beyin = new Smac(); int smacAlcak = 0, smacN = 0;
            for (int k = 0; k < 240 * 60 * 10 && sm.faz != Faz.Bitti; k++)
            {
                sm.Guncelle(1f / 240);
                for (int e = 0; e < sm.olguN; e++) if (sm.olgu[e].tur == Ev.Vurus && sm.olgu[e].vurus == Vurus.Remate) { smacN++; if (sm.olgu[e].z < Mac.BAS_USTU_Z - .05f) smacAlcak++; }
                sm.OlaylariBosalt();
            }
            h += T.Dogru(smacN > 0 && smacAlcak == 0, "smaç yalnız baş üstünde: " + smacN + " smaç, alçak " + smacAlcak);
            Console.WriteLine("beyin: sorulan " + b.n + ", vuruş " + v + ", kural maçı vuruş " + v0);
            return h;
        }
    }
}
