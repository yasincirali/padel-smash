// Menü sayfaları (2026-12-10 yön C "Maç kartı"; 2026-12-11 sahne + cam yeniden kurulumu, tur-1 fikir 8, 9, 10, 11).
// Her sayfa: üstte karakterin boşluğu (sahne), altta tek blok ve TEK birincil eylem (limon). Ağaç yalnız veri değişince kurulur
// (HepsiniKur); karede iş yok (maç sonu sayacı hariç: önbellekli dize, yalnız sayı değişince).
//  - Oyna: kariyer kartı (basamak, sıradaki rakiplerin zorluğu, kort; dev "2/3" galibiyet rakamı; dokununca Kariyer haritası),
//    "Oyna", çevrim içi tek satır "Yakında" (basılamaz, rehber A9; "yakında" iki ayrı pasif düğme bozuk görünüyordu).
//    Sahneye dokunmak karakterin kısa bir vuruş oynamasıdır (Birdie "Sevinci oynat" kalıbı; süs, bilgi taşımaz).
//  - Karakter: alt sayfada slot rayı (Saç, Kıyafet, Raket, Aksesuar), yatay eşya şeridi (örnek + ad + durum: ✓ Giyili, Sende,
//    jeton + fiyat, kilit + "Sv N"), seçili eşyanın satırı ve tek düğme (Giy / Satın al / nedenli pasif). Seçilen eşya karakterin
//    üstünde hemen görünür (deneme; sahip olunmayan eşyada "Deneme" etiketi, Birdie §7.7); sayfadan çıkınca geri alınır.
//    Slota göre kamera yaklaşır (saç: göğüsten yukarı, aksesuar: belden yukarı; Birdie Dolap 19 Kas kalıbı).
//  - Yetenekler: alt sayfada beş yetenek şeridi, yön C'nin dev seviye rakamı "2 / 5", etki satırı, açıklama, "Yükselt, 3 puan";
//    yetenek seçilince ve yükseltilince karakter o vuruşu bir kez oynar (servis, smaç, víbora, cam çıkışı, split adımı).
//  - Kariyer haritası (katman): yedi basamak yukarıdan aşağı yol (okuma ve ekran okuyucu sırası basamak sırası, Birdie Kariyer A
//    notu); düğüm glifi (✓ geçildi, sayı şimdi, kilit) + yazı; kort rengi çipi; alt tek "Oyna".
//  - Maç sonu: alt sayfa; "Kazandın/Kaybettin" dev yazı, skor, ödüller sayarak gelir (hareketi azaltta anında), seviye çubuğu dolar,
//    basamak ilerlemesi; birincil "Devam", ikincil "Tekrar oyna".
// Sayılar (ödül, fiyat, bonus, basamak) Core/Ilerleme'den; burada sabit sayı yok. Rakip adı Core'da yok: zorluk adı rakip becerisinden.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        Slot slotSec = Slot.Kiyafet; int esyaSec = -1; int yetSec;
        MacOdul sonOdul; string sonSkor = ""; bool odulVar;
        ScrollView karuselSv; float karuselOfset; Slot karuselSlot = (Slot)(-1);
        VisualElement sonucSheet;

        void HepsiniKur()
        {
            var il = root.Ilerleme; if (il == null) return;
            if (esyaSec < 0) esyaSec = il.Giyili(slotSec);
            UstKur(il); OynaKur(il); KarakterKur(il); YetenekKur(il); MarketKur(il);
            if (kariyerAcik) KariyerKur(il);
            if (root.Durum == GameRoot.EkranDurum.Sonuc) SonucKur(il);
            for (int i = 0; i < SAYFA_N; i++) sekmeYazi[i].style.fontSize = Mathf.Max(12f, Mathf.Round(12 * K));
        }

        // ---------------- Üst şerit ----------------
        // Seviye hapı: "Sv 7" + xp çubuğu (dolu uzunluk = şekil; renk değil). Jeton ve yetenek puanı hapları glifle ayrılır (daire ↔
        // eşkenar dörtgen). Haplar bilgi; basılamaz (dokunulabilir öğe bütçesi Birdie §7.3, Oyna'da 5 öğe).
        void UstKur(Ilerleme il)
        {
            ust.Clear(); var ic = Satir(ust); ic.AddToClassList("pk-sutun");
            // 2026-12-13 (tur 3): seviye hapı dokunulur, Seviye yolu katmanını açar (sıradaki ödüller ve açılan eşyalar). Jeton ve
            // puan hapları bilgi olarak kalır.
            var sv = Y("pk-hap", ic); sv.AddToClassList("pk-hap--seviye"); sv.style.paddingLeft = 12; sv.name = "Seviye yolu";
            Bagla(sv, () => { Titresim.Cal(Hap.Hafif, .3f); KatmanTurAc(2, true); });
            var svk = Sabit(null, sv);
            svk.Add(Yazi("Sv " + il.seviye, 16, "pk-rakam"));
            var iz = Sabit("pk-xp-iz", svk); iz.style.width = Mathf.Round(62 * K);
            var dolu = Sabit("pk-xp-dolu", iz); XpOlcek(dolu, il.xp / (float)Mathf.Max(1, il.XpHedef));
            Sabit("pk-esnek", ic);
            var jh = Sabit("pk-hap", ic); jh.Add(Jeton(16)); jh.Add(Yazi(Bin(il.jeton), 15, "pk-rakam"));
            var ph = Sabit("pk-hap", ic); ph.Add(Puan(16)); ph.Add(Yazi(Bin(il.yetenekPuan), 15, "pk-rakam"));
        }
        static void XpOlcek(VisualElement dolu, float f)
        {
            dolu.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(50), 0);
            dolu.style.scale = new Scale(new Vector3(Mathf.Clamp01(f), 1, 1));
        }

        // ---------------- Oyna ----------------
        static readonly string[] DOKUN_KLIP = { "p_bandeja", "p_remate", "p_volea", "p_vibora" };
        int dokunN;

        void OynaKur(Ilerleme il)
        {
            var s = sayfa[0]; s.Clear();
            var sahne = Y("pk-sahne", s); sahne.name = "Oyuncun";
            Bagla(sahne, () => { if (!root.SahneKlipOynuyor) { root.SahneKlip(DOKUN_KLIP[dokunN++ % DOKUN_KLIP.Length]); Titresim.Cal(Hap.Hafif, .3f); } });
            var alt = Sabit("pk-alt", s); alt.AddToClassList("pk-sutun"); altBlok[0] = alt;

            // kariyer kartı: sol sütun bilgi, sağda yön C'nin skor tabelası rakamı, en sağda ›
            int b = il.basamak, n = Ilerleme.BasamakSayisi, hedef = Ilerleme.BasamakGalibiyet(b); bool son = b >= n - 1;
            var kart = Y("pk-cam", alt); kart.AddToClassList("pk-kart"); kart.name = "Kariyer haritası";
            var sol = Sabit("pk-esnek", kart);
            sol.Add(Yazi("Kariyer, basamak " + (b + 1) + " / " + n, 13, "pk-soluk"));
            sol.Add(Yazi(Ilerleme.BasamakAd(b), 22, "pk-kalin"));
            Bosluk(sol, 4);
            var r1 = Satir(sol); r1.Add(Sabit("pk-nokta", null)); r1[0].AddToClassList("pk-nokta--rakip");
            var rl = Yazi("Sıradaki rakipler: " + Zorluk(Ilerleme.BasamakRakip(b)), 13); rl.style.flexShrink = 1; r1.Add(rl);
            var r2 = Satir(sol); r2.style.marginTop = 2; r2.Add(KortCip(Ilerleme.BasamakKort(b)));
            var kl = Yazi("Kort: " + Tema.Ad(Ilerleme.BasamakKort(b)), 13); kl.style.flexShrink = 1; r2.Add(kl);
            // galibiyet serisi (2026-12-13, arcade): 2 ve üstünde kartta bir satır; seri kaybedilen maçta sıfırlanır (Core Ilerleme).
            if (il.galSeri >= 2) { var gs = Yazi(il.galSeri + " maçtır kazanıyorsun", 13, "pk-kalin"); gs.style.marginTop = 2; gs.style.flexShrink = 1; sol.Add(gs); }
            var sag = Sabit(null, kart); sag.style.alignItems = Align.Center; sag.style.marginLeft = 8; sag.style.flexShrink = 0;
            if (son) { sag.Add(Yazi(Bin(il.BasamakIlerleme), 34, "pk-rakam", "pk-orta")); sag.Add(Yazi("galibiyet", 12, "pk-soluk", "pk-orta")); }
            else { sag.Add(Yazi(Mathf.Min(il.BasamakIlerleme, hedef) + "/" + hedef, 34, "pk-rakam", "pk-orta")); sag.Add(Yazi("galibiyet", 12, "pk-soluk", "pk-orta")); }
            var ok = OkSekil(true); ok.style.marginLeft = 10; ok.style.marginRight = 6; kart.Add(ok);
            Bagla(kart, () => { Titresim.Cal(Hap.Hafif, .3f); KariyerAc(true); });

            BugunKart(alt);
            RehberKart(alt);   // 2026-12-13: vuruş rehberi (MenuRehber.cs)
            // 2026-12-13 (arcade, menü): "Oyna" yavaşça nefes alır (%3,5 büyüyüp küçülür, 0,95 sn): sayfanın tek birincil eylemi
            // gözü çeker. Kap ölçeklenir, düğmenin kendi basış ölçeği aynen kalır. Hareketi azaltta zamanlayıcı kurulmaz, USS de sıfırlar.
            var nabiz = Sabit("pk-nabiz", alt); nabiz.Add(Dugme("Oyna", () => root.Oyna(), true));
            if (!HareketAzalt) nabiz.schedule.Execute(() => nabiz.ToggleInClassList("pk-nabiz--acik")).Every(950).StartingIn(600);

            // çevrim içi: tek bilgi satırı, basılamaz (rehber A9); ne geleceğini söyler, bozuk düğme gibi durmaz
            var on = Sabit("pk-online", alt);
            var oc = Sabit("pk-esnek", on);
            oc.Add(Yazi("Online maçlar", 15, "pk-kalin"));
            oc.Add(Yazi("Arkadaşınla aynı takım ya da dört arkadaş", 12, "pk-soluk"));
            var et = Sabit("pk-etiket", on); et.Add(Yazi("Yakında", 12, "pk-kalin", "pk-orta"));
        }

        // ---------------- Karakter ----------------
        void KarakterKur(Ilerleme il)
        {
            var s = sayfa[1]; s.Clear();
            Sabit("pk-sahne", s);
            var sh = Y("pk-sheet", s); sh.AddToClassList("pk-sutun"); altBlok[1] = sh;
            var kat = Ilerleme.Katalog(slotSec); esyaSec = Mathf.Clamp(esyaSec, 0, kat.Length - 1);

            // slot rayı: altı segment, genişlik yazıyla orantılı (2026-12-13: şort ve ayakkabı eklendi; baştan ayağa sıra Ilerleme.SLOT_SIRA), seçili limon
            // dolgu + kalın yazı. Altı yazı dar telefonda 12 pt'ye iner; ekran turu yazi_tasma ile denetlenir.
            var ray = Sabit("pk-segmentler", sh);
            foreach (var sl in Ilerleme.SLOT_SIRA)
            {
                var n = sl; bool sec = sl == slotSec;
                var g = Y("pk-segment", ray); if (sec) g.AddToClassList("pk-segment--secili"); g.name = Ilerleme.SlotAd(sl);
                var gy = Yazi(Ilerleme.SlotAd(sl), 12, sec ? "pk-kalin" : null, "pk-orta"); g.Add(gy);
                Bagla(g, () => SlotDegis(n));
            }

            // eşya şeridi (yatay kaydırma): şerit yeniden kurulsa da kaydırma yeri korunur, seçili kart görünür alana getirilir
            if (karuselSv != null && karuselSlot == slotSec) karuselOfset = karuselSv.scrollOffset.x; else karuselOfset = 0;
            var sv = new ScrollView(ScrollViewMode.Horizontal); sv.AddToClassList("pk-karusel");
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sv.contentContainer.AddToClassList("pk-karusel-ic"); sh.Add(sv); karuselSv = sv; karuselSlot = slotSec;
            // sabit yükseklik: yatay ScrollView'un içerik kabı sürümden sürüme mutlak konumlu olabiliyor (yükseklik 0'a çökmesin);
            // kart içi: örnek 34 + iki satır ad + durum satırı, yazı K ile büyüdüğü için kart da büyür
            float kartH = Mathf.Round(124 * Mathf.Max(1f, K)); sv.style.height = kartH + 4; sv.style.flexShrink = 0;
            VisualElement secKart = null;
            for (int i = 0; i < kat.Length; i++)
            {
                var e = kat[i]; int id = e.id; bool sec = i == esyaSec;
                var c = Y("pk-esya", sv.contentContainer); if (sec) { c.AddToClassList("pk-esya--secili"); secKart = c; } c.name = e.ad; c.style.height = kartH;
                var orn = Sabit("pk-ornek", c);
                if (e.renk != null) orn.style.backgroundColor = Kit.Hex(e.renk);
                else if (slotSec == Slot.Sac) orn.Add(Kisi(18));   // saçın rengi görünümde, eşyada değil: kişi glifi
                if (slotSec == Slot.Ayakkabi && e.anahtar != null && e.anahtar.StartsWith("#")) { var pn = Sabit(null, orn); pn.style.position = Position.Absolute; pn.style.left = 0; pn.style.right = 0; pn.style.bottom = 0; pn.style.height = Length.Percent(38); pn.style.backgroundColor = Kit.Hex(e.anahtar); }   // ayakkabı: saya + panel
                var ad = Yazi(e.ad, 13, "pk-kalin", "pk-orta"); ad.style.maxWidth = Length.Percent(100); c.Add(ad);
                var du = Sabit("pk-esya-durum", c);
                if (il.Giyili(slotSec) == id) { var o = Onay(10, false); o.style.marginRight = 6; o.style.marginTop = -3; du.Add(o); du.Add(Yazi("Giyili", 12, "pk-kalin")); }
                else if (il.Sahip(slotSec, id)) du.Add(Yazi("Sende", 12, "pk-soluk"));
                else if (il.seviye < e.kilitSeviye) { var k = Kilit(11); k.style.marginRight = 5; du.Add(k); du.Add(Yazi("Sv " + e.kilitSeviye, 12, "pk-soluk")); }
                else { du.Add(Jeton(12)); du.Add(Yazi(Bin(e.fiyat), 12, "pk-kalin")); }
                Bagla(c, () => EsyaSec(id));
            }
            if (secKart != null)
            {
                var hedef = secKart; float ofs = karuselOfset; EventCallback<GeometryChangedEvent> cb = null;
                cb = ev => { hedef.UnregisterCallback(cb); if (sv.panel == null) return; sv.scrollOffset = new Vector2(ofs, 0); sv.ScrollTo(hedef); };
                hedef.RegisterCallback(cb);
            }

            // seçili eşyanın satırı: ad + durum cümlesi; deneme açıkça yazar
            var se = kat[esyaSec]; bool sahip = il.Sahip(slotSec, se.id), giyili = il.Giyili(slotSec) == se.id;
            var bilgi = Sabit("pk-bilgi", sh);
            var bad = Yazi(se.ad, 17, "pk-kalin"); bad.style.flexShrink = 1; bilgi.Add(bad);
            if (!sahip) { var et = Sabit("pk-etiket", bilgi); et.Add(Yazi("Deneme", 12, "pk-kalin", "pk-orta")); }
            Sabit("pk-esnek", bilgi);
            var dl = Yazi(giyili ? "Üstünde" : sahip ? "Dolabında" : il.seviye < se.kilitSeviye ? "Sv " + se.kilitSeviye + BulunmaEki(se.kilitSeviye) + " açılır" : Bin(se.fiyat) + " jeton", 13, "pk-soluk", "pk-sag");
            dl.style.flexShrink = 1; dl.style.marginLeft = 8; bilgi.Add(dl);

            // birincil: seçili eşyanın durumuna göre; olmuyorsa nedenini söyleyen pasif düğme
            if (giyili) sh.Add(Dugme("Giyili", null, false, -1, "onay"));
            else if (sahip) sh.Add(Dugme("Giy", () => Giy(se.id), true));
            else if (il.seviye < se.kilitSeviye) sh.Add(Dugme("Sv " + se.kilitSeviye + BulunmaEki(se.kilitSeviye) + " açılır", null, false, -1, "kilit"));
            else if (il.jeton < se.fiyat) sh.Add(Dugme("Eksik " + Bin(se.fiyat - il.jeton) + " jeton", null, false, 0));
            else sh.Add(Dugme("Satın al, " + Bin(se.fiyat), () => SatinAl(se.id), true, 0));
        }

        void SlotDegis(Slot s)
        {
            if (s == slotSec) return;
            root.DenemeBitir(true); slotSec = s; esyaSec = root.Ilerleme.Giyili(slotSec);
            Titresim.Cal(Hap.Hafif, .3f); KarakterKur(root.Ilerleme);
        }
        void EsyaSec(int id)
        {
            if (id == esyaSec) return;
            esyaSec = id; Titresim.Cal(Hap.Hafif, .3f);
            root.Dene(slotSec, id); KarakterKur(root.Ilerleme);
        }
        void Giy(int id)
        {
            if (!root.Ilerleme.Giy(slotSec, id)) return;
            root.Kaydet(); root.DenemeBitir(false); root.GorunumYenile(); kirli = true;
        }
        void SatinAl(int id)
        {
            if (!root.Ilerleme.SatinAl(slotSec, id)) return;   // SatinAl giydirir (Core)
            root.Kaydet(); root.DenemeBitir(false); root.GorunumYenile();
            Titresim.Cal(Hap.Orta, .7f); MenuSes.Cal(MenuSes.Tur.Odul); root.SahneKlip("jump", .1f); kirli = true;
        }

        // Ekran turu: belirli bir slot ve eşya seçili Karakter sayfası (deneme sayfa açılınca uygulanır, SayfaAc).
        public void TurSec(Slot s, int esya) { slotSec = s; esyaSec = esya; kirli = true; if (aktif == 1) root.Dene(s, esya); }
        public void TurYetenek(int y) { yetSec = Mathf.Clamp(y, 0, Ilerleme.YETENEK_N - 1); kirli = true; }

        // ---------------- Yetenekler ----------------
        static string YetenekKlip(int y)
        {
            switch ((Yetenek)y)
            {
                case Yetenek.Servis: return "p_servis";
                case Yetenek.Smac: return "p_remate";
                case Yetenek.Kesik: return "p_vibora";
                case Yetenek.Cam: return "p_salida";
                default: return "split";
            }
        }

        void YetenekKur(Ilerleme il)
        {
            var s = sayfa[2]; s.Clear();
            Sabit("pk-sahne", s);
            var sh = Y("pk-sheet", s); sh.AddToClassList("pk-sutun"); altBlok[2] = sh;
            var y = (Yetenek)yetSec; int sv = il.YetenekSeviye(y), bedel = il.Bedel(y);

            // beş yetenek: seviye rakamı + ad; seçili kalın + limon alt çizgi
            var kol = Sabit("pk-kolonlar", sh);
            for (int i = 0; i < Ilerleme.YETENEK_N; i++)
            {
                int n = i; bool sec = i == yetSec;
                var c = Y("pk-kolon", kol); if (sec) c.AddToClassList("pk-kolon--secili"); c.name = Ilerleme.YetenekAd((Yetenek)i);
                c.Add(Yazi(il.YetenekSeviye((Yetenek)i).ToString(), 18, "pk-rakam", "pk-orta"));
                c.Add(Yazi(Ilerleme.YetenekAd((Yetenek)i), 12, sec ? "pk-kalin" : "pk-soluk", "pk-orta"));
                Bagla(c, () => YetenekSec(n));
            }

            // yön C: dev seviye rakamı, yanında ad, etki ve seviye şeridi
            var sr = Satir(sh); sr.style.alignItems = Align.Center; sr.style.marginTop = 4;
            var rk = Satir(sr); rk.style.alignItems = Align.FlexEnd; rk.style.flexShrink = 0;
            rk.Add(Yazi(sv.ToString(), 76, "pk-rakam"));
            var bes = Yazi("/" + Ilerleme.SEVIYE_MAX, 24, "pk-rakam", "pk-soluk"); bes.style.paddingBottom = Mathf.Round(12 * K); bes.style.marginLeft = 2; rk.Add(bes);
            var sag = Sabit("pk-esnek", sr); sag.style.paddingLeft = 14;
            sag.Add(Yazi(Ilerleme.YetenekAd(y), 22, "pk-kalin"));
            sag.Add(Yazi(sv > 1 ? Etki(y, il.Bonus(y)) : "Henüz bonus yok", 15, "pk-kalin"));
            var pp = Pipler(sv, Ilerleme.SEVIYE_MAX); pp.style.marginTop = 6; sag.Add(pp);

            sh.Add(Yazi(Ilerleme.YetenekAciklama(y), 14, "pk-soluk"));
            if (sv < Ilerleme.SEVIYE_MAX) { var nx = Yazi("Sonraki seviye: " + Etki(y, Ilerleme.BonusOran(y) * sv), 13); nx.style.marginTop = 4; sh.Add(nx); }
            var not = Yazi("Bonus en çok " + Yuzde(Ilerleme.BonusOran(y) * (Ilerleme.SEVIYE_MAX - 1)) + "; zamanlama hep önce gelir.", 12, "pk-soluk"); not.style.marginTop = 4; not.style.marginBottom = 10; sh.Add(not);

            if (bedel < 0) sh.Add(Dugme("Tavan", null, false, -1, "onay"));
            else if (il.yetenekPuan < bedel) sh.Add(Dugme("Eksik " + (bedel - il.yetenekPuan) + " puan", null, false));
            else sh.Add(Dugme("Yükselt, " + bedel + " puan", Yukselt, true));
        }

        void YetenekSec(int n)
        {
            if (n == yetSec) { root.SahneKlip(YetenekKlip(n)); return; }   // aynı yeteneğe dokunmak vuruşu yeniden oynatır
            yetSec = n; Titresim.Cal(Hap.Hafif, .3f); root.SahneKlip(YetenekKlip(n)); YetenekKur(root.Ilerleme);
        }
        void Yukselt()
        {
            if (!root.Ilerleme.Yukselt((Yetenek)yetSec)) return;
            root.Kaydet(); MenuSes.Cal(MenuSes.Tur.Odul); root.SahneKlip(YetenekKlip(yetSec)); kirli = true;
        }

        static string Etki(Yetenek y, float b)
        {
            string p = Yuzde(b);
            switch (y)
            {
                case Yetenek.Servis: return "Servis hızı +" + p;
                case Yetenek.Smac: return "Smaç hızı +" + p;
                case Yetenek.Kesik: return "Kesik top " + p + " daha alçak";
                case Yetenek.Cam: return "Camdan dönen topta " + p + " daha az sapma";
                default: return "Koşu hızı +" + p;
            }
        }

        // ---------------- Kariyer haritası ----------------
        void KariyerKur(Ilerleme il)
        {
            kariyerKatman.Clear();
            if (katman == 1) { GunlukKur(il); return; }
            if (katman == 2) { SeviyeKur(il); return; }
            if (katman == 3) { RehberKur(); return; }
            int b = il.basamak, n = Ilerleme.BasamakSayisi;
            var bas = Sabit("pk-baslik", kariyerKatman); bas.AddToClassList("pk-sutun");
            bas.Add(GeriDugme(() => KariyerKapat(true)));
            var bl = Yazi("Kariyer", 24, "pk-kalin"); bl.style.marginLeft = 10; bl.style.flexGrow = 1; bl.style.flexShrink = 1; bas.Add(bl);
            bas.Add(Yazi("Basamak " + (b + 1) + " / " + n, 13, "pk-soluk", "pk-sag"));

            var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("pk-yol");
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            kariyerKatman.Add(sv); sv.contentContainer.AddToClassList("pk-yol-ic"); sv.contentContainer.AddToClassList("pk-sutun");
            VisualElement simdiSatir = null;
            for (int i = 0; i < n; i++)
            {
                bool gecti = i < b, simdi = i == b, kilit = i > b;
                var r = Sabit("pk-yol-satir", sv.contentContainer);
                var sol = Sabit("pk-yol-sol", r);
                var c1 = Sabit("pk-yol-cizgi", sol); c1.style.flexGrow = 0; c1.style.height = 6; if (i == 0) c1.AddToClassList("pk-yol-cizgi--bos");
                var du = Sabit("pk-dugum", sol);
                if (gecti) { du.AddToClassList("pk-dugum--gecti"); var o = Onay(13, true); o.style.marginTop = -4; du.Add(o); }
                else if (simdi) { du.AddToClassList("pk-dugum--simdi"); du.Add(Yazi((i + 1).ToString(), 18, "pk-rakam", "pk-koyu")); }
                else { du.AddToClassList("pk-dugum--kilit"); du.Add(Kilit(13)); }
                var c2 = Sabit("pk-yol-cizgi", sol); if (i == n - 1) c2.AddToClassList("pk-yol-cizgi--bos");

                var g = Sabit("pk-yol-govde", r); if (simdi) { g.AddToClassList("pk-yol-govde--simdi"); simdiSatir = r; }
                var ub = Satir(g);
                var ad = Yazi(Ilerleme.BasamakAd(i), 17, "pk-kalin"); ad.style.flexShrink = 1; ub.Add(ad);
                if (simdi) { Sabit("pk-esnek", ub); var et = Sabit("pk-etiket", ub); et.Add(Yazi("Buradasın", 12, "pk-kalin", "pk-orta")); }
                var kr = Satir(g); kr.style.marginTop = 4; int kort = Ilerleme.BasamakKort(i);
                kr.Add(KortCip(kort));
                var kl = Yazi("Kort: " + Tema.Ad(kort) + ", rakipler " + Zorluk(Ilerleme.BasamakRakip(i)), 13, "pk-soluk"); kl.style.flexShrink = 1; kr.Add(kl);
                int h = Ilerleme.BasamakGalibiyet(i);
                if (gecti) { var l = Yazi("Geçildi", 13); l.style.marginTop = 2; g.Add(l); }
                else if (simdi)
                {
                    var pr = Satir(g); pr.style.marginTop = 6;
                    if (i < n - 1) { var p = Pipler(Mathf.Min(il.BasamakIlerleme, h), h); p.style.marginRight = 8; pr.Add(p); var l = Yazi(Mathf.Min(il.BasamakIlerleme, h) + " / " + h + " galibiyet", 13, "pk-kalin"); l.style.flexShrink = 1; pr.Add(l); }
                    else pr.Add(Yazi("Son basamak, " + Bin(il.BasamakIlerleme) + " galibiyet", 13, "pk-kalin"));
                }
                else
                {
                    // kilitte neden ve ne zaman birlikte (rehber A6): bir önceki basamak bitince, o basamağın galibiyet sayısıyla
                    var kl2 = Satir(g); kl2.style.marginTop = 2;
                    var l = Yazi("Kilitli: " + Ilerleme.BasamakAd(i - 1) + " bitince açılır (" + Ilerleme.BasamakGalibiyet(i - 1) + " galibiyet)", 13, "pk-soluk"); l.style.flexShrink = 1; kl2.Add(l);
                }
            }
            if (simdiSatir != null)
            {
                var hedef = simdiSatir; EventCallback<GeometryChangedEvent> cb = null;
                cb = ev => { hedef.UnregisterCallback(cb); if (sv.panel != null) sv.ScrollTo(hedef); };
                hedef.RegisterCallback(cb);
            }
            var alt = Sabit("pk-alt", kariyerKatman); alt.AddToClassList("pk-sutun"); alt.style.paddingTop = 8;
            alt.Add(Dugme("Oyna", () => { KariyerKapat(false); root.Oyna(); }, true));
        }

        // ---------------- Maç sonu ----------------
        public void SonucGoster(MacOdul o, string skor) { sonOdul = o; sonSkor = skor ?? ""; odulVar = true; kirli = true; }

        readonly Label[] sayacYazi = new Label[3]; readonly int[] sayacHedef = new int[3], sayacGosterilen = new int[3]; float sayacT; bool sayacAcik;
        VisualElement xpDolu; float xpYeni; bool xpBekliyor;

        void SonucKur(Ilerleme il)
        {
            sonucKatman.Clear(); sonucSheet = null; if (!odulVar) return;
            var o = sonOdul; bool az = HareketAzalt;
            var sh = Y("pk-sheet", sonucKatman); sh.AddToClassList("pk-sonuc-sheet"); sh.AddToClassList("pk-sutun"); sonucSheet = sh;
            sh.style.paddingBottom = 12 + safeAlt;
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.style.flexShrink = 1;
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sh.Add(sv);
            var ic = sv.contentContainer;
            ic.Add(Yazi(sonSkor.Length > 0 ? "Maç sonu, skor " + sonSkor : "Maç sonu", 13, "pk-soluk"));
            ic.Add(Yazi(o.kazandi ? "Kazandın" : "Kaybettin", 54, "pk-rakam"));
            if (!o.kazandi) ic.Add(Yazi("Kaybeden de ilerler: puan ve jeton senin.", 14, "pk-soluk"));
            Sabit("pk-cizgi", ic);
            // ödüller skor tabelası gibi üç sütun (yön C): dev rakam, altında glif + ad. Alt alta üç satır sayfayı uzatıyor, karakterin
            // boşluğunu yiyordu (r19'daki tam ekran kartın yerine sahne + alt sayfa).
            sayacHedef[0] = o.xp; sayacHedef[1] = o.jeton; sayacHedef[2] = o.yetenekPuan;
            var od = Sabit("pk-oduller", ic);
            sayacYazi[0] = Odul(od, 0, "xp"); sayacYazi[1] = Odul(od, 1, "jeton"); sayacYazi[2] = Odul(od, 2, "yetenek puanı");
            for (int i = 0; i < 3; i++) { sayacGosterilen[i] = az ? sayacHedef[i] : 0; sayacYazi[i].text = Arti(sayacGosterilen[i]); }
            sayacT = 0; sayacAcik = !az;
            OzetKur(ic, o);
            if (o.gununIlki) { var g = Yazi("Günün ilk galibiyeti: +" + Ilerleme.PUAN_GUNUN_ILKI + " puan dahil", 13, "pk-soluk"); g.style.marginTop = 6; ic.Add(g); }
            // tur 3: seviye ödülü ve biten görevler (jeton sayacının dışında, kendi satırında; görev ödülü Bugün'de elle alınır)
            if (o.seviyeJeton > 0) { var r = Satir(ic); r.style.marginTop = 6; r.Add(Jeton(14)); var l = Yazi("Seviye ödülü: +" + o.seviyeJeton + " jeton", 14, "pk-kalin"); l.style.marginLeft = 6; r.Add(l); }
            if (o.gorevBitti > 0) { var r = Satir(ic); r.style.marginTop = 4; var on = Onay(13, false); on.style.marginRight = 6; on.style.marginTop = -3; r.Add(on); var l = Yazi(o.gorevBitti + " görev tamamlandı. Ödülü Oyna sayfasındaki Bugün kartında.", 13); l.style.flexShrink = 1; l.style.whiteSpace = WhiteSpace.Normal; r.Add(l); }

            // seviye: çubuk eski xp'den yeniye dolar (seviye atlandıysa sıfırdan yeni seviyenin xp'sine; arada tam tur gösterilmez)
            var sr = Satir(ic); sr.style.marginTop = 12;
            sr.Add(Yazi(o.seviyeAtladi ? "Seviye atladın: Sv " + il.seviye : "Sv " + il.seviye, 15, "pk-kalin"));
            Sabit("pk-esnek", sr);
            sr.Add(Yazi(Bin(il.xp) + " / " + Bin(il.XpHedef) + " xp", 13, "pk-soluk", "pk-sag"));
            var iz = Sabit("pk-xp-iz", ic); iz.style.height = 6; Yuvarla(iz, 3); iz.style.marginTop = 6;
            xpDolu = Sabit("pk-xp-dolu", iz);
            xpYeni = il.xp / (float)Mathf.Max(1, il.XpHedef);
            float eski = o.seviyeAtladi ? 0 : Mathf.Max(0, il.xp - o.xp) / (float)Mathf.Max(1, il.XpHedef);
            XpOlcek(xpDolu, az ? xpYeni : eski); xpBekliyor = !az;

            // basamak
            Bosluk(ic, 12);
            if (o.basamakAtladi)
            {
                ic.Add(Yazi("Yeni basamak: " + Ilerleme.BasamakAd(il.basamak), 17, "pk-kalin"));
                var kr = Satir(ic); kr.style.marginTop = 2; kr.Add(KortCip(Ilerleme.BasamakKort(il.basamak))); kr.Add(Yazi("Kort: " + Tema.Ad(Ilerleme.BasamakKort(il.basamak)), 13, "pk-soluk"));
            }
            else if (il.basamak < Ilerleme.BasamakSayisi - 1)
            {
                int h = Ilerleme.BasamakGalibiyet(il.basamak), g = Mathf.Min(il.BasamakIlerleme, h);
                var pr = Satir(ic); var p = Pipler(g, h); p.style.marginRight = 8; pr.Add(p);
                var l = Yazi(Ilerleme.BasamakAd(il.basamak) + ", " + g + " / " + h + " galibiyet", 13); l.style.flexShrink = 1; pr.Add(l);
            }
            else ic.Add(Yazi(Ilerleme.BasamakAd(il.basamak) + ", " + Bin(il.BasamakIlerleme) + " galibiyet", 13));

            var alt = Sabit(null, sh); alt.style.paddingTop = 12; alt.style.flexShrink = 0;
            alt.Add(Dugme("Devam", () => root.MenuyeDon(), true));
            var tk = Ikincil("Tekrar oyna", () => root.Oyna()); tk.style.marginTop = 8; alt.Add(tk);
            if (!az) KatmanGiris(sh);
        }

        // Maç özeti (2026-12-13, yasin: "arcade eğlenceli de olsun"): ödüllerin altında dört küçük sütun (kazanan vuruş, tam orta,
        // en uzun ralli, en iyi sayı serisi; sayılar Core MacOzet + Mac.enIyiSeri), padelin özel vuruşları tek satırda (yalnız
        // yapıldıysa) ve galibiyet serisi. Rekor kırılan sütunun altında "Rekor" yazar (renk tek başına değil). Hiç vuruş yoksa
        // (ekran turunun hazır ödülü değilse) bölüm çizilmez.
        void OzetKur(VisualElement ic, MacOdul o)
        {
            if (o.ozVurus <= 0) return;
            var bas = Yazi("Maç özeti", 13, "pk-soluk"); bas.style.marginTop = 10; ic.Add(bas);
            var sr = Sabit("pk-oduller", ic); sr.style.marginTop = 4;
            OzetHucre(sr, false, o.ozKazanan, "kazanan vuruş", false);
            OzetHucre(sr, true, o.ozTamOrta, "tam orta", o.rekorTamOrta);
            OzetHucre(sr, true, o.ozRalli, "en uzun ralli", o.rekorRalli);
            OzetHucre(sr, true, o.ozSeri, "sayı serisi", o.rekorSeri);
            if (o.ozBandeja + o.ozVibora + o.ozSmac > 0)
            {
                string t = "";
                if (o.ozBandeja > 0) t += "Bandeja " + o.ozBandeja;
                if (o.ozVibora > 0) t += (t.Length > 0 ? " · " : "") + "Víbora " + o.ozVibora;
                if (o.ozSmac > 0) t += (t.Length > 0 ? " · " : "") + "Smaç " + o.ozSmac;
                var l = Yazi(t, 13, "pk-orta"); l.style.marginTop = 6; ic.Add(l);
            }
            if (o.kazandi && o.galibiyetSerisi >= 2)
            {
                var l = Yazi(o.galibiyetSerisi + " maçtır kazanıyorsun" + (o.rekorGalibiyet ? ", yeni rekor" : ""), 14, "pk-kalin", "pk-orta"); l.style.marginTop = 6; ic.Add(l);
            }
        }
        void OzetHucre(VisualElement ebeveyn, bool ayrac, int deger, string ad, bool rekor)
        {
            var c = Sabit("pk-odul", ebeveyn); if (ayrac) c.AddToClassList("pk-odul--ayrac");
            c.Add(Yazi(deger.ToString(), 22, "pk-rakam", "pk-orta"));
            var l = Yazi(ad, 12, "pk-soluk", "pk-orta"); l.style.whiteSpace = WhiteSpace.Normal; c.Add(l);
            if (rekor) { var r = Sabit("pk-rekor", c); r.Add(Yazi("Rekor", 12, "pk-kalin", "pk-orta")); }
        }

        // Alt sayfanın girişi: .22 sn opaklık + 24 birim kayma (kariyer katmanıyla aynı .pk-gecis).
        static void KatmanGiris(VisualElement v)
        {
            v.AddToClassList("pk-gecis"); v.AddToClassList("pk-giris");
            v.schedule.Execute(() => v.RemoveFromClassList("pk-giris")).StartingIn(16);
        }

        Label Odul(VisualElement ebeveyn, int tur, string ad)
        {
            var c = Sabit("pk-odul", ebeveyn); if (tur > 0) c.AddToClassList("pk-odul--ayrac");
            var s = Yazi("+0", 30, "pk-rakam", "pk-orta"); c.Add(s);
            var alt = Satir(c); alt.style.justifyContent = Justify.Center;
            if (tur == 1) alt.Add(Jeton(13)); else if (tur == 2) alt.Add(Puan(13));
            var l = Yazi(ad, 12, "pk-soluk", "pk-orta"); l.style.flexShrink = 1; alt.Add(l);
            return s;
        }

        // Ödül sayacı: satırlar .15 sn arayla, her biri .5 sn'de ease-out sayar; dize yalnız sayı değişince (önbellekten). Sayaç
        // bitince seviye çubuğu dolar (USS geçişi .6 sn) ve tek "ödül" sesi çalar. Hareketi azaltta hepsi kurulumda son değerde.
        void SayacGuncelle(float dt)
        {
            if (!sayacAcik) return;
            sayacT += dt; bool bitti = true;
            for (int i = 0; i < 3; i++)
            {
                if (sayacYazi[i] == null) continue;
                float u = Mathf.Clamp01((sayacT - .25f - i * .15f) / .5f); u = 1 - (1 - u) * (1 - u);
                int v = Mathf.RoundToInt(sayacHedef[i] * u); if (u < 1) bitti = false;
                if (v != sayacGosterilen[i]) { sayacGosterilen[i] = v; sayacYazi[i].text = Arti(v); }
            }
            if (bitti)
            {
                sayacAcik = false;
                if (xpBekliyor && xpDolu != null) { xpBekliyor = false; XpOlcek(xpDolu, xpYeni); }
                MenuSes.Cal(MenuSes.Tur.Odul);
            }
        }
    }
}
