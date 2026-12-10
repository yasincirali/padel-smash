// Menü öğeleri ve tanı (2026-12-10, yön C). Yazı boyu tek çarpanla (K) koddan yazılır; en küçük yazı 12 birim (320 pt
// telefonda ≈ 11 pt, Birdie alt sınırı). Düğme Button değil VisualElement + Clickable (Birdie UiOge notu: varsayılan temanın
// .unity-button kuralları gri zemin ve çerçeve getirir). Jeton ve ok glifleri kodda çizilir: yazı tipine ve emojiye bağlı değil.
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
            l.style.fontSize = Mathf.Max(12f, Mathf.Round(px * K)); l.pickingMode = PickingMode.Ignore; return l;
        }

        // Dokunuş kaydırmanın parçasıysa tık yutulur (Kaydirma notu).
        void Bagla(VisualElement d, Action a) { d.AddManipulator(new Clickable(() => { if (Kaydiriyor) return; a(); })); }

        // Birincil (limon, ekranda tek) ya da pasif (çerçeveli, yazısı nedenini söyler) eylem. jeton > 0 ise yazıdan önce jeton glifi.
        VisualElement Dugme(string t, Action a, bool birincil, int jeton = -1)
        {
            var d = new VisualElement(); d.AddToClassList("pk-dugme"); d.AddToClassList(birincil ? "pk-dugme--birincil" : "pk-dugme--pasif");
            if (jeton >= 0) d.Add(Jeton(16));
            var l = Yazi(t, 18, "pk-kalin", "pk-orta"); l.style.flexShrink = 1; d.Add(l);
            if (a != null && birincil) Bagla(d, a);
            return d;
        }

        VisualElement Yakinda(string t)
        {
            var d = new VisualElement(); d.AddToClassList("pk-yakinda"); d.pickingMode = PickingMode.Ignore;
            var l = Yazi(t, 14, "pk-orta"); l.style.flexShrink = 1; d.Add(l); return d;
        }

        // Jeton: kırık beyaz disk, lacivert kenar ve iç halka.
        VisualElement Jeton(float boy)
        {
            boy = Mathf.Round(boy * K); var j = new VisualElement(); j.AddToClassList("pk-jeton"); j.pickingMode = PickingMode.Ignore;
            j.style.width = boy; j.style.height = boy; Yuvarla(j, boy / 2);
            var ic = new VisualElement(); ic.AddToClassList("pk-jeton-ic"); float b2 = Mathf.Round(boy * .5f); ic.style.width = b2; ic.style.height = b2; Yuvarla(ic, b2 / 2); j.Add(ic);
            return j;
        }
        static void Yuvarla(VisualElement v, float r) { v.style.borderTopLeftRadius = r; v.style.borderTopRightRadius = r; v.style.borderBottomLeftRadius = r; v.style.borderBottomRightRadius = r; }

        // Ok: iki kenarı çizili kare, sol için -45°, sağ için 135° döner.
        VisualElement Ok(bool sag, Action a)
        {
            var d = new VisualElement(); d.AddToClassList("pk-dugme"); d.AddToClassList("pk-dugme--ikon");
            var o = new VisualElement(); o.AddToClassList("pk-ok"); o.pickingMode = PickingMode.Ignore;
            o.style.rotate = new Rotate(new Angle(sag ? 135f : -45f, AngleUnit.Degree)); o.style.marginLeft = sag ? -4f : 4f;
            d.Add(o); Bagla(d, a); return d;
        }

        VisualElement Pipler(int dolu, int toplam)
        {
            var r = new VisualElement(); r.AddToClassList("pk-pipler"); r.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < toplam; i++) { var p = new VisualElement(); p.AddToClassList("pk-pip"); if (i < dolu) p.AddToClassList("pk-pip--dolu"); r.Add(p); }
            return r;
        }

        static VisualElement Satir(VisualElement ebeveyn) { var v = new VisualElement(); v.AddToClassList("pk-satirlar"); v.pickingMode = PickingMode.Ignore; if (ebeveyn != null) ebeveyn.Add(v); return v; }
        static VisualElement Bosluk(VisualElement ebeveyn, float h) { var v = new VisualElement(); v.style.height = h; v.style.flexShrink = 0; v.pickingMode = PickingMode.Ignore; ebeveyn.Add(v); return v; }

        // ---- Türkçe biçim ----
        // Binlik nokta (1.250); kültürden bağımsız (cihaz dili değişse de aynı).
        static string Bin(int n)
        {
            if (n < 0) return "-" + Bin(-n);
            if (n < 1000) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Bin(n / 1000) + "." + (n % 1000).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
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
        // "taşma". Bilerek kısaltılan (.pk-tek, üç nokta) ve ekran dışındaki sayfalardaki yazılar sayılmaz. Dönen: taşma sayısı.
        public int YaziTasma(string kare, StringBuilder log)
        {
            if (kok == null || kok.panel == null) return 0;
            float pw = kok.layout.width, ph = kok.layout.height; if (float.IsNaN(pw) || pw <= 0) return 0;
            int n = 0;
            kok.Query<TextElement>().ForEach(te =>
            {
                string m = te.text; if (string.IsNullOrEmpty(m) || m.Trim().Length == 0) return;
                for (VisualElement e = te; e != null; e = e.parent)
                    if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return;
                var cr = te.contentRect; if (float.IsNaN(cr.width) || cr.width <= 0) return;
                var wb = te.worldBound;
                if (wb.xMin >= pw - 1 || wb.xMax <= 1 || wb.yMin >= ph || wb.yMax <= 0) return;   // yandaki sayfa ya da kaydırmanın dışı
                if (te.ClassListContains("pk-tek")) return;
                bool tek = te.resolvedStyle.whiteSpace == WhiteSpace.NoWrap;
                var o = tek ? te.MeasureTextSize(m, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined)
                            : te.MeasureTextSize(m, cr.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                string neden = null;
                if (tek && o.x > cr.width + 1.5f) neden = "kesik genislik " + o.x.ToString("F0") + ">" + cr.width.ToString("F0");
                else if (o.y > cr.height + 1.5f) neden = "kesik yukseklik " + o.y.ToString("F0") + ">" + cr.height.ToString("F0");
                else if (wb.xMin < -1 || wb.xMax > pw + 1) neden = "tasma x " + wb.xMin.ToString("F0") + ".." + wb.xMax.ToString("F0") + " / " + pw.ToString("F0");
                if (neden == null) return;
                n++; if (log != null && n <= 12) log.AppendLine("yazi_tasma " + kare + " " + neden + " \"" + m.Replace("\n", " ") + "\"");
            });
            return n;
        }
    }
}
