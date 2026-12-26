// Maç içi duraklatma (2026-12-13, yasin "muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu": maçın ortasında vuruş rehberine
// bakabilmek; eskiden maçtan çıkmanın da durmanın da yolu yoktu). Menü kökünden (kok) ayrı bir katman: kok maçta gizlidir.
//  - Düğme: sol üstte, güvenli alanın içinde, skor şeridinin altında 48 birim cam yuvarlak (iki dikey çubuk glifi; adı
//    "Duraklat"). Yalnız GameRoot.DurakUygun iken görünür. Dokunuşu vuruş sayılmaz (GameRoot.DurEngel → DurakIsabet).
//  - Katman: koyu perde üstünde alt sayfa. Devam (birincil), Vuruş rehberi, Ayarlar (aynı katmanda RehberIcerik / AyarIcerik), Maçtan çık
//    ("Bu maç kaydedilmez": MacSonu yalnız maç bitince çalışır). Android geri tuşu duraklatır / kapatır.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        VisualElement durKatman, durDugme, durPerde; bool durKurulu, durGorunur, durAcikGosterilen; int durMod; float durPw = -1; Rect durSafe;

        void DurakKur(VisualElement r)
        {
            durKatman = Sabit(null, r); durKatman.name = "padel_durak";
            durKatman.style.position = Position.Absolute; durKatman.style.left = 0f; durKatman.style.top = 0f; durKatman.style.right = 0f; durKatman.style.bottom = 0f;
            durDugme = Y("pk-dugme", durKatman); durDugme.AddToClassList("pk-dugme--ikon"); durDugme.name = "Duraklat";
            durDugme.style.position = Position.Absolute;
            var gl = Sabit(null, durDugme); gl.style.flexDirection = FlexDirection.Row; gl.style.alignSelf = Align.Center;
            for (int i = 0; i < 2; i++) { var c = Sabit(null, gl); c.style.width = 5; c.style.height = 16; c.style.marginLeft = 2.5f; c.style.marginRight = 2.5f; Yuvarla(c, 1.5f); c.style.backgroundColor = new Color(.957f, .945f, .918f); }
            Bagla(durDugme, () => root.MacDurdur(true));
            durPerde = Y(null, durKatman); durPerde.style.position = Position.Absolute; durPerde.style.left = 0f; durPerde.style.top = 0f; durPerde.style.right = 0f; durPerde.style.bottom = 0f;
            durPerde.style.backgroundColor = new Color(.016f, .039f, .094f, .62f); durPerde.style.justifyContent = Justify.FlexEnd;
            durPerde.pickingMode = PickingMode.Position;   // perde altındaki hiçbir şey basılmaz
            durPerde.style.display = DisplayStyle.None; durDugme.style.display = DisplayStyle.None; durGorunur = false;
            durKurulu = true;
        }

        // Kare başı (menü görünmese de): düğmenin görünürlüğü ve yeri, katmanın açılıp kapanması, geri tuşu. Ayırma yok.
        void DurakGuncelle()
        {
            if (!durKurulu) return;
            bool uygun = root.DurakUygun, acik = root.MacDurdu;
            bool dg = uygun && !acik;
            if (dg != durGorunur) { durGorunur = dg; durDugme.style.display = dg ? DisplayStyle.Flex : DisplayStyle.None; }
            if (uygun || acik) DurakYer();
            if (acik != durAcikGosterilen)
            {
                durAcikGosterilen = acik; durMod = 0;
                if (acik) { DurakSayfa(); KatmanAc(durPerde, true); } else { durPerde.style.display = DisplayStyle.None; durPerde.Clear(); }
            }
            if (Input.GetKeyDown(KeyCode.Escape) && root.Durum == GameRoot.EkranDurum.Mac)
            {
                if (acik) { if (durMod != 0) { durMod = 0; DurakSayfa(); } else root.MacDurdur(false); }
                else if (uygun) root.MacDurdur(true);
            }
        }

        void DurakYer()
        {
            float pw = doc.rootVisualElement.layout.width; if (float.IsNaN(pw) || pw <= 0 || Screen.width <= 0) return;
            var sa = Screen.safeArea; if (sa == durSafe && Mathf.Abs(pw - durPw) < .5f) return;
            durSafe = sa; durPw = pw; float s = pw / Screen.width;
            float su = Mathf.Max(0, Screen.height - sa.yMax) * s, ss = Mathf.Max(0, sa.xMin) * s, sb = Mathf.Max(0, sa.yMin) * s;
            durDugme.style.left = ss + 16; durDugme.style.top = su + 58;   // skor şeridinin (36 + kenar) altında, kenarda
            durPerde.style.paddingTop = su; durPerde.style.paddingBottom = sb; durPerde.style.paddingLeft = ss; durPerde.style.paddingRight = Mathf.Max(0, Screen.width - sa.xMax) * s;
        }

        void DurakSayfa()
        {
            durPerde.Clear();
            var sh = Y("pk-sheet", durPerde); sh.AddToClassList("pk-sutun"); sh.pickingMode = PickingMode.Position;
            if (durMod != 0)
            {
                sh.style.flexGrow = 1; sh.style.marginTop = 24; sh.style.paddingLeft = 0; sh.style.paddingRight = 0;
                var bas = Sabit("pk-baslik", sh);
                bas.Add(GeriDugme(() => { durMod = 0; DurakSayfa(); }));
                var bl = Yazi(durMod == 1 ? "Vuruşlar" : "Ayarlar", 22, "pk-kalin"); bl.style.marginLeft = 12; bl.style.flexGrow = 1; bl.style.flexShrink = 1; bas.Add(bl);
                var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("pk-yol");
                sv.verticalScrollerVisibility = ScrollerVisibility.Hidden; sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                sh.Add(sv); sv.contentContainer.AddToClassList("pk-yol-ic");
                if (durMod == 1) RehberIcerik(sv.contentContainer, true); else AyarIcerik(sv.contentContainer, true);
                var alt = Sabit("pk-alt", sh); alt.style.paddingTop = 8;
                alt.Add(Dugme("Devam", () => root.MacDurdur(false), true));
                return;
            }
            sh.style.paddingBottom = 16;
            sh.Add(Yazi("Duraklatıldı", 22, "pk-kalin"));
            var n = Yazi("Maç kaldığı yerde bekliyor.", 13, "pk-soluk"); n.style.marginBottom = 12; sh.Add(n);
            sh.Add(Dugme("Devam", () => root.MacDurdur(false), true));
            var rh = Ikincil("Vuruş rehberi", () => { durMod = 1; DurakSayfa(); }); rh.style.marginTop = 12; sh.Add(rh);
            var ay = Ikincil("Ayarlar", () => { durMod = 2; DurakSayfa(); }); ay.style.marginTop = 12; sh.Add(ay);
            var ck = Ikincil("Maçtan çık", () => root.MactanCik()); ck.style.marginTop = 12; sh.Add(ck);
            var cn = Yazi("Maçtan çıkarsan bu maç kaydedilmez.", 13, "pk-soluk", "pk-orta"); cn.style.marginTop = 8; sh.Add(cn);
        }

        // Ekran noktası (Input, alt-sol kökenli) duraklatma düğmesinin ya da açık perdenin üstünde mi.
        public bool DurakIsabet(Vector2 ekran)
        {
            if (!durKurulu || doc == null || doc.rootVisualElement == null) return false;
            if (root.MacDurdu) return true;
            if (!durGorunur || durDugme.panel == null) return false;
            float pw = doc.rootVisualElement.layout.width; if (float.IsNaN(pw) || pw <= 0) return false;
            float s = pw / Mathf.Max(1, Screen.width); var p = new Vector2(ekran.x * s, (Screen.height - ekran.y) * s);
            var b = durDugme.worldBound; b.xMin -= 8; b.xMax += 8; b.yMin -= 8; b.yMax += 8;
            return b.Contains(p);
        }
    }
}
