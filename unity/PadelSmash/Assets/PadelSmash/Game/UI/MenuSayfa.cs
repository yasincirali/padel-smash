// Menü sayfaları (2026-12-10, yön C "Maç kartı"; tasarım sayfası padel-menu, üç telefon çerçevesi). Her sayfa: kaydırılabilir
// içerik + altta sabit TEK birincil eylem (limon). Sayfa ağacı yalnız veri değişince kurulur (HepsiniKur); karede iş yok.
//  - Oyna: dev "Sv N", galibiyet ve yetenek puanı, kariyer basamağı ve ilerleme, kortun adı, "Oyna"; çevrim içi iki yol
//    "yakında" diye yazılı ve basılamaz (yasin: ileride arkadaşla aynı takım ya da dört arkadaş).
//  - Karakter: slot değiştirici (Saç, Kıyafet, Raket, Aksesuar, "2 / 4"), gerçek karakterin önizlemesi, eşya satırları
//    (durum yazıyla: Giyili, Sende, fiyat, "Sv N'de açılır"), birincil düğme seçili eşyaya göre ("Giy" / "Satın al, 600").
//  - Yetenekler: seçili yetenek için dev seviye "2 / 5", etki satırı (Ilerleme.Bonus), açıklama, "Yükselt, 3 puan" (olmazsa
//    pasif "Eksik 1 puan" / "Tavan"), altta beş yetenek şeridi.
//  - Sonuç kartı: kazandın/kaybettin, kazanılan xp, jeton, yetenek puanı; seviye ve basamak atlama satırı; tek düğme "Devam".
// Sayılar (ödül, fiyat, bonus) Core/Ilerleme'den; burada sabit sayı yok.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        Slot slotSec = Slot.Kiyafet; int esyaSec = -1; int yetSec;
        MacOdul sonOdul; bool odulVar;

        void HepsiniKur()
        {
            var il = root.Ilerleme; if (il == null) return;
            if (esyaSec < 0) esyaSec = il.Giyili(slotSec);
            OynaKur(il); KarakterKur(il); YetenekKur(il);
            if (root.Durum == GameRoot.EkranDurum.Sonuc) SonucKur(il);
            for (int i = 0; i < SAYFA_N; i++) { var l = sekme[i].Q<Label>(); if (l != null) l.style.fontSize = Mathf.Max(12f, Mathf.Round(15 * K)); }
        }

        // İçerik (kaydırılır) + alt (sabit) iskeleti.
        VisualElement SayfaIskelet(int i, out VisualElement alt)
        {
            var s = sayfa[i]; s.Clear();
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("pk-icerik");
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.Add(sv);
            var ic = new VisualElement(); ic.AddToClassList("pk-icerik-ic"); sv.Add(ic);
            alt = new VisualElement(); alt.AddToClassList("pk-alt"); s.Add(alt);
            return ic;
        }

        // ---------------- Oyna ----------------
        void OynaKur(Ilerleme il)
        {
            VisualElement alt; var ic = SayfaIskelet(0, out alt);
            ic.Add(Yazi("Seviyen", 13, "pk-kalin"));
            ic.Add(Yazi("Sv " + il.seviye, 84, "pk-rakam"));
            ic.Add(Yazi("Sonraki seviyeye " + Bin(il.XpHedef - il.xp) + " xp", 13));
            Bosluk(ic, 10);
            var st = Satir(ic); st.style.alignItems = Align.FlexStart;
            Stat(st, Bin(il.galibiyet), "galibiyet", false); Stat(st, Bin(il.yetenekPuan), "yetenek puanı", true);
            var cz = new VisualElement(); cz.AddToClassList("pk-cizgi"); ic.Add(cz);
            ic.Add(Yazi("Kariyer", 13, "pk-kalin"));
            ic.Add(Yazi(Ilerleme.BasamakAd(il.basamak), 22, "pk-kalin"));
            Bosluk(ic, 6);
            int hedef = Ilerleme.BasamakGalibiyet(il.basamak); bool son = il.basamak >= Ilerleme.BasamakSayisi - 1;
            if (son) ic.Add(Yazi("Son basamak, " + Bin(il.BasamakIlerleme) + " galibiyet", 14));
            else
            {
                int g = Mathf.Min(il.BasamakIlerleme, hedef);
                var pr = Satir(ic); var pp = Pipler(g, hedef); pp.style.marginRight = 6; pr.Add(pp);
                var l = Yazi(g + " / " + hedef + " galibiyet", 14); l.style.flexShrink = 1; pr.Add(l);
                ic.Add(Yazi("Sıradaki: " + Ilerleme.BasamakAd(il.basamak + 1), 13));
            }
            Bosluk(ic, 8);
            ic.Add(Yazi("Kort: " + Tema.Ad(Ilerleme.BasamakKort(il.basamak)), 15, "pk-kalin"));
            alt.Add(Dugme("Oyna", () => root.Oyna(), true));
            alt.Add(Yakinda("Arkadaşınla aynı takımda (yakında)"));
            alt.Add(Yakinda("Dört arkadaş (yakında)"));
        }

        void Stat(VisualElement ebeveyn, string sayi, string ad, bool ayrac)
        {
            var c = new VisualElement(); c.AddToClassList("pk-stat"); if (ayrac) c.AddToClassList("pk-stat--ayrac"); c.pickingMode = PickingMode.Ignore; ebeveyn.Add(c);
            c.Add(Yazi(sayi, 40, "pk-rakam")); c.Add(Yazi(ad, 13, "pk-kalin"));
        }

        // ---------------- Karakter ----------------
        Image onizleme; RenderTexture onizRt; bool onizlemeKirli = true;

        void KarakterKur(Ilerleme il)
        {
            VisualElement alt; var ic = SayfaIskelet(1, out alt);
            var kat = Ilerleme.Katalog(slotSec); esyaSec = Mathf.Clamp(esyaSec, 0, kat.Length - 1);
            // slot değiştirici: ‹  Kıyafet / 2 / 4  ›
            var bas = Satir(ic);
            bas.Add(Ok(false, () => SlotDegis(-1)));
            var orta = new VisualElement(); orta.AddToClassList("pk-esnek"); orta.pickingMode = PickingMode.Ignore; bas.Add(orta);
            orta.Add(Yazi(Ilerleme.SlotAd(slotSec), 30, "pk-rakam", "pk-orta"));
            orta.Add(Yazi(((int)slotSec + 1) + " / " + Ilerleme.SLOT_N, 13, "pk-orta"));
            bas.Add(Ok(true, () => SlotDegis(1)));
            var js = Satir(ic); js.style.justifyContent = Justify.Center; js.style.marginTop = 4;
            js.Add(Yazi("Jetonun ", 13)); js.Add(Jeton(14)); js.Add(Yazi(Bin(il.jeton), 13, "pk-kalin"));
            // gerçek karakter: sahnedeki oyuncu ayrı kamerayla küçük bir dokuya çizilir (yalnız görünüm değişince)
            var pan = new VisualElement(); pan.AddToClassList("pk-panel"); pan.AddToClassList("pk-onizleme"); pan.pickingMode = PickingMode.Ignore;
            pan.style.height = Mathf.Round(Mathf.Clamp(sonPh * .24f, 104, 210)); ic.Add(pan);
            onizleme = new Image(); onizleme.scaleMode = ScaleMode.ScaleAndCrop; onizleme.pickingMode = PickingMode.Ignore;
            onizleme.style.flexGrow = 1; if (onizRt != null) onizleme.image = onizRt; pan.Add(onizleme);
            onizleme.RegisterCallback<GeometryChangedEvent>(e => onizlemeKirli = true);
            // eşya satırları
            for (int i = 0; i < kat.Length; i++)
            {
                var e = kat[i]; int id = e.id;
                var r = new VisualElement(); r.AddToClassList("pk-satir"); if (i == esyaSec) r.AddToClassList("pk-satir--secili"); ic.Add(r);
                var ad = Yazi(e.ad, 16, "pk-kalin"); ad.style.flexGrow = 1; ad.style.flexShrink = 1; r.Add(ad);
                var du = new VisualElement(); du.AddToClassList("pk-satir-durum"); du.pickingMode = PickingMode.Ignore; r.Add(du);
                if (il.Giyili(slotSec) == id) du.Add(Yazi("Giyili", 14, "pk-kalin"));
                else if (il.Sahip(slotSec, id)) du.Add(Yazi("Sende", 14));
                else if (il.seviye < e.kilitSeviye) du.Add(Yazi("Sv " + e.kilitSeviye + BulunmaEki(e.kilitSeviye) + " açılır", 14));
                else { du.Add(Jeton(14)); du.Add(Yazi(Bin(e.fiyat), 14, "pk-kalin")); }
                Bagla(r, () => { esyaSec = id; Titresim.Cal(Hap.Hafif, .3f); KarakterKur(root.Ilerleme); });
            }
            // birincil: seçili eşyanın durumuna göre
            var se = kat[esyaSec];
            if (il.Giyili(slotSec) == se.id) alt.Add(Dugme("Giyili", null, false));
            else if (il.Sahip(slotSec, se.id)) alt.Add(Dugme("Giy", () => Giy(se.id), true));
            else if (il.seviye < se.kilitSeviye) alt.Add(Dugme("Sv " + se.kilitSeviye + BulunmaEki(se.kilitSeviye) + " açılır", null, false));
            else if (il.jeton < se.fiyat) alt.Add(Dugme("Eksik " + Bin(se.fiyat - il.jeton) + " jeton", null, false));
            else alt.Add(Dugme("Satın al, " + Bin(se.fiyat), () => SatinAl(se.id), true, 0));
            onizlemeKirli = true;
        }

        void SlotDegis(int d)
        {
            slotSec = (Slot)(((int)slotSec + d + Ilerleme.SLOT_N) % Ilerleme.SLOT_N); esyaSec = root.Ilerleme.Giyili(slotSec);
            Titresim.Cal(Hap.Hafif, .3f); KarakterKur(root.Ilerleme);
        }
        void Giy(int id)
        {
            if (!root.Ilerleme.Giy(slotSec, id)) return;
            root.Kaydet(); root.GorunumYenile(); Titresim.Cal(Hap.Hafif, .5f); KarakterKur(root.Ilerleme);
        }
        void SatinAl(int id)
        {
            if (!root.Ilerleme.SatinAl(slotSec, id)) return;
            root.Kaydet(); root.GorunumYenile(); Titresim.Cal(Hap.Orta, .7f); kirli = true;   // jeton Oyna'da da görünmüyor ama Karakter yeniden kurulur
        }

        // Ekran turu: belirli bir slot ve eşya seçili Karakter sayfası.
        public void TurSec(Slot s, int esya) { slotSec = s; esyaSec = esya; kirli = true; }
        public void TurYetenek(int y) { yetSec = Mathf.Clamp(y, 0, Ilerleme.YETENEK_N - 1); kirli = true; }

        // Önizleme dokusu kutunun boyunda (piksel), en çok 720 px; görünüm değişince ve sayfa açılınca bir kez çizilir.
        void OnizlemeGuncelle()
        {
            if (!onizlemeKirli || onizleme == null || onizleme.panel == null) return;
            if (aktif != 1) return;   // başka sayfadayken çizilmez; sayfa açılınca SayfaAc kirletir
            var b = onizleme.contentRect; if (float.IsNaN(b.width) || b.width < 8 || b.height < 8) return;
            float px = Screen.width / Mathf.Max(1f, sonPw);
            int w = Mathf.Clamp(Mathf.RoundToInt(b.width * px), 64, 720), h = Mathf.Clamp(Mathf.RoundToInt(b.height * px), 64, 720);
            if (onizRt == null || Mathf.Abs(onizRt.width - w) > 2 || Mathf.Abs(onizRt.height - h) > 2)
            {
                if (onizRt != null) { onizRt.Release(); Destroy(onizRt); }
                onizRt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "karakter_onizleme", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }
            onizlemeKirli = false;
            if (root.OnizlemeCiz(onizRt)) { onizleme.image = onizRt; onizleme.MarkDirtyRepaint(); }
        }
        void OnDestroy() { if (onizRt != null) { onizRt.Release(); Destroy(onizRt); } }

        // ---------------- Yetenekler ----------------
        void YetenekKur(Ilerleme il)
        {
            VisualElement alt; var ic = SayfaIskelet(2, out alt);
            var y = (Yetenek)yetSec; int sv = il.YetenekSeviye(y), bedel = il.Bedel(y);
            var ust = Satir(ic);
            var l1 = Yazi("Yetenek " + (yetSec + 1) + " / " + Ilerleme.YETENEK_N, 13, "pk-kalin"); l1.style.flexGrow = 1; l1.style.flexShrink = 1; ust.Add(l1);
            var cip = new VisualElement(); cip.AddToClassList("pk-cip"); cip.pickingMode = PickingMode.Ignore; cip.Add(Yazi(Bin(il.yetenekPuan) + " puan", 13, "pk-kalin")); ust.Add(cip);
            ic.Add(Yazi(Ilerleme.YetenekAd(y), 26, "pk-kalin"));
            var sr = Satir(ic); sr.style.alignItems = Align.FlexEnd;
            sr.Add(Yazi(sv.ToString(), 80, "pk-rakam"));
            var son = Yazi(" / " + Ilerleme.SEVIYE_MAX, 24, "pk-rakam"); son.style.paddingBottom = Mathf.Round(10 * K); sr.Add(son);
            ic.Add(Yazi(sv > 1 ? Etki(y, il.Bonus(y)) : "Henüz bonus yok", 17, "pk-kalin"));
            Bosluk(ic, 6);
            var pr = Satir(ic); var pp = Pipler(sv, Ilerleme.SEVIYE_MAX); pp.style.marginRight = 8; pr.Add(pp);
            if (sv < Ilerleme.SEVIYE_MAX) { var n = Yazi("Sv " + (sv + 1) + ": " + Etki(y, Ilerleme.BonusOran(y) * sv), 13); n.style.flexShrink = 1; pr.Add(n); }
            Bosluk(ic, 10);
            ic.Add(Yazi(Ilerleme.YetenekAciklama(y), 15));
            Bosluk(ic, 8);
            ic.Add(Yazi("Zamanlama her zaman önce gelir: yetenek bonusu en çok " + Yuzde(Ilerleme.BonusOran(y) * (Ilerleme.SEVIYE_MAX - 1)) + ".", 13));
            // birincil
            if (bedel < 0) alt.Add(Dugme("Tavan", null, false));
            else if (il.yetenekPuan < bedel) alt.Add(Dugme("Eksik " + (bedel - il.yetenekPuan) + " puan", null, false));
            else alt.Add(Dugme("Yükselt, " + bedel + " puan", () => { if (root.Ilerleme.Yukselt((Yetenek)yetSec)) { root.Kaydet(); Titresim.Cal(Hap.Orta, .7f); kirli = true; } }, true));
            // beş yetenek şeridi: rakam + ad; seçili kalın + limon alt çizgi
            var kol = new VisualElement(); kol.AddToClassList("pk-kolonlar"); alt.Add(kol);
            for (int i = 0; i < Ilerleme.YETENEK_N; i++)
            {
                int n = i; var c = new VisualElement(); c.AddToClassList("pk-kolon"); bool sec = i == yetSec; if (sec) c.AddToClassList("pk-kolon--secili"); kol.Add(c);
                c.Add(Yazi(il.YetenekSeviye((Yetenek)i).ToString(), 18, "pk-rakam", "pk-orta"));
                c.Add(Yazi(Ilerleme.YetenekAd((Yetenek)i), 12, sec ? "pk-kalin" : null, "pk-orta"));
                Bagla(c, () => { yetSec = n; Titresim.Cal(Hap.Hafif, .3f); YetenekKur(root.Ilerleme); });
            }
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

        // ---------------- Maç sonu ----------------
        public void SonucGoster(MacOdul o) { sonOdul = o; odulVar = true; kirli = true; }

        void SonucKur(Ilerleme il)
        {
            sonucKatman.Clear(); if (!odulVar) return;
            var o = sonOdul;
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("pk-icerik");
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden; sonucKatman.Add(sv);
            var ic = new VisualElement(); ic.AddToClassList("pk-icerik-ic"); ic.style.paddingTop = Mathf.Round(24 * K); sv.Add(ic);
            ic.Add(Yazi("Maç sonu", 13, "pk-kalin"));
            ic.Add(Yazi(o.kazandi ? "Kazandın" : "Kaybettin", 60, "pk-rakam"));
            ic.Add(Yazi(o.kazandi ? "Ortağınla maçı aldınız." : "Kaybeden de ilerler: puan ve jeton senin.", 15));
            var cz = new VisualElement(); cz.AddToClassList("pk-cizgi"); ic.Add(cz);
            Odul(ic, "+" + Bin(o.xp), "xp", false);
            Odul(ic, "+" + Bin(o.jeton), "jeton", true);
            Odul(ic, "+" + o.yetenekPuan, "yetenek puanı", false);
            if (o.gununIlki) { Bosluk(ic, 6); ic.Add(Yazi("Günün ilk galibiyeti: +" + Ilerleme.PUAN_GUNUN_ILKI + " puan dahil", 14)); }
            Bosluk(ic, 14);
            if (o.seviyeAtladi) ic.Add(Yazi("Seviye atladın: Sv " + il.seviye, 22, "pk-kalin"));
            if (o.basamakAtladi)
            {
                ic.Add(Yazi("Yeni basamak: " + Ilerleme.BasamakAd(il.basamak), 22, "pk-kalin"));
                ic.Add(Yazi("Kort: " + Tema.Ad(Ilerleme.BasamakKort(il.basamak)), 15));
            }
            else if (il.basamak < Ilerleme.BasamakSayisi - 1)
            {
                int h = Ilerleme.BasamakGalibiyet(il.basamak);
                ic.Add(Yazi(Ilerleme.BasamakAd(il.basamak) + ", " + Mathf.Min(il.BasamakIlerleme, h) + " / " + h + " galibiyet", 15));
            }
            var alt = new VisualElement(); alt.AddToClassList("pk-alt"); sonucKatman.Add(alt);
            alt.Add(Dugme("Devam", () => root.MenuyeDon(), true));
        }

        void Odul(VisualElement ebeveyn, string sayi, string ad, bool jeton)
        {
            var r = new VisualElement(); r.AddToClassList("pk-odul"); r.pickingMode = PickingMode.Ignore; ebeveyn.Add(r);
            var s = Yazi(sayi, 30, "pk-rakam"); s.style.minWidth = Mathf.Round(96 * K); r.Add(s);
            if (jeton) r.Add(Jeton(16));
            var l = Yazi(ad, 16, "pk-kalin"); l.style.flexShrink = 1; r.Add(l);
        }
    }
}
