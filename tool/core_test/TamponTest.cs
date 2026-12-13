// Kaydırma gecikmesi ve erken kaydırma tamponu (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan
// oyuncunun yapabilmesi"). Üç iddia:
//  1) Erişimdeki topa kaydırma AYNI çağrıda (aynı Tik, Guncelle beklemeden) vurur; kademe kuralı (IsabetOku) aynen geçerli.
//  2) Erişimden en çok TamponSure önce gelen kaydırma tampona girer ve topun erişime girdiği İLK karede vurur (gerçek maç akışı,
//     oyuncunun planlandığı rahat toplar); tam orta vermez (en çok Iyi, gösterge "Erken").
//  3) Tampondan uzak erken kaydırma hemen ıskadır ("Erken", bölge −2); süresi dolan tampon da ıska yazar.
// Ayrıca ölçüm tablosu: erişimden k kare (60 Hz) önce kaydıran oyuncunun vuruş oranı, üç kademe (iddiasız, rapor için).
using System;
using System.Linq;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class TamponTest
    {
        const float DT = 1f / 60f;

        // GostergeTest.PlanaKadar ile aynı ölçüt: oyuncunun planlandığı, temasa ≥ .5 sn kalan rahat plan.
        static bool PlanaKadar(Mac m)
        {
            for (int k = 0; k < 60 * 60 * 20; k++)
            {
                if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0) m.KaydirServis(0, -160, 1f);
                m.Guncelle(DT); m.OlaylariBosalt();
                if (m.faz == Faz.Bitti) return false;
                if (m.InsanAlici && m.planTamVar && m.planBaski < .35f && m.IdealKalan > .5f) return true;
            }
            return false;
        }
        static Mac Yeni(uint tohum, Yardim y) { return new Mac(new MacAyar { tohum = tohum, yardim = y }); }
        static Kaydirma Orta(float dist = 0) { return new Kaydirma { dx = 0, dy = -160, speed = 1.2f, dist = dist, R = 46 }; }

        // Plandan sonra kaçıncı karede top oyuncunun erişimine girer (kare sonu ölçümü); -1 = girmedi / plan bozuldu.
        static int ErisimKaresi(uint tohum, Yardim y)
        {
            var m = Yeni(tohum, y); if (!PlanaKadar(m)) return -1;
            int no = m.planNo; bool uz;
            for (int f = 1; f < 240; f++) { m.Guncelle(DT); m.OlaylariBosalt(); if (m.planNo != no || m.faz != Faz.Ralli) return -1; if (m.Erisim(m.s[0], out uz)) return f; }
            return -1;
        }
        // Planın üstünden "once" kare sonra kaydır, sonra en çok 60 kare izle. Dönen: oyuncu vuruşunun karesi (plandan), -1 = vurmadı.
        static int KaydirIzle(uint tohum, Yardim y, int once, Kaydirma sw, out Mac m, out bool tampon, out bool aninda)
        {
            m = Yeni(tohum, y); tampon = aninda = false; if (!PlanaKadar(m)) return -2;
            for (int f = 1; f <= once; f++) { m.Guncelle(DT); m.OlaylariBosalt(); }
            aninda = m.Kaydir(sw); tampon = m.TamponVar;
            for (int i = 0; i < m.olguN; i++) if (m.olgu[i].tur == Ev.Vurus && m.olgu[i].kim == 0) return once;
            m.OlaylariBosalt();
            for (int f = once + 1; f <= once + 60; f++)
            {
                m.Guncelle(DT);
                for (int i = 0; i < m.olguN; i++) if (m.olgu[i].tur == Ev.Vurus && m.olgu[i].kim == 0) { m.OlaylariBosalt(); return f; }
                m.OlaylariBosalt();
                if (m.faz != Faz.Ralli) break;
            }
            return -1;
        }

        public static int Kos()
        {
            int h = 0;
            h += AyniTik(); h += Erken(); h += Tablo();
            return h;
        }

        // 1) Erişimdeki top: Kaydir aynı çağrıda vurur, saat ilerlemez; kademe IsabetOku'nunkiyle aynı.
        const float BEKLE_SN = .15f;
        static int AyniTik()
        {
            int h = 0, n = 0, bekleyen = 0;
            for (uint t = 0; t < 12; t++)
            {
                var m = Yeni(5100u + t, Yardim.Pro); if (!PlanaKadar(m)) continue;
                float pT = m.planT; int g = 0; while (m.saat < pT - 1e-4f && g++ < 20000) { m.Guncelle(.002f); m.OlaylariBosalt(); }
                bool uz; if (!m.Erisim(m.s[0], out uz)) continue;
                n++;
                float saat0 = m.saat; int vur0 = m.toplamVurus; m.OlaylariBosalt();
                float kal; Isabet bek = m.IsabetOku(Orta(5), uz, out kal);
                bool vurdu = m.Kaydir(Orta(5));
                // 2026-12-12: temas beklemesi (Mac B1 c, 12 Ara) bu testten yeni: plan anında top erişimde ama raket noktasına henüz
                // varmadıysa (cam çıkışı klibinin raketi topun altında, top iniyor) kaydırma aynı Tik'te KABUL edilir, vuruş top rakete
                // varınca gelir. Servis sekmesi (aynı gün) ralli sıralarını değiştirince bu durum iki tohumda plan anına denk geldi. Aynı
                // Tik iddiası anında vuruşa; bekleyen kaydırmada kabul + en çok BEKLE_SN içinde vuruş istenir (kademe iddiası aynı).
                if (!vurdu && m.TemasBekliyor)
                {
                    bekleyen++; int adim = 0;
                    while (m.toplamVurus == vur0 && m.faz == Faz.Ralli && adim++ < (int)(BEKLE_SN / .002f)) { m.Guncelle(.002f); if (m.toplamVurus == vur0) m.OlaylariBosalt(); }
                    h += T.Dogru(m.toplamVurus == vur0 + 1 && m.s[0].sw > .9f, "tohum " + (5100 + t) + ": temas bekleyen kaydırma " + BEKLE_SN + " sn içinde vurmadı");
                }
                else h += T.Dogru(vurdu && m.toplamVurus == vur0 + 1 && m.saat == saat0 && m.s[0].sw == 1 && !m.TamponVar, "tohum " + (5100 + t) + ": erişimdeki kaydırma aynı Tik'te vurmadı");
                bool ev = false; for (int i = 0; i < m.olguN; i++) if (m.olgu[i].tur == Ev.Vurus && m.olgu[i].kim == 0) { ev = true; h += T.Dogru(m.olgu[i].isabet == bek || m.olgu[i].isabet < bek, "tohum " + (5100 + t) + ": anında vuruşun kademesi IsabetOku'dan iyi"); }
                h += T.Dogru(ev, "anında vuruş olayı yok");
                h += T.Dogru(m.top.vy > 0, "anında vuruş topu karşıya göndermedi");
            }
            // Kademe tablosu değişmedi (zamanında, plan anı, uzanmasız): dist 5 → TamOrta, 30 → Iyi, 62 → Kotu (Pro).
            int[] say = new int[3]; int k = 0;
            foreach (float dist in new[] { 5f, 30f, 62f })
            {
                for (uint t = 0; t < 6; t++)
                {
                    var m = Yeni(5200u + t, Yardim.Pro); if (!PlanaKadar(m)) continue;
                    float pT = m.planT; int g = 0; while (m.saat < pT - 1e-4f && g++ < 20000) { m.Guncelle(.002f); m.OlaylariBosalt(); }
                    bool uz; if (!m.Erisim(m.s[0], out uz) || uz) continue;
                    if (m.Kaydir(Orta(dist)) && m.sonKaydirmaVurdu)
                    {
                        // Uyumsuzluk (son anda yetişme) kademeyi yalnız düşürebilir; rahat planda olmaz.
                        Isabet bek = dist < 46 * Mac.TAM_ORTA_PRO ? Isabet.TamOrta : dist <= 46 ? Isabet.Iyi : Isabet.Kotu;
                        if (m.sonKaydirmaIsabet == bek) say[k]++; else h += T.Dogru(false, "zamanında kaydırma dist " + dist + ": " + m.sonKaydirmaIsabet + " (beklenen " + bek + ")");
                    }
                }
                k++;
            }
            Console.WriteLine("  aynı Tik: " + n + " örnek (" + bekleyen + " temas beklemesiyle) · zamanında kademe tam orta " + say[0] + " · iyi " + say[1] + " · kötü " + say[2]);
            h += T.Dogru(n >= 8, "aynı Tik örneği az: " + n);
            h += T.Dogru(say[0] >= 4 && say[1] >= 4 && say[2] >= 4, "kademe örnekleri az");
            return h;
        }

        // 2) ve 3): gerçek maç akışında erişimden k kare önce kaydırma.
        static int Erken()
        {
            int h = 0, ornek = 0, tamponVurus = 0, iskaHemen = 0, bolgeIska = 0; var bekleme = new System.Collections.Generic.List<int>();
            for (uint t = 0; t < 12; t++)
            {
                uint tohum = 5300u + t; var y = Yardim.Pro;   // en dar tampon (80 ms)
                int F = ErisimKaresi(tohum, y); if (F < 14) continue;
                ornek++;
                // k = 1..3 kare (17–50 ms) erken: tampona girer, erişim karesinde (F) vurur, tam orta değil, gösterge "Erken".
                for (int k = 1; k <= 3; k++)
                {
                    Mac m; bool tampon, aninda;
                    int v = KaydirIzle(tohum, y, F - k, Orta(0), out m, out tampon, out aninda);
                    h += T.Dogru(!aninda && tampon, "tohum " + tohum + " k " + k + ": erken kaydırma tampona girmedi (anında " + aninda + ")");
                    // 2026-12-12 temas beklemesi: vuruş erişim karesinde değil, top rakete gelince (en çok ~0,3 sn sonra) çıkar.
                    // 2026-12-12 (tur-2 B1 c): "rakete gelince" artık ekrandaki raketin noktası (gövde + klip ofseti), gövdeye 1,0 m değil.
                    // Arkadan gelen ya da yüksekten inen topta erişim halkası (uzanmada 1,8 m) raketten 2 m'ye kadar uzak: bekleme planlanan
                    // temasa kadar sürebilir (tohum 5305: erişim 1,8 m arkada, raket 0,5 m önde, 21 kare). Sınır artık emniyet süresi
                    // (TEMAS_BEKLE_ENCOK, gerçek zaman); eskiden 20 kare idi ve top gövdenin arkasında çıkıyordu.
                    int sinir = (int)Math.Ceiling(Mac.TEMAS_BEKLE_ENCOK * 60) + 1; if (v >= F) bekleme.Add(v - F);
                    h += T.Dogru(v >= F && v <= F + sinir, "tohum " + tohum + " k " + k + ": tampon erişimden sonra " + sinir + " kare içinde vurmadı (vuruş " + v + ", erişim " + F + ")");
                    if (v == F)
                    {
                        tamponVurus++;
                        h += T.Dogru(m.sonKaydirmaVurdu && m.sonKaydirmaIsabet != Isabet.TamOrta, "tohum " + tohum + ": tampon vuruşu tam orta verdi");
                        h += T.Dogru(m.sonKaydirmaBolge == -1, "tohum " + tohum + ": tampon vuruşunda gösterge 'Erken' değil (bölge " + m.sonKaydirmaBolge + ")");
                    }
                }
                // 12 kare (200 ms) erken: tampondan uzak, hemen ıska, bölge −2.
                {
                    Mac m; bool tampon, aninda; int no0;
                    var e = Yeni(tohum, y); PlanaKadar(e); for (int f = 1; f <= F - 12; f++) { e.Guncelle(DT); e.OlaylariBosalt(); }
                    no0 = e.sonKaydirmaNo; aninda = e.Kaydir(Orta(0)); tampon = e.TamponVar;
                    if (!aninda && !tampon) iskaHemen++;
                    // Cömert ön kontrol (YakindaErisilir) bazen tampona alır; o zaman süre dolunca aynı "Erken" ıska yazılmalı.
                    for (int f = 0; f < 12 && e.TamponVar; f++) { e.Guncelle(DT); e.OlaylariBosalt(); }
                    if (!aninda && !e.TamponVar && e.sonKaydirmaNo == no0 + 1 && !e.sonKaydirmaVurdu && e.sonKaydirmaBolge == -2) bolgeIska++;
                    int v = KaydirIzle(tohum, y, F - 12, Orta(0), out m, out tampon, out aninda);
                    h += T.Dogru(v < 0, "tohum " + tohum + ": 200 ms erken kaydırma yine de vurdu (" + v + ")");
                }
            }
            // Plansız tampon (ortağın topu ya da elle kurulmuş sahne): süre dolunca ıska yazılır.
            {
                var m = new Mac(new MacAyar { tohum = 9, yardim = Yardim.Pro });
                m.faz = Faz.Ralli; m.kural.ServisBasla(1, true); m.kural.servis = false; m.kural.sek = 0; m.kural.gecti = true;
                var a = m.s[0]; a.x = a.tx = 1f; a.y = a.ty = -8f; a.vx = a.vy = 0;
                m.top.Koy(1f, -2f, 1.6f); m.top.vy = -3; m.top.vz = 1;   // 6 m uzakta, yavaş geliyor: 80 ms'de erişime giremez
                int no0 = m.sonKaydirmaNo; bool vurdu = m.Kaydir(Orta(0));
                h += T.Dogru(!vurdu && m.TamponVar && m.sonKaydirmaNo == no0, "plansız erken kaydırma tampona girmedi ya da hemen yazıldı");
                for (int f = 0; f < 6; f++) { m.Guncelle(DT); m.OlaylariBosalt(); }
                h += T.Dogru(!m.TamponVar && m.sonKaydirmaNo == no0 + 1 && !m.sonKaydirmaVurdu && m.TamponDusen == 1, "süresi dolan tampon ıska yazmadı");
            }
            Console.WriteLine("  erken (Pro, 80 ms): örnek " + ornek + " · 1–3 kare erken tampon vuruşu " + tamponVurus + "/" + ornek * 3 + " · 200 ms erken ıska 'Erken' " + bolgeIska + " (tampon beklemeden " + iskaHemen + ")"
                + " · erişimden temasa bekleme kare (60 Hz) en çok " + (bekleme.Count > 0 ? bekleme.Max().ToString() : "—") + " ort " + (bekleme.Count > 0 ? bekleme.Average().ToString("0.0") : "—"));
            h += T.Dogru(ornek >= 6, "erken örneği az: " + ornek);
            h += T.Dogru(bolgeIska == ornek, "200 ms erken kaydırma 'Erken' ıska yazmadı: " + bolgeIska + "/" + ornek);
            return h;
        }

        // Ölçüm: erişimden k kare önce kaydırınca vuruş oranı (k = 0 erişim karesinde, zaten anında vurur).
        static int Tablo()
        {
            int h = 0; Yardim[] Y = { Yardim.Yardimli, Yardim.YariYardimli, Yardim.Pro };
            int[] K = { 0, 2, 4, 5, 6, 7, 8, 10, 14 };
            foreach (var y in Y)
            {
                int[] vur = new int[K.Length]; int ornek = 0;
                for (uint t = 0; t < 12; t++)
                {
                    uint tohum = 5400u + t; int F = ErisimKaresi(tohum, y); if (F < 16) continue; ornek++;
                    for (int i = 0; i < K.Length; i++) { Mac m; bool tp, an; if (KaydirIzle(tohum, y, F - K[i], Orta(20), out m, out tp, out an) >= 0) vur[i]++; }
                }
                string s = "  tampon tablosu " + y + " (" + (Mac.TAMPON_SN[(int)y] * 1000) + " ms, " + ornek + " top): erken ms→vuruş";
                for (int i = 0; i < K.Length; i++) s += " " + (int)Math.Round(K[i] * 1000 / 60f) + ":" + vur[i];
                Console.WriteLine(s);
                h += T.Dogru(ornek == 0 || (vur[0] == ornek && vur[1] == ornek), y + ": erişim karesinde ya da 33 ms erken kaydırma vurmadı");
                h += T.Dogru(vur[K.Length - 1] == 0, y + ": 233 ms erken kaydırma vurdu");
            }
            return h;
        }
    }
}
