// Mac içinde kural davranışları (2026-12-12 kural turu; kurallar-denetim.md 2.1, 2.2, 2.5). Hakemin kendisi KuralTest'te; burada
// Core'un o kararı doğru anda ve doğru olayla verdiği ölçülür:
//  gövde: (a) rakibin topu oyuncunun gövdesine değer → rakip kazanır, (b) kendi topumuz ortağa değer → rakip kazanır,
//         (c) raket önceliği: erişimdeki sporcu vurabiliyorsa (oyuncuda bekleyen kaydırma, YZ'de refleks) gövde sayılmaz.
//  servis: bırakılan top bir kez seker, bel altında (≤ 0,95 m) vurulur, bırakıştan temasa ≤ 0,45 sn; oyuncu ve YZ servisi.
//  taraf: tek oyunlardan sonra TarafDegis olayı gelir, ara TARAF_ARA kadar uzar; olay sayısı Skor'un ürettiğiyle aynı.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class KuralMacTest
    {
        // Ralli kur: son vuran taraf vt, top (x, y, z)'de (vx, vy, vz) hızla. Sporcular yerlerinde durur (hedef = konum).
        static Mac Kur(int vt, float x, float y, float z, float vx, float vy, float vz, float ortakBeceri = .6f)
        {
            var m = new Mac(new MacAyar { tohum = 11, ortakBeceri = ortakBeceri });
            m.s[0].x = m.s[0].tx = 1.5f; m.s[0].y = m.s[0].ty = -6f;
            m.s[1].x = m.s[1].tx = -2f; m.s[1].y = m.s[1].ty = -2.7f;
            m.s[2].x = m.s[2].tx = 2f; m.s[2].y = m.s[2].ty = 7f;
            m.s[3].x = m.s[3].tx = -2f; m.s[3].y = m.s[3].ty = 7f;
            for (int i = 0; i < 4; i++) m.s[i].vx = m.s[i].vy = 0;
            m.faz = Faz.Ralli; m.kural.ServisBasla(vt, true); m.kural.servis = false;
            m.top.Koy(x, y, z); m.top.vx = vx; m.top.vy = vy; m.top.vz = vz;
            m.OlaylariBosalt();
            return m;
        }

        // Olay gelene ya da süre bitene kadar 240 Hz adımla. dön: sayıyı kim aldı (-1 yok), temas eden sporcu, vuran sporcu.
        static void Kos(Mac m, float sure, out int kazanan, out Neden neden, out int temas, out int vuran, Func<Mac, bool> her = null)
        {
            kazanan = -1; neden = Neden.Yok; temas = -1; vuran = -1;
            for (int i = 0; i < (int)(sure * 240); i++)
            {
                if (her != null && her(m)) her = null;
                m.Guncelle(1f / 240f);
                for (int k = 0; k < m.olguN; k++)
                {
                    var e = m.olgu[k];
                    if (e.tur == Ev.OyuncuTemas && temas < 0) temas = e.kim;
                    if (e.tur == Ev.Vurus && vuran < 0) vuran = e.kim;
                    if (e.tur == Ev.Sayi && kazanan < 0) { kazanan = e.kim; neden = e.neden; }
                }
                m.OlaylariBosalt();
                if (kazanan >= 0 || vuran >= 0) return;
            }
        }

        public static int Kos()
        {
            int h = 0, kz, tm, vr; Neden nd;
            // (a) rakibin sert düz topu oyuncunun göğsüne (oyuncu kaydırmadı): sayı rakibin, neden TopOyuncuya, temas s[0].
            var m = Kur(1, 1.5f, 2f, 1.2f, 0, -18f, 1.5f);
            Kos(m, 1.5f, out kz, out nd, out tm, out vr);
            h += T.Dogru(kz == 1 && nd == Neden.TopOyuncuya && tm == 0 && vr < 0, "(a) rakip topu oyuncuya değdi: kazanan " + kz + " neden " + nd + " temas " + tm + " vuran " + vr);
            // (b) kendi çiftimizin topu (son vuran taraf 0) file önündeki ortağın (s[1]) gövdesine gider: vuran çift kaybeder.
            m = Kur(0, -2f, -5f, 1.1f, 0, 9f, 1.2f);
            Kos(m, 1.5f, out kz, out nd, out tm, out vr);
            h += T.Dogru(kz == 1 && nd == Neden.TopOyuncuya && tm == 1 && vr < 0, "(b) kendi topumuz ortağa değdi: kazanan " + kz + " neden " + nd + " temas " + tm + " vuran " + vr);
            // (c1) aynı top, rakipten ortağa (YZ, beceri 1: refleks ıskası yok): raket önce, gövde sayılmaz.
            m = Kur(1, -2f, 2f, 1.2f, 0, -16f, 1.2f, 1f);
            Kos(m, 1.5f, out kz, out nd, out tm, out vr);
            h += T.Dogru(vr == 1 && tm < 0, "(c1) ortak (YZ) gövdesine gelen topa raketle vurmadı: vuran " + vr + " temas " + tm + " kazanan " + kz);
            // (c2) oyuncu: top erişime girince kaydırır (temas beklemesi), top gövdeye varmadan raket vurur ya da gövde anında öncelik raketin.
            m = Kur(1, 1.5f, 2f, 1.2f, 0, -18f, 1.5f);
            Kos(m, 1.5f, out kz, out nd, out tm, out vr, mm => { bool uz; if (!mm.Erisim(mm.s[0], out uz)) return false; mm.Kaydir(new Kaydirma { dy = -160, speed = 1.2f, dist = 5, R = 46 }); return true; });
            h += T.Dogru(vr == 0 && tm < 0, "(c2) oyuncunun kaydırması gövde temasından önce gelmedi: vuran " + vr + " temas " + tm + " kazanan " + kz);

            // Servis sekmesi: oyuncu (ilkServis 0) ve YZ (ilkServis 1).
            for (int sv = 0; sv < 2; sv++)
            {
                var ms = new Mac(new MacAyar { tohum = 5, ilkServis = sv });
                float birak = -1, temasSaat = -1, temasZ = -1, kalan0 = -1; int sekme = 0, sekmeKim = -1; bool erkenVurus = false;
                for (int i = 0; i < 240 * 6 && temasSaat < 0; i++)
                {
                    if (sv == 0 && birak < 0 && ms.faz == Faz.ServisBekle && ms.araT <= 0 && ms.servisci == 0 && ms.KaydirServis(0, -160, 1f)) { birak = ms.saat; kalan0 = ms.ServisKalan; erkenVurus = ms.faz != Faz.ServisBekle; }
                    if (sv == 1 && birak < 0 && ms.ServisDusuyor) { birak = ms.saat - 1f / 240f; kalan0 = ms.ServisKalan; }
                    ms.Guncelle(1f / 240f);
                    for (int k = 0; k < ms.olguN; k++)
                    {
                        var e = ms.olgu[k];
                        if (e.tur == Ev.ServisSekme) { sekme++; sekmeKim = e.kim; }
                        if (e.tur == Ev.Vurus && e.vurus == Vurus.Servis) { temasSaat = ms.saat; temasZ = e.z; }
                    }
                    ms.OlaylariBosalt();
                }
                float sure = temasSaat - birak;
                string ad = sv == 0 ? "oyuncu" : "YZ";
                Console.WriteLine("  servis sekmesi (" + ad + "): bırakıştan temasa " + sure.ToString("0.000") + " sn (tahmin " + kalan0.ToString("0.000") + "), temas " + temasZ.ToString("0.00") + " m, sekme " + sekme);
                h += T.Dogru(!erkenVurus, ad + ": kaydırma topu bırakmadan vurdu");
                h += T.Dogru(birak >= 0 && temasSaat > 0 && sure > .2f && sure <= .45f, ad + ": bırakıştan temasa süre 0,2–0,45 sn dışında: " + sure);
                h += T.Dogru(Math.Abs(kalan0 - sure) < .02f, ad + ": ServisKalan tahmini gerçek temasla uyuşmuyor: " + kalan0 + " / " + sure);
                h += T.Dogru(sekme == 1 && sekmeKim == ms.servisci, ad + ": servis öncesi tek sekme yok: " + sekme);
                h += T.Dogru(temasZ >= .5f && temasZ <= .95f, ad + ": servis bel altında vurulmadı: " + temasZ);
            }

            // Taraf değişimi: bot maçında (dört YZ) TarafDegis olayı, Skor'un tek oyun sonrası ürettiği kadar; ara uzar.
            {
                var mt = new Mac(new MacAyar { tohum = 21, insanBot = true });
                int tarafEv = 0, beklenen = 0, kisa = 0; bool bitti = false;
                for (int kare = 0; kare < 60 * 60 * 40 && !bitti; kare++)
                {
                    mt.Guncelle(1f / 60f);
                    for (int k = 0; k < mt.olguN; k++)
                    {
                        var e = mt.olgu[k];
                        if (e.tur == Ev.TarafDegis) { tarafEv++; if (mt.araT < Mac.TARAF_ARA + 1f) kisa++; }
                        if (e.tur == Ev.Mac) bitti = true;
                        // Beklenen, Skor'dan bağımsız sayılır: tek toplamlı oyun sonu ve tie-break'te 6'nın katı puan (maç bitmediyse).
                        if (e.tur == Ev.Oyun && !mt.skor.MacBitti && (mt.skor.SetOyunu(0) + mt.skor.SetOyunu(1)) % 2 == 1) beklenen++;
                        if (e.tur == Ev.Sayi && !mt.skor.MacBitti && mt.skor.TieBreakMi) { int tp = mt.skor.TieBreakPuan(0) + mt.skor.TieBreakPuan(1); if (tp > 0 && tp % 6 == 0) beklenen++; }
                    }
                    mt.OlaylariBosalt();
                }
                Console.WriteLine("  taraf değişimi: " + tarafEv + " olay (Skor kuralına göre beklenen " + beklenen + ")");
                h += T.Dogru(bitti && tarafEv > 0 && tarafEv == beklenen && tarafEv == mt.TarafDegisN && kisa == 0, "taraf değişimi olayı Skor kuralıyla uyuşmuyor ya da ara uzamadı: " + tarafEv + " / beklenen " + beklenen + ", kısa " + kisa + ", Mac sayacı " + mt.TarafDegisN);
            }
            return h;
        }
    }
}
