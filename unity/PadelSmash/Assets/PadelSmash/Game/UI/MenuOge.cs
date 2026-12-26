// Menü öğeleri ve tanı (2026-12-10 yön C; 2026-12-11 cam yeniden kurulumu). Yazı boyu tek çarpanla (K) koddan yazılır; en küçük
// yazı 12 birim (320 pt telefonda ≈ 11 pt, rehber G11/E2 alt sınırı). Düğme Button değil VisualElement + Clickable (Birdie UiOge
// notu: varsayılan temanın .unity-button kuralları gri zemin ve çerçeve getirir). Glifler kodda çizilir (rehber G13: emoji ve yazı
// tipi glifi yok): jeton, yetenek puanı (eşkenar dörtgen), kilit, onay, ok, sekme glifleri (üçgen, kişi, çubuklar), kort çipi.
// Painter2D yok (derleme kapısı Unity 2021.3 DLL'leriyle; Painter2D 2022.1'de geldi): glifler çerçeve, döndürme ve kırpmayla.
// Dokunuş dili tek (Birdie §11.4–11.5): basılı görünüm USS :active (%97 + bir ton koyu, 80 ms), bırakınca ses (MenuSes) + gerekirse
// titreşim (Titresim; çağıran seçer). Kaydırmanın parçası olan dokunuş yutulur (Kaydirma notu).
using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        Label Yazi(string t, float px, string cls = null, string cls2 = null)
        {
            var l = new Label(t); l.AddToClassList("pk-yazi"); if (cls != null) l.AddToClassList(cls); if (cls2 != null) l.AddToClassList(cls2);
            l.style.fontSize = Boy(px); l.pickingMode = PickingMode.Ignore; return l;
        }
        // Yedi rol: 34, 28, 22, 17, 15, 13, 11 (şartname 2026-12-26); 1 birim = 1 pt. Telefonun yazı boyuyla büyür (en çok ×2); büyük
        // başlıklar daha az büyür (22: ×1,5; 28 ve üstü: ×1,3), yoksa tek sözcük satıra sığmaz.
        float Boy(float px) { return Mathf.Max(11f, Mathf.Round(px * Mathf.Min(F, px >= 28 ? 1.3f : px >= 22 ? 1.5f : 2f))); }
        // Kart ve sayfa açıklaması 15; kısa telefonda (SE) 13, yoksa karaktere yer kalmaz.
        float Ara { get { return kisaEkran ? 13 : 15; } }
        // Üst şerit ve alt sekmeler sabit çubuktur: yazı ×1,2'de durur ki tek satırda kalsın.
        Label CubukYazi(string t, float px, string cls) { var l = Yazi(t, px, cls); l.style.fontSize = Mathf.Round(px * Mathf.Min(F, 1.2f)); return l; }
        // Skor tabelası rakamı ve "Kazandın" (rehber A1, dev rakam: yedi rolün bilinçli istisnası); kısa telefonda 34.
        Label Dev(string t) { return Yazi(t, kisaEkran ? 34 : 56, "pk-rakam"); }

        static VisualElement Y(string cls, VisualElement ebeveyn) { var v = new VisualElement(); if (cls != null) v.AddToClassList(cls); if (ebeveyn != null) ebeveyn.Add(v); return v; }
        static VisualElement Sabit(string cls, VisualElement ebeveyn) { var v = Y(cls, ebeveyn); v.pickingMode = PickingMode.Ignore; return v; }

        // Dokunuş: ses türü öğenin rolünden (Birdie §11.5). Titreşim çağıranın işi (birincil Orta, seçim Hafif).
        // Ekran okuyucu aynı işi userData'daki eylemle çalıştırır (MenuErisim.cs).
        sealed class Basilir { public Action Is; }
        void Bagla(VisualElement d, Action a, MenuSes.Tur ses = MenuSes.Tur.Tik)
        {
            d.pickingMode = PickingMode.Position; d.AddToClassList("pk-bas"); d.userData = new Basilir { Is = () => { MenuSes.Cal(ses); a(); } };
            d.AddManipulator(new Clickable(() => { if (Kaydiriyor) return; MenuSes.Cal(ses); a(); }));
        }

        // Birincil (limon, ekranda tek; basınca "bas" sesi + orta titreşim) ya da pasif (koyu cam, yazısı nedenini söyler; glif
        // isteğe bağlı: kilit ya da onay). jeton >= 0 ise yazıdan önce jeton glifi.
        VisualElement Dugme(string t, Action a, bool birincil, int jeton = -1, string glif = null)
        {
            var d = new VisualElement(); d.AddToClassList("pk-dugme"); d.AddToClassList("pk-sabit"); d.AddToClassList(birincil ? "pk-dugme--birincil" : "pk-dugme--pasif");
            d.pickingMode = birincil ? PickingMode.Position : PickingMode.Ignore;
            if (jeton >= 0) d.Add(Jeton(18, true));
            if (glif == "kilit") { var k = Kilit(14); k.style.marginRight = 8; d.Add(k); }
            else if (glif == "onay") { var o = Onay(14, false); o.style.marginRight = 12; o.style.marginTop = -4; d.Add(o); }
            var l = Yazi(t, 17, "pk-kalin", "pk-orta"); l.style.flexShrink = 1; d.Add(l);
            if (a != null && birincil) Bagla(d, () => { Titresim.Cal(Hap.Orta, .6f); a(); }, MenuSes.Tur.Bas);
            return d;
        }

        // İkincil: kort mavisi cam düğme (birincilin yanında / altında).
        VisualElement Ikincil(string t, Action a)
        {
            var d = new VisualElement(); d.AddToClassList("pk-dugme"); d.AddToClassList("pk-dugme--ikincil");
            var l = Yazi(t, 17, "pk-kalin", "pk-orta"); l.style.flexShrink = 1; d.Add(l);
            Bagla(d, () => { Titresim.Cal(Hap.Hafif, .35f); a(); });
            return d;
        }

        // ---- glifler ----
        // Jeton: kırık beyaz disk, lacivert kenar ve iç halka.
        VisualElement Jeton(float boy, bool koyuZemin = false)
        {
            boy = Mathf.Round(boy * K); var j = Sabit("pk-jeton", null);
            j.style.width = boy; j.style.height = boy; Yuvarla(j, boy / 2);
            var ic = Sabit("pk-jeton-ic", j); float b2 = Mathf.Round(boy * .5f); ic.style.width = b2; ic.style.height = b2; Yuvarla(ic, b2 / 2);
            return j;
        }
        // Yetenek puanı: 45° dönük kare çerçeve + dolu çekirdek (jetondan şekille ayrılır: daire ↔ eşkenar dörtgen).
        VisualElement Puan(float boy)
        {
            float b = Mathf.Round(boy * .72f * K); var kap = Sabit(null, null); kap.style.width = Mathf.Round(boy * K); kap.style.height = Mathf.Round(boy * K);
            kap.style.justifyContent = Justify.Center; kap.style.alignItems = Align.Center; kap.style.flexShrink = 0; kap.style.marginRight = 4;
            var p = Sabit("pk-puan", kap); p.style.width = b; p.style.height = b;
            var ic = Sabit("pk-puan-ic", p); float c = Mathf.Max(2, Mathf.Round(b * .38f)); ic.style.width = c; ic.style.height = c;
            return kap;
        }
        // Kilit: kanca (üstü yuvarlak çerçeve) + dolu gövde.
        VisualElement Kilit(float boy)
        {
            float b = Mathf.Round(boy * K); var k = Sabit("pk-kilit", null); k.style.width = b; k.style.height = b;
            var kc = Sabit("pk-kilit-kanca", k); kc.style.width = Mathf.Round(b * .56f); kc.style.height = Mathf.Round(b * .45f);
            var g = Sabit("pk-kilit-govde", k); g.style.width = b * .82f; g.style.height = Mathf.Round(b * .55f);
            return k;
        }
        // Onay: sağ ve alt kenarı çizili, 45° dönük dar dikdörtgen.
        VisualElement Onay(float boy, bool koyu)
        {
            float b = Mathf.Round(boy * K); var o = Sabit("pk-onay", null); if (koyu) o.AddToClassList("pk-onay--koyu");
            o.style.width = Mathf.Round(b * .45f); o.style.height = b; o.style.flexShrink = 0; return o;
        }
        // Ok (yalnız şekil): iki kenarı çizili kare; sola -45°, sağa 135°.
        static VisualElement OkSekil(bool sag)
        {
            var o = Sabit("pk-ok", null); o.style.rotate = new Rotate(new Angle(sag ? 135f : -45f, AngleUnit.Degree));
            o.style.marginLeft = sag ? -3f : 3f; o.style.flexShrink = 0; return o;
        }
        // Geri düğmesi: 48'lik daire cam düğme, sola ok (Birdie §6.2 simge düğme; erişilebilirlik etiketi UI Toolkit 2021'de yok,
        // görünen başlık yanındadır).
        VisualElement GeriDugme(Action a)
        {
            var d = Y("pk-dugme", null); d.AddToClassList("pk-dugme--ikon"); d.Add(OkSekil(false)); d.name = "Geri";
            Bagla(d, () => { Titresim.Cal(Hap.Hafif, .3f); a(); }); return d;
        }
        // Sekme glifleri: Oyna (sağa üçgen, kırpılmış dönük kare), Karakter (baş + omuz), Yetenekler (yükselen üç çubuk).
        static VisualElement Ucgen(float b)
        {
            var kap = Sabit("pk-ucgen-kap", null); kap.style.width = Mathf.Round(b * .54f); kap.style.height = b; kap.style.marginLeft = Mathf.Round(b * .14f);   // ▶ optik ortalama: sağa kaydır (Birdie §10.3)
            float s = Mathf.Round(b * .72f); var u = Sabit("pk-ucgen", kap); u.style.width = s; u.style.height = s;
            u.style.left = -s * .5f - 1; u.style.top = (b - s) * .5f; return kap;
        }
        static VisualElement Kisi(float b)
        {
            var k = Sabit("pk-kisi", null); k.style.width = b; k.style.height = b;
            var bas = Sabit("pk-kisi-bas", k); float hb = Mathf.Round(b * .42f); bas.style.width = hb; bas.style.height = hb; Yuvarla(bas, hb / 2);
            var g = Sabit("pk-kisi-govde", k); g.style.width = Mathf.Round(b * .82f); g.style.height = Mathf.Round(b * .42f); g.style.marginTop = Mathf.Round(b * .1f);
            g.style.borderTopLeftRadius = b * .4f; g.style.borderTopRightRadius = b * .4f; g.style.borderBottomLeftRadius = 2; g.style.borderBottomRightRadius = 2;
            return k;
        }
        // Market sekmesi (2026-12-13): alışveriş çantası: üstte sap (çerçeve), altta dolu gövde.
        static VisualElement Canta(float b)
        {
            var c = Sabit(null, null); c.style.width = b; c.style.height = b; c.style.alignItems = Align.Center; c.style.flexShrink = 0;
            var sap = Sabit("pk-canta-sap", c); sap.style.width = Mathf.Round(b * .45f); sap.style.height = Mathf.Round(b * .38f);
            var g = Sabit("pk-canta-govde", c); g.style.width = b; g.style.height = Mathf.Round(b * .62f); g.style.marginTop = -Mathf.Round(b * .02f);
            return c;
        }
        static VisualElement Cubuklar(float b)
        {
            var c = Sabit("pk-cubuklar", null); c.style.height = b;
            for (int i = 0; i < 3; i++)
            {
                var r = Sabit("pk-cubuk", c); r.style.width = Mathf.Round(b * .22f); r.style.height = Mathf.Round(b * (.4f + .3f * i));
                if (i > 0) r.style.marginLeft = Mathf.Round(b * .14f);
            }
            return c;
        }
        // Kort çipi: kortun zemin rengi, kırık beyaz çerçeve (koyu zeminde de açık zeminde de ≥ 3:1 sınır).
        VisualElement KortCip(int tema)
        {
            float b = Mathf.Round(14 * K); var c = Sabit("pk-kort-cip", null); c.style.width = b; c.style.height = b;
            c.style.backgroundColor = KortRengi(tema); return c;
        }
        // Tema rengi yalnız Tema.Aktif'ten okunabiliyor (Tema.cs'e dokunulmadı): seç, oku, geri al; aynı karede, yan etkisiz.
        static Color KortRengi(int tema)
        {
            int once = Tema.No; Tema.Sec(((tema % Tema.Sayi) + Tema.Sayi) % Tema.Sayi); var c = Tema.Aktif.Zemin; Tema.Sec(once); return c;
        }

        static void Yuvarla(VisualElement v, float r) { v.style.borderTopLeftRadius = r; v.style.borderTopRightRadius = r; v.style.borderBottomLeftRadius = r; v.style.borderBottomRightRadius = r; }

        VisualElement Pipler(int dolu, int toplam)
        {
            var r = Sabit("pk-pipler", null);
            for (int i = 0; i < toplam; i++) { var p = Sabit("pk-pip", r); if (i < dolu) p.AddToClassList("pk-pip--dolu"); }
            return r;
        }

        static VisualElement Satir(VisualElement ebeveyn) { return Sabit("pk-satirlar", ebeveyn); }
        static VisualElement Bosluk(VisualElement ebeveyn, float h) { var v = Sabit(null, ebeveyn); v.style.height = h; v.style.flexShrink = 0; return v; }

        // ---- Türkçe biçim ----
        // Binlik nokta (1.250); kültürden bağımsız (cihaz dili değişse de aynı).
        static string Bin(int n)
        {
            if (n < 0) return "-" + Bin(-n);
            if (n < 1000) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Bin(n / 1000) + "." + (n % 1000).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
        }
        // Sayaç metni önbelleği (maç sonu sayacı kare kare artar; karede dize ayırma olmasın): "+0" … "+999", ilk kullanımda bir kez.
        static string[] artiOnbellek;
        static string Arti(int n)
        {
            if (n < 0 || n > 999) return "+" + Bin(n);
            if (artiOnbellek == null) { artiOnbellek = new string[1000]; for (int i = 0; i < 1000; i++) artiOnbellek[i] = "+" + i.ToString(System.Globalization.CultureInfo.InvariantCulture); }
            return artiOnbellek[n];
        }
        // Bulunma eki: "Sv 3'te", "Sv 6'da", "Sv 7'de" (son okunan sözcüğün ünlüsü ve sertliği).
        static string BulunmaEki(int n)
        {
            n = Math.Abs(n);
            if (n == 0) return "'da";
            int b = n % 10;
            if (b == 0)
            {
                int o = (n / 10) % 10;
                if (o == 0) return "'de";   // yüz / bin: "yüz'de", "bin'de"
                string[] on = { "", "'da", "'de", "'da", "'ta", "'de", "'ta", "'te", "'de", "'da" };   // on, yirmi, otuz, kırk, elli, altmış, yetmiş, seksen, doksan
                return on[o];
            }
            string[] ek = { "", "'de", "'de", "'te", "'te", "'te", "'da", "'de", "'de", "'da" };   // bir, iki, üç, dört, beş, altı, yedi, sekiz, dokuz
            return ek[b];
        }
        // Yüzde: 0,04 → "%4"; 0,045 → "%4,5" (Türkçede yüzde işareti önde, ondalık virgül).
        static string Yuzde(float v)
        {
            float y = Mathf.Round(v * 1000f) / 10f;
            if (Mathf.Abs(y - Mathf.Round(y)) < .01f) return "%" + Mathf.RoundToInt(y).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return "%" + y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }
        // Rakip becerisinden (Ilerleme.BasamakRakip .3 → .9) oyuncunun okuyacağı zorluk adı. Rakip adı Core'da yok: ad uydurulmaz.
        static string Zorluk(float r) { return r < .35f ? "kolay" : r < .55f ? "orta" : r < .75f ? "zor" : "usta"; }

        // ---- CI tanısı (EkranTuru) ----
        // "uss_kural <n> font <ad|YOK>": ilk gerçek render stil ve yazı tipinin yüklenip yüklenmediğini söylesin.
        public string Tani()
        {
            string font = "YOK";
            if (kok != null)
            {
                var fd = kok.resolvedStyle.unityFontDefinition;
                if (fd.fontAsset != null) font = fd.fontAsset.name; else if (fd.font != null) font = fd.font.name;
            }
            return "uss_kural " + (uss != null ? KuralSayisi(uss) : 0) + " font " + font.Replace(' ', '_') + (temaYok ? " tema_YOK" : "");
        }

        // Yazı taşma taraması (Birdie EkranTuru.YaziTara'nın sade kopyası): görünen her yazı kendi metniyle ölçülür. Tek satırlıksa
        // ölçülen genişlik, sarılıyorsa ölçülen yükseklik kutusundan 1,5 birimden büyükse "kesik"; kutu panelin dışına taşıyorsa
        // "taşma". Bilerek kısaltılan (.pk-tek, üç nokta) ve ekran dışındaki yazılar sayılmaz (yandaki sayfa, kaydırmanın dışı, yatay
        // eşya şeridinin görünmeyen kartları). 2026-12-11: kariyer haritası ve maç sonu alt sayfası kökün içinde, açıkken taranır;
        // katman girişinde opaklığı 0 olan (henüz görünmeyen) yazı sayılmaz.
        public int YaziTasma(string kare, StringBuilder log)
        {
            if (kok == null || kok.panel == null) return 0;
            float pw = kok.layout.width, ph = kok.layout.height; if (float.IsNaN(pw) || pw <= 0) return 0;
            int n = 0;
            kok.Query<TextElement>().ForEach(te =>
            {
                string m = te.text; if (string.IsNullOrEmpty(m) || m.Trim().Length == 0) return;
                for (VisualElement e = te; e != null; e = e.parent)
                    if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden || e.resolvedStyle.opacity < .01f) return;
                var cr = te.contentRect; if (float.IsNaN(cr.width) || cr.width <= 0) return;
                var wb = te.worldBound;
                if (wb.xMin >= pw - 1 || wb.xMax <= 1 || wb.yMin >= ph || wb.yMax <= 0) return;   // yandaki sayfa ya da kaydırmanın dışı
                // kaydırma kabının görünür alanı dışındaki yazı (yatay eşya şeridinin sağdaki kartları, dikey listenin altı) sayılmaz
                for (VisualElement e = te.parent; e != null; e = e.parent)
                {
                    var sv = e as ScrollView; if (sv == null) continue;
                    var vb = sv.contentViewport.worldBound;
                    if (wb.xMin >= vb.xMax - 1 || wb.xMax <= vb.xMin + 1 || wb.yMin >= vb.yMax - 1 || wb.yMax <= vb.yMin + 1) return;
                    break;
                }
                if (te.ClassListContains("pk-tek")) return;
                bool serit = false;   // yatay şeritte kenarda yarım görünen kart bilerek öyledir (kaydığını söyler), taşma sayılmaz
                for (VisualElement e = te.parent; e != null; e = e.parent) { var hs = e as ScrollView; if (hs != null && hs.mode == ScrollViewMode.Horizontal) { serit = true; break; } }
                bool tek = te.resolvedStyle.whiteSpace == WhiteSpace.NoWrap;
                var o = tek ? te.MeasureTextSize(m, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined)
                            : te.MeasureTextSize(m, cr.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                string neden = null;
                if (tek && o.x > cr.width + 1.5f) neden = "kesik genislik " + o.x.ToString("F0") + ">" + cr.width.ToString("F0");
                else if (o.y > cr.height + 1.5f) neden = "kesik yukseklik " + o.y.ToString("F0") + ">" + cr.height.ToString("F0");
                else if (!serit && (wb.xMin < -1 || wb.xMax > pw + 1)) neden = "tasma x " + wb.xMin.ToString("F0") + ".." + wb.xMax.ToString("F0") + " / " + pw.ToString("F0");
                if (neden == null) return;
                n++; if (log != null && n <= 12) log.AppendLine("yazi_tasma " + kare + " " + neden + " \"" + m.Replace("\n", " ") + "\"");
            });
            return n;
        }
    }
}
