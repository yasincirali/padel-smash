// Market sayfası (2026-12-13, padel tur 3 fikir 4; yasin 13 Ara "menu level gelişimi coin kazanımı market customize ekranlarını da
// geliştir"). Yön C sayfa kalıbı: üstte karakter (seçili set üstünde, "Deneme" etiketi), altta tek blok ve TEK birincil eylem.
//  - Setler: birlikte tasarlanmış görünümler, yatay şerit (kart: ad, parça renkleri, nadirlik, fiyat ya da ✓ Sende). Seçilen set
//    karakterin üstünde hemen denenir (Birdie §7.7). Eksik parçalar %20 indirimle tek seferde; sahip olunan parça ücretsiz.
//  - Jeton satırı: jetonun nereden geldiği (maç, günlük hediye, görevler, seviye) ve Bugün katmanına kısa yol. Gerçek parayla jeton
//    paketi henüz yok (StoreKit + App Store Connect ürünleri yasin'de; tur-3.md fikir 6 SONRA): yazı söz vermez.
// Rastgele kutu, süreli teklif, geri sayım yok (Birdie kuralı, tur-3.md 8 ve 10 YAPMA). Sayılar Core/Ilerleme'den.
// HIG: set kartı 168 × ~150 pt, düğme ≥ 48 pt; durum glif + yazıyla (✓ Sende, kilit + "Sv 9"), nadirlik çip yazılı.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        int setSec = -1; ScrollView marketSv; float marketOfset;

        int VarsayilanSet(Ilerleme il) { for (int k = 0; k < Ilerleme.SETLER.Length; k++) if (!il.SetGiyili(k)) return k; return 0; }

        void MarketKur(Ilerleme il)
        {
            var s = sayfa[3]; s.Clear();
            Sabit("pk-sahne", s);
            var sh = Y("pk-sheet", s); sh.AddToClassList("pk-sutun"); altBlok[3] = sh;
            if (setSec < 0 || setSec >= Ilerleme.SETLER.Length) setSec = VarsayilanSet(il);

            // Kısa telefonda (SE) sayfa kısalır ki denenen set oyuncunun üstünde görünsün: kart 128, tek tek fiyat başlık satırında.
            bool sikisik = kisaEkran && F <= 1.15f; int tek = il.SetTekTek(setSec); bool tekYaz = !il.SetSahip(setSec) && tek > il.SetFiyat(setSec);
            var bas = Satir(sh); bas.Add(Yazi("Setler", 17, "pk-kalin")); Sabit("pk-esnek", bas);
            var ind = Yazi(sikisik && tekYaz ? "%" + Ilerleme.SET_INDIRIM + " indirimli, tek tek " + Bin(tek) : "Set olarak %" + Ilerleme.SET_INDIRIM + " indirimli", 13, "pk-soluk", "pk-sag"); ind.style.flexShrink = 1; ind.style.marginLeft = 8; bas.Add(ind);

            if (marketSv != null) marketOfset = marketSv.scrollOffset.x;
            var sv = new ScrollView(ScrollViewMode.Horizontal); sv.AddToClassList("pk-karusel");
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sv.contentContainer.AddToClassList("pk-karusel-ic"); sh.Add(sv); marketSv = sv;
            float kartH = sikisik ? 128 : Mathf.Round(70 + 84 * F); sv.style.height = kartH; sv.style.flexShrink = 0; sv.style.marginTop = 8;
            VisualElement secKart = null;
            for (int k = 0; k < Ilerleme.SETLER.Length; k++)
            {
                var t = Ilerleme.SETLER[k]; int n = k; bool sec = k == setSec;
                var c = Y("pk-set", sv.contentContainer); c.name = t.ad; c.style.height = kartH; if (sec) { c.AddToClassList("pk-set--secili"); secKart = c; }
                var ad = Yazi(t.ad, 15, "pk-kalin"); ad.style.whiteSpace = WhiteSpace.Normal; c.Add(ad);
                // parça renkleri (forma, şort, ayakkabı, raket, aksesuar sırası; saç rengi yok) + parça sayısı yazıyla
                var rr = Sabit("pk-set-renkler", c); int parca = 0, nadir = 0;
                foreach (var sl in Ilerleme.SLOT_SIRA)
                {
                    int id = t.id[(int)sl]; if (id < 0) continue; var e = Ilerleme.Katalog(sl)[id]; parca++; nadir = Mathf.Max(nadir, Ilerleme.Nadirlik(e));
                    if (e.renk != null) { var d = Sabit("pk-set-renk", rr); d.style.backgroundColor = Kit.Hex(e.renk); }
                }
                c.Add(NadirCip(nadir));
                Sabit("pk-esnek", c);
                var du = Satir(c); du.style.marginTop = 8;
                if (il.SetSahip(k)) { var o = Onay(10, false); o.style.marginRight = 8; o.style.marginTop = -3; du.Add(o); du.Add(Yazi(il.SetGiyili(k) ? "Üstünde" : "Sende", 13, "pk-kalin")); }
                else if (il.seviye < Ilerleme.SetKilit(k)) { var kl = Kilit(11); kl.style.marginRight = 4; du.Add(kl); du.Add(Yazi("Sv " + Ilerleme.SetKilit(k), 13, "pk-soluk")); }
                else { du.Add(Jeton(13)); var f = Yazi(Bin(il.SetFiyat(k)), 15, "pk-rakam"); f.style.marginLeft = 4; du.Add(f); var tt = Yazi(parca + " parça", 13, "pk-soluk"); tt.style.marginLeft = 8; du.Add(tt); }
                Bagla(c, () => SetSec(n));
            }
            SeritYeri(sv, secKart, marketOfset);

            // seçili setin satırı: açıklama + "Deneme" etiketi (sahip değilse) + tek tek fiyatı (indirim neye göre, açık)
            var st = Ilerleme.SETLER[setSec]; bool sahip = il.SetSahip(setSec), giyili = il.SetGiyili(setSec);
            var bilgi = Sabit("pk-bilgi", sh);
            var ba = Yazi(st.aciklama, Ara); ba.style.flexShrink = 1; ba.style.whiteSpace = WhiteSpace.Normal; bilgi.Add(ba);
            if (!giyili) { var et = Sabit("pk-etiket", bilgi); et.Add(Yazi("Deneme", 13, "pk-kalin", "pk-orta")); }
            if (tekYaz && !sikisik) { var tl = Yazi("Tek tek " + Bin(tek) + " jeton", Ara, "pk-soluk"); tl.style.marginTop = 4; tl.style.marginBottom = 8; sh.Add(tl); }

            if (giyili) sh.Add(Dugme("Üstünde", null, false, -1, "onay"));
            else if (sahip) sh.Add(Dugme("Seti giy", () => SetGiy(), true));
            else if (il.seviye < Ilerleme.SetKilit(setSec)) sh.Add(Dugme("Sv " + Ilerleme.SetKilit(setSec) + BulunmaEki(Ilerleme.SetKilit(setSec)) + " açılır", null, false, -1, "kilit"));
            else if (il.jeton < il.SetFiyat(setSec)) sh.Add(Dugme("Eksik " + Bin(il.SetFiyat(setSec) - il.jeton) + " jeton", null, false, 0));
            else sh.Add(Dugme("Seti al, " + Bin(il.SetFiyat(setSec)), () => SetAl(), true, 0));

            // jeton nereden gelir: tek satır, dokununca Bugün katmanı (görev ve hediye orada)
            var jr = Y("pk-online", sh); jr.name = "Jeton kazan"; jr.style.marginTop = 12; if (sikisik) jr.style.minHeight = 44;
            var jc = Sabit("pk-esnek", jr);
            jc.Add(Yazi("Jeton kazan", 15, "pk-kalin"));
            var jl = Yazi("Maç, günlük hediye, görevler ve seviye ödülü", Ara, "pk-soluk"); jl.style.whiteSpace = WhiteSpace.Normal; if (!sikisik) jc.Add(jl);
            var ok = OkSekil(true); ok.style.marginLeft = 8; jr.Add(ok);
            Bagla(jr, () => { Titresim.Cal(Hap.Hafif, .3f); KatmanTurAc(1, true); });
            BlokBitir(sh);
        }

        // Nadirlik çipi: 1–3 küçük eşkenar dörtgen + ad (yalnız renk değil); Efsane altın, Nadir buz mavisi çerçeve.
        VisualElement NadirCip(int n)
        {
            var c = Sabit("pk-nadir", null); c.AddToClassList("pk-nadir--" + n); c.style.marginTop = 4;
            for (int i = 0; i < Mathf.Max(1, n); i++)
            {
                var d = Sabit(null, c); d.style.width = 6; d.style.height = 6; d.style.rotate = new Rotate(45); d.style.marginRight = 4;
                d.style.backgroundColor = n >= 3 ? new Color(.83f, .655f, .173f) : n == 2 ? new Color(.5f, .83f, 1f) : new Color(.957f, .945f, .918f);
            }
            c.Add(Yazi(Ilerleme.NadirlikAd(n), 11, "pk-kalin"));
            return c;
        }

        void SetSec(int k)
        {
            if (k == setSec) return;
            setSec = k; Titresim.Cal(Hap.Hafif, .3f);
            if (root.Ilerleme.SetGiyili(k)) root.DenemeBitir(true); else root.DeneSet(k);
            MarketKur(root.Ilerleme);
        }
        void SetGiy()
        {
            root.Ilerleme.SetGiy(setSec); root.Kaydet(); root.DenemeBitir(false); root.GorunumYenile(); kirli = true;
        }
        void SetAl()
        {
            if (!root.Ilerleme.SetAl(setSec)) return;
            root.Kaydet(); root.DenemeBitir(false); root.GorunumYenile();
            Titresim.Cal(Hap.Orta, .7f); MenuSes.Cal(MenuSes.Tur.Odul); root.SahneKlip("jump", .1f); kirli = true;
        }
        // Ekran turu: Market sayfasında belirli set seçili.
        public void TurSet(int k) { setSec = k; kirli = true; if (aktif == 3) { if (root.Ilerleme.SetGiyili(k)) root.DenemeBitir(true); else root.DeneSet(k); } }
    }
}
