// Bugün (günlük hediye + görevler) ve Seviye yolu katmanları (2026-12-13, padel tur 3; yasin 13 Ara "menu level gelişimi coin
// kazanımı market customize ekranlarını da geliştir"; karar tablosu /mnt/project-files/padel/arge/tur-3.md fikir 1, 2, 3).
// İkisi de Kariyer haritasıyla aynı tam ekran katmanı kullanır (katman: 0 kariyer, 1 bugün, 2 seviye yolu): geri düğmesi, sol
// kenardan kaydırma, Android geri aynı yerden. Yön C dili: dev rakam, skor tabelası pipleri, tek birincil eylem (limon "Oyna").
// Ödül alma üç kanal: jeton sayacı (görsel), MenuSes.Odul (ses), Hap.Orta (titreşim). Sayılar Core/Gunluk ve Core/Ilerleme'den.
// HIG: satırlar ≥ 56 pt, "Al" düğmeleri ≥ 48 pt; durum hiçbir yerde yalnız renkle değil (glif + yazı: ✓ Alındı, kilit, "3 / 6").
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        int katman;   // açık katmanın türü (kariyerAcik true iken): 0 Kariyer, 1 Bugün, 2 Seviye yolu, 3 Vuruşlar (MenuRehber.cs), 4 Ayarlar (MenuAyar.cs)

        // Oyna sayfasındaki "Bugün" kartı: görev durumu + hediye/ödül hazır işareti; dokununca Bugün katmanı.
        void BugunKart(VisualElement alt, bool yarim = false)
        {
            var g = root.Gunluk; int gun = root.Gun; int bitti = 0;
            for (int i = 0; i < Gunluk.GOREV_N; i++) if (g.Tamam(i)) bitti++;
            bool hediye = g.HediyeHazir(gun); int hazir = g.HazirOdulSayisi + (hediye ? 1 : 0);
            var kart = Y("pk-cam", alt); kart.AddToClassList("pk-kart"); if (yarim) { kart.AddToClassList("pk-kart--yarim"); kart.style.marginRight = 12; } kart.name = "Bugün";
            var sol = Sabit("pk-esnek", kart);
            if (yarim) { sol.Add(Yazi("Bugün", 17, "pk-kalin")); sol.Add(Yazi("Görev " + bitti + " / " + Gunluk.GOREV_N, 13, "pk-soluk")); }
            else { sol.Add(Yazi("Bugün", 13, "pk-soluk")); sol.Add(Yazi("Görevler " + bitti + "\u00a0/\u00a0" + Gunluk.GOREV_N, 17, "pk-kalin")); }
            if (yarim) { if (hazir > 0) sol.Add(Yazi(hazir + " ödül hazır", 13, "pk-kalin")); }
            else if (hazir > 0)
            {
                var r = Satir(sol); r.style.marginTop = 4; r.Add(Jeton(14)); var l = Yazi(hediye && g.HazirOdulSayisi == 0 ? "Günlük hediye hazır" : hazir + " ödül alınmayı bekliyor", Ara, "pk-kalin"); l.style.marginLeft = 8; l.style.flexShrink = 1; r.Add(l);
            }
            else { var l = Yazi("Yarın yeni görevler", Ara, "pk-soluk"); l.style.marginTop = 4; sol.Add(l); }
            if (!yarim)
            {
                var sag = Sabit(null, kart); sag.style.alignItems = Align.Center; sag.style.marginLeft = 8; sag.style.flexShrink = 0;
                sag.Add(Pipler(bitti, Gunluk.GOREV_N));
            }
            var ok = OkSekil(true); ok.style.marginLeft = 12; ok.style.marginRight = 8; kart.Add(ok);
            Bagla(kart, () => { Titresim.Cal(Hap.Hafif, .3f); KatmanTurAc(1, true); });
        }

        void KatmanTurAc(int tur, bool anim)
        {
            if (root.Ilerleme == null) return;
            katman = tur; kariyerAcik = true; KariyerKur(root.Ilerleme); KatmanAc(kariyerKatman, anim);
        }
        public void TurKatman(int tur) { if (tur < 0) KariyerKapat(false); else KatmanTurAc(tur, false); }

        void KatmanBaslik(string ad, string sag)
        {
            var bas = Sabit("pk-baslik", kariyerKatman); bas.AddToClassList("pk-sutun");
            bas.Add(GeriDugme(() => KariyerKapat(true)));
            var bl = Yazi(ad, 22, "pk-kalin"); bl.style.marginLeft = 12; bl.style.flexGrow = 1; bl.style.flexShrink = 1; bas.Add(bl);
            if (sag != null) bas.Add(Yazi(sag, 13, "pk-soluk", "pk-sag"));
        }
        ScrollView KatmanKaydirma()
        {
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("pk-yol");
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            kariyerKatman.Add(sv); sv.contentContainer.AddToClassList("pk-yol-ic"); sv.contentContainer.AddToClassList("pk-sutun");
            return sv;
        }
        // birincil: katmanın işi Oyna mı? Bugün'de alınacak hediye varken birincil odur, Oyna ikincile iner (ekranda tek limon düğme).
        void KatmanOyna(bool birincil = true)
        {
            var alt = Sabit("pk-alt", kariyerKatman); alt.AddToClassList("pk-sutun"); alt.style.paddingTop = 8;
            if (birincil) alt.Add(Dugme("Oyna", () => { KariyerKapat(false); root.Oyna(); }, true));
            else alt.Add(Ikincil("Oyna", () => { KariyerKapat(false); root.Oyna(); }));
        }
        void OdulAlindi()
        {
            MenuSes.Cal(MenuSes.Tur.Odul); Titresim.Cal(Hap.Orta, .6f);
            kirli = true;   // üst şeritteki jeton ve katman yeniden kurulur (veri değişti)
        }

        // ---------------- Bugün ----------------
        void GunlukKur(Ilerleme il)
        {
            var g = root.Gunluk; int gun = root.Gun;
            KatmanBaslik("Bugün", Bin(il.jeton) + " jeton");
            var ic = KatmanKaydirma().contentContainer;

            // Günlük hediye: yedi hücre (Gün 1–7), alınanlar ✓, sıradaki çerçeveli. Gün kaçırmak sıfırlamaz (yazı bunu söyler).
            ic.Add(Yazi("Günlük hediye", 17, "pk-kalin"));
            int adet = Mathf.Max(1, g.HediyeSayi(gun));   // 2026-12-31: bekleyen hediyeler (en çok üç) tek dokunuşta
            var not = Yazi(adet > 1 ? "Bekleyen hediyelerin tek dokunuşta senin." : "Her gün bir hediye. Gelemezsen hediyen üç güne kadar bekler.", 15, "pk-soluk"); not.style.marginTop = 4; not.style.whiteSpace = WhiteSpace.Normal; ic.Add(not);
            bool hazir = g.HediyeHazir(gun); int sira = g.SiradakiHediye;   // alınan bugünse sıra bir ilerlemiş durumda
            int bugunAlinan = hazir ? -1 : (sira + Gunluk.HEDIYE.Length - 1) % Gunluk.HEDIYE.Length;
            var serit = Satir(ic); serit.AddToClassList("pk-hediye-serit"); serit.style.marginTop = 8; serit.style.justifyContent = F > 1.15f ? Justify.FlexStart : Justify.SpaceBetween;
            for (int i = 0; i < Gunluk.HEDIYE.Length; i++)
            {
                bool siradaki = hazir && (i - sira + Gunluk.HEDIYE.Length) % Gunluk.HEDIYE.Length < adet, alindi = !siradaki && (hazir ? i < sira : i <= bugunAlinan);
                var h = Sabit("pk-hediye", serit); if (siradaki) h.AddToClassList("pk-hediye--sira"); if (alindi) h.AddToClassList("pk-hediye--alindi");
                h.Add(Yazi("Gün " + (i + 1), 11, "pk-soluk", "pk-orta"));
                if (alindi) { var o = Onay(13, false); o.style.alignSelf = Align.Center; o.style.marginTop = 4; h.Add(o); }
                else { var j = Jeton(14); j.style.alignSelf = Align.Center; j.style.marginTop = 4; h.Add(j); }
                h.Add(Yazi(Gunluk.HEDIYE[i].ToString(), 13, "pk-rakam", "pk-orta"));
            }
            Bosluk(ic, 12);
            if (hazir) { var d = Dugme((adet > 1 ? "Hediyeleri al: +" : "Hediyeyi al: +") + g.HediyeToplam(gun) + " jeton", () => { if (root.HediyeAl() > 0) OdulAlindi(); }, true); ic.Add(d); }
            else { var l = Yazi("Bugünkü hediye alındı. Yarın: +" + Gunluk.HEDIYE[sira] + " jeton", 15, "pk-soluk"); l.style.whiteSpace = WhiteSpace.Normal; ic.Add(l); }

            Sabit("pk-cizgi", ic).style.marginTop = 16;
            ic.Add(Yazi("Görevler", 17, "pk-kalin"));
            var gn = Yazi(g.YeniGorevVar ? "Maçta yaptıkların sayılır. Ödülünü aldıkça yeni görev gelir." : "Her gün üç yeni görev. Maçta yaptıkların sayılır.", 15, "pk-soluk"); gn.style.marginTop = 4; gn.style.whiteSpace = WhiteSpace.Normal; ic.Add(gn);
            // Önceki günlerden kalan ödül (2026-12-31, manifesto kural 2): bitirilmiş görevin jetonu alınana kadar burada bekler. Bugünün
            // görevleriyle aynı satır kalıbı; tek düğme hepsini alır. Yazı neyin beklediğini söyler, geç kalındığını söylemez.
            if (g.BekleyenJeton > 0)
            {
                var br = Sabit("pk-gorev", ic); var bs = Sabit("pk-esnek", br);
                var ba = Yazi("Bekleyen ödül", 17, "pk-kalin"); ba.style.whiteSpace = WhiteSpace.Normal; bs.Add(ba);
                var bn = Yazi(g.BekleyenGorev + " görevi daha önce bitirdin.", 13, "pk-soluk"); bn.style.marginTop = 4; bn.style.whiteSpace = WhiteSpace.Normal; bs.Add(bn);
                var bg = Sabit(null, br); bg.style.marginLeft = 12; bg.style.flexShrink = 0; bg.style.justifyContent = Justify.Center;
                var bd = Ikincil("Al +" + Bin(g.BekleyenJeton), () => { if (root.BekleyeniAl() > 0) OdulAlindi(); }); bd.style.minWidth = 96; bg.Add(bd);
            }
            for (int i = 0; i < Gunluk.GOREV_N; i++)
            {
                var t = g.Gorev(i); int d = g.Durum(i); bool tamam = g.Tamam(i), alindi = g.Alindi(i); int n = i;
                var r = Sabit("pk-gorev", ic);
                var sol = Sabit("pk-esnek", r);
                var ad = Yazi(t.ad, 17, "pk-kalin"); ad.style.whiteSpace = WhiteSpace.Normal; sol.Add(ad);
                var pr = Satir(sol); pr.style.marginTop = 8;
                var iz = Sabit("pk-xp-iz", pr); iz.style.height = 6; iz.style.flexGrow = 1; iz.style.marginTop = 0; Yuvarla(iz, 3);
                XpOlcek(Sabit("pk-xp-dolu", iz), d / (float)Mathf.Max(1, t.hedef));
                var sy = Yazi(d + " / " + t.hedef, 13, "pk-rakam"); sy.style.marginLeft = 8; sy.style.minWidth = 40; pr.Add(sy);
                var sag = Sabit(null, r); sag.style.marginLeft = 12; sag.style.flexShrink = 0; sag.style.justifyContent = Justify.Center;
                if (alindi) { var a = Satir(sag); var o = Onay(13, false); o.style.marginRight = 8; o.style.marginTop = -3; a.Add(o); a.Add(Yazi("Alındı", 13, "pk-soluk")); }
                else if (tamam) { var b = Ikincil("Al +" + t.odul, () => { if (root.GorevAl(n) > 0) OdulAlindi(); }); b.style.minWidth = 96; sag.Add(b); }
                else { var a = Satir(sag); a.Add(Jeton(14)); var l = Yazi("+" + t.odul, 15, "pk-rakam"); l.style.marginLeft = 4; a.Add(l); }
            }
            KatmanOyna(!hazir);
        }

        // ---------------- Seviye yolu ----------------
        // Geçerli seviye (✓) ve sonraki 7 seviye: düğüm (✓ / sayı / kilit), jeton ödülü, o seviyede açılan eşyalar.
        // Eşya adı + slot ("Buz mavisi raket") ki oyuncu neyin geldiğini bilsin; fiyat Karakter sayfasında.
        void SeviyeKur(Ilerleme il)
        {
            KatmanBaslik("Seviye yolu", "Sv " + il.seviye);
            var sv = KatmanKaydirma(); var ic = sv.contentContainer;
            int bas = Mathf.Max(2, il.seviye), son = bas + 7; VisualElement simdiSatir = null;
            for (int k = bas; k <= son; k++)
            {
                bool gecti = k <= il.seviye, sonraki = k == il.seviye + 1;
                var r = Sabit("pk-yol-satir", ic);
                var sol = Sabit("pk-yol-sol", r);
                var c1 = Sabit("pk-yol-cizgi", sol); c1.style.flexGrow = 0; c1.style.height = 6;
                var du = Sabit("pk-dugum", sol);
                if (gecti) { du.AddToClassList("pk-dugum--gecti"); var o = Onay(13, true); o.style.marginTop = -4; du.Add(o); }
                else if (sonraki) { du.AddToClassList("pk-dugum--simdi"); du.Add(Yazi(k.ToString(), 17, "pk-rakam", "pk-koyu")); }
                else { du.AddToClassList("pk-dugum--kilit"); du.Add(Kilit(13)); }
                var c2 = Sabit("pk-yol-cizgi", sol); if (k == son) c2.AddToClassList("pk-yol-cizgi--bos");

                var gv = Sabit("pk-yol-govde", r); if (sonraki) { gv.AddToClassList("pk-yol-govde--simdi"); simdiSatir = r; }
                var ub = Satir(gv);
                ub.Add(Yazi("Seviye " + k, 17, "pk-kalin"));
                if (sonraki) { Sabit("pk-esnek", ub); var et = Sabit("pk-etiket", ub); et.Add(Yazi("Sıradaki", 13, "pk-kalin", "pk-orta")); }
                else if (gecti) { Sabit("pk-esnek", ub); ub.Add(Yazi("Alındı", 13, "pk-soluk")); }
                var jr = Satir(gv); jr.style.marginTop = 4; jr.Add(Jeton(14)); var jl = Yazi("+" + Ilerleme.SeviyeOdul(k) + " jeton", 15, "pk-rakam"); jl.style.marginLeft = 8; jr.Add(jl);
                int an = Ilerleme.AcilanSayisi(k);
                for (int a = 0; a < an; a++)
                {
                    var e = Ilerleme.Acilan(k, a);
                    var er = Satir(gv); er.style.marginTop = 4;
                    var l = Yazi((gecti ? "Açıldı: " : "Açılır: ") + e.ad + " (" + Ilerleme.SlotAd(e.slot).ToLowerInvariant() + ")", Ara, gecti ? "pk-soluk" : null); l.style.flexShrink = 1; l.style.whiteSpace = WhiteSpace.Normal; er.Add(l);
                }
                if (sonraki)
                {
                    var pr = Satir(gv); pr.style.marginTop = 8;
                    var iz = Sabit("pk-xp-iz", pr); iz.style.height = 6; iz.style.flexGrow = 1; iz.style.marginTop = 0; Yuvarla(iz, 3);
                    XpOlcek(Sabit("pk-xp-dolu", iz), il.xp / (float)Mathf.Max(1, il.XpHedef));
                    var x = Yazi(Bin(il.xp) + " / " + Bin(il.XpHedef) + " xp", 13, "pk-soluk"); x.style.marginLeft = 8; pr.Add(x);
                }
            }
            if (simdiSatir != null)
            {
                var hedef = simdiSatir; EventCallback<GeometryChangedEvent> cb = null;
                cb = ev => { hedef.UnregisterCallback(cb); if (sv.panel != null) sv.ScrollTo(hedef); };
                hedef.RegisterCallback(cb);
            }
            KatmanOyna();
        }
    }
}
