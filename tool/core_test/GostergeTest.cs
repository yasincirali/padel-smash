// Gösterge verisi (2026-12-10, yasin cihaz testi: "tam ne zaman vurmalıyım oyuncu bunu anlayabilmeli"). Game/Gosterge'nin
// vuruş halkası Mac.IdealKalan (planT − saat) sıfıra indiğinde hedef halkaya oturur; bu test o anın gerçekten tam orta
// verilebilen an olduğunu ve erken/geç işaretinin doğru olduğunu kanıtlar. Ayrıca planlanan temasta oyuncunun topa
// gerçekten iç erişimde (uzanmasız) olduğunu ölçer: halka "şimdi" derken Core'un erişimi de "şimdi" demeli.
// Sahne gerçek maç akışından: oyuncu hiç kaydırmaz (yalnız servisini atar), oyuncunun planlandığı rahat toplar beklenir.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class GostergeTest
    {
        // Oyuncunun planlanan alıcı olduğu, temasa ≥ .5 sn kalan rahat (baskısız) bir plana kadar ilerle. Bulamazsa false.
        static bool PlanaKadar(Mac m, int atla)
        {
            int goren = 0, sonPlan = -1;
            for (int k = 0; k < 60 * 60 * 20; k++)
            {
                if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0) m.KaydirServis(0, -160, 1f);
                m.Guncelle(1f / 60f); m.OlaylariBosalt();
                if (m.faz == Faz.Bitti) return false;
                if (m.InsanAlici && m.planTamVar && m.planBaski < .35f && m.IdealKalan > .5f && m.planNo != sonPlan)
                {
                    sonPlan = m.planNo;
                    if (goren++ >= atla) return true;
                }
            }
            return false;
        }

        // Oyun saatini verilen ana kadar küçük adımlarla ilerlet (Core 240 Hz adımlar; plan anları adım katıdır).
        static void SaateKadar(Mac m, float t) { int g = 0; while (m.saat < t - 1e-4f && g++ < 20000) { m.Guncelle(.002f); m.OlaylariBosalt(); } }

        static Kaydirma Orta() { return new Kaydirma { dx = 0, dy = -160, speed = 1.2f, dist = 0, R = 46 }; }

        public static int Kos()
        {
            int h = 0, plan = 0, tam = 0, sifir = 0, erisim = 0, uzanmasiz = 0, erken = 0, gec = 0; double tamSure = 0, erisSure = 0;
            const float ADIM = 1f / 240f;
            for (int n = 0; n < 12; n++)
            {
                uint tohum = 4100u + (uint)n;
                // 1) Plan anında, topun tam üstünden kaydır: IdealKalan ≈ 0, kademe tam orta, bölge 0, fark ≈ 0.
                var m = new Mac(new MacAyar { tohum = tohum });
                if (!PlanaKadar(m, 0)) continue;
                plan++; tamSure += m.planTamSon - m.planTamBas; erisSure += m.planErisSon - m.planErisBas;
                h += T.Dogru(m.planTamBas <= m.planT + 1e-4f && m.planT <= m.planTamSon + 1e-4f, "tohum " + tohum + ": plan anı tam orta aralığında");
                h += T.Dogru(m.planErisBas <= m.planTamBas + 1e-4f && m.planTamSon <= m.planErisSon + 1e-4f, "tohum " + tohum + ": tam orta aralığı erişim aralığının içinde");
                float pT = m.planT; int no = m.planNo;
                SaateKadar(m, pT);
                if (m.planNo != no) continue;   // araya file/bant teması girip plan değiştiyse bu örnek sayılmaz
                if (Math.Abs(m.IdealKalan) <= ADIM + 1e-4f) sifir++;
                bool uz; bool er = m.Erisim(m.s[0], out uz); if (er) erisim++; if (er && !uz) uzanmasiz++;
                m.Kaydir(Orta());
                if (m.sonKaydirmaVurdu && m.sonKaydirmaIsabet == Isabet.TamOrta && m.sonKaydirmaBolge == 0 && Math.Abs(m.sonKaydirmaFark) <= ADIM + 1e-4f) tam++;

                // 2) Aynı tohum (belirlenimci), erişim başlamadan .2 sn önce kaydır: vurmaz, fark < 0, bölge −2 ("Erken").
                var e = new Mac(new MacAyar { tohum = tohum });
                if (PlanaKadar(e, 0) && e.planErisBas - .2f > e.saat)
                {
                    SaateKadar(e, e.planErisBas - .2f); float f0 = e.planT - e.saat;
                    e.Kaydir(Orta());
                    // 2026-12-11 erken kaydırma tamponu: cömert ön kontrol kaydırmayı tampona alabilir; süre (≤ 120 ms) dolunca
                    // aynı "Erken" ıska yazılır. Fark o zaman ıskanın yazıldığı andadır (yine negatif).
                    bool tp = e.TamponVar; for (int f = 0; f < 12 && e.TamponVar; f++) { e.Guncelle(1f / 60f); e.OlaylariBosalt(); }
                    // Top planlanan erişimden önce de erişime girebilir (planErisBas durma noktasından ölçülür); tampon onu vurduysa
                    // gösterge yine "Erken" der (bölge −1). Bu örnek erken ıska sayılmaz ama hata da değildir.
                    if (tp && e.sonKaydirmaVurdu && e.sonKaydirmaBolge == -1) { }
                    else if (!e.sonKaydirmaVurdu && e.sonKaydirmaFark < 0 && e.sonKaydirmaBolge == -2 && (tp || Math.Abs(e.sonKaydirmaFark + f0) < 1e-3f)) erken++;
                    else h += T.Dogru(false, "tohum " + tohum + ": erken kaydırma (vurdu " + e.sonKaydirmaVurdu + " fark " + e.sonKaydirmaFark + " bolge " + e.sonKaydirmaBolge + ")");
                }
                // 3) Aynı tohum, tam orta aralığı bittikten sonra kaydır: fark > 0, bölge +1 ya da +2 ("Geç").
                var g = new Mac(new MacAyar { tohum = tohum });
                if (PlanaKadar(g, 0))
                {
                    int gn = g.planNo; SaateKadar(g, g.planTamSon + 2 * ADIM);
                    if (g.planNo == gn && g.faz == Faz.Ralli)
                    {
                        g.Kaydir(Orta());
                        for (int f = 0; f < 12 && g.TamponVar; f++) { g.Guncelle(1f / 60f); g.OlaylariBosalt(); }   // tampon (2026-12-11) sonuçlansın
                        if (g.sonKaydirmaFark > 0 && g.sonKaydirmaBolge >= 1) gec++;
                        else h += T.Dogru(false, "tohum " + tohum + ": geç kaydırma (fark " + g.sonKaydirmaFark + " bolge " + g.sonKaydirmaBolge + ")");
                    }
                }
            }
            Console.WriteLine("  gosterge: plan " + plan + " | plan anında IdealKalan≈0 " + sifir + " | erişim " + erisim + " (uzanmasız " + uzanmasiz + ") | tam orta " + tam
                + " | erken " + erken + " | geç " + gec + " | ort. tam orta aralığı " + (plan > 0 ? tamSure / plan : 0).ToString("0.00") + " sn, erişim " + (plan > 0 ? erisSure / plan : 0).ToString("0.00") + " sn (oyun saati)");
            h += T.Dogru(plan >= 8, "en az 8 oyuncu planı bulunmalı (" + plan + ")");
            h += T.Dogru(sifir == plan, "plan anında IdealKalan bir adım içinde sıfır (" + sifir + "/" + plan + ")");
            h += T.Dogru(tam >= plan * .9, "plan anında topun üstünden kaydırma tam orta, fark ≈ 0 (" + tam + "/" + plan + ")");
            h += T.Dogru(uzanmasiz >= plan * .9, "plan anında oyuncu topa iç erişimde (" + uzanmasiz + "/" + plan + ")");
            h += T.Dogru(erken >= 1 && gec >= 1, "erken ve geç örnekleri işaretiyle (erken " + erken + ", geç " + gec + ")");
            // Saf değer: son kaydırma alanları başta boş, servis kaydırması saymaz.
            var b = new Mac(new MacAyar { tohum = 1 });
            h += T.Dogru(b.sonKaydirmaNo == 0 && !b.sonKaydirmaVurdu, "yeni maçta son kaydırma yok");
            return h;
        }
    }
}
