// Menü kabuğu (2026-12-10; yasin tasarım sayfasından yön C "Maç kartı"nı seçti: "C ile devam; ileride çevrim içi arkadaşınla
// aynı takımda ya da dört arkadaş; ya da tek başına kariyer; tek karakteri yönetiyorsun"). Üç yatay sayfa: Oyna, Karakter,
// Yetenekler; üstte sekmeler, maç sonunda aynı zeminde sonuç kartı. Kural/ilerleme Core/Ilerleme'de, burası yalnız görünüm.
// Kurulum Birdie UiKok kalıbıyla çalışma zamanında: UIDocument + PanelSettings (Resources/ui/padel_panel varsa o: Editor'de
// DemoKurulum üretir ve UI Toolkit shader başvurusunu taşır; yoksa CreateInstance), tema Resources/ui/padel_tema.tss
// (unity-theme://default'u içe aktarır: yazı tipi ondan gelir; tema da yoksa yerleşik LegacyRuntime yazı tipine düşülür),
// biçim Resources/ui/padel_menu.uss. Birdie tuzağı: .uss ile aynı Resources adlı .uxml olursa Load<StyleSheet> boş alt
// varlığı döndürür; bu yüzden UXML yok, ağaç kodda, sayfa adıyla doğrulanır ve kural sayısı günlüğe yazılır.
// Ölçek: ScaleWithScreenSize, referans genişlik 350 (Birdie 375). 320 pt telefonda 1 birim 0,91 pt olur, 48 birimlik dokunma
// alanı 44 pt'ye denk gelir; 375+ pt telefonlarda birim ≥ 1,07 pt. Yazı boyları ayrıca K ile (panel yüksekliğinden, tek
// çarpan) küçülür ki kısa ekranda (SE, 320x568) dev rakamlar sayfayı taşırmasın.
// Performans: ağaç yalnız veri değişince (dokunuş, maç sonu, ekran boyu) yeniden kurulur; Update'te ayırma yok. Maçta kök
// display:none (çizim ve dokunma yok). Karakter önizlemesi kare başı değil, yalnız görünüm değişince bir kez çizilir.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok : MonoBehaviour
    {
        public GameRoot root;
        UIDocument doc; bool temaYok, kuruldu; StyleSheet uss;
        VisualElement kok, govde, sekmeCubugu, gorunum, serit, sonucKatman;
        public const int SAYFA_N = 3;
        static readonly string[] SEKME_AD = { "Oyna", "Karakter", "Yetenekler" };
        readonly VisualElement[] sayfa = new VisualElement[SAYFA_N]; readonly VisualElement[] sekme = new VisualElement[SAYFA_N];
        int aktif; bool kirli = true; float K = 1;
        GameRoot.EkranDurum sonDurum = (GameRoot.EkranDurum)(-1); bool sonGorunur = true, sonAzalt;
        Rect sonSafe; float sonPw = -1, sonPh = -1;

        public int AktifSayfa { get { return aktif; } }
        public VisualElement KokEleman { get { return kok; } }

        public static MenuKok Kur(GameRoot r)
        {
            var g = new GameObject("menu_ui"); g.SetActive(false); g.transform.SetParent(r.transform, false);
            var m = g.AddComponent<MenuKok>(); m.root = r; m.doc = g.AddComponent<UIDocument>(); m.doc.panelSettings = m.Panel();
            g.SetActive(true); if (m.doc.rootVisualElement != null) m.Iskelet(); return m;   // kök henüz yoksa Update'te kurulur
        }

        PanelSettings Panel()
        {
            var p = Resources.Load<PanelSettings>("ui/padel_panel"); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); p.name = "padel_panel_calisma"; }
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(350, 760);
            // dikey telefonda genişliğe göre; geniş ekranda (iPad, oran > .6) yüksekliğe göre (yoksa yazılar dev olur)
            p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = Screen.height > 0 && (float)Screen.width / Screen.height > .6f ? 1 : 0;
            p.sortingOrder = 10;
            if (p.themeStyleSheet == null) { var tema = Resources.Load<ThemeStyleSheet>("ui/padel_tema"); if (tema != null) p.themeStyleSheet = tema; }
            temaYok = p.themeStyleSheet == null;
            if (temaYok) Debug.LogError("Padel menü: Resources/ui/padel_tema.tss yok; yerleşik yazı tipine düşülüyor");
            return p;
        }

        void Iskelet()
        {
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore;
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            uss = StilSayfasi(); if (uss != null) r.styleSheets.Add(uss); else Debug.LogError("Padel menü: Resources/ui/padel_menu.uss yok ya da boş");
            kok = Y("pk-kok", r); kok.name = "padel_menu"; kok.style.display = DisplayStyle.None; sonGorunur = false;   // açılışın üstünde bir kare bile görünmesin
            if (temaYok)
            {   // tema yoksa yazı tipi de yok: yerleşik çalışma zamanı yazı tipi (Unity 2022.2+ adı LegacyRuntime.ttf, öncesi Arial.ttf)
                Font f = null;
                try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { }
                if (f == null) try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { }
                if (f != null) kok.style.unityFontDefinition = FontDefinition.FromFont(f);
            }
            Y("pk-zemin", kok).pickingMode = PickingMode.Ignore;
            govde = Y("pk-govde", kok);
            sekmeCubugu = Y("pk-sekmeler", govde);
            for (int i = 0; i < SAYFA_N; i++)
            {
                int n = i; var s = Y("pk-sekme", sekmeCubugu); sekme[i] = s;
                s.Add(Yazi(SEKME_AD[i], 15, "pk-orta"));
                Y("pk-sekme-cizgi", s).pickingMode = PickingMode.Ignore;
                s.AddManipulator(new Clickable(() => { if (!Kaydiriyor) SayfaAc(n, true); }));
            }
            gorunum = Y("pk-gorunum", govde);
            serit = Y("pk-serit", gorunum);
            for (int i = 0; i < SAYFA_N; i++) { sayfa[i] = Y("pk-sayfa", serit); sayfa[i].style.left = Length.Percent(100 * i); }
            sonucKatman = Y("pk-sonuc", govde); sonucKatman.style.display = DisplayStyle.None;
            kuruldu = true; kirli = true; SayfaAc(aktif, false);
        }

        static VisualElement Y(string cls, VisualElement ebeveyn) { var v = new VisualElement(); v.AddToClassList(cls); if (ebeveyn != null) ebeveyn.Add(v); return v; }

        static StyleSheet StilSayfasi()
        {
            var ss = Resources.Load<StyleSheet>("ui/padel_menu");
            if (ss == null || ss.name != "padel_menu") foreach (var a in Resources.LoadAll<StyleSheet>("ui")) if (a.name == "padel_menu") { ss = a; break; }
            Debug.Log("Padel menü biçimi: " + (ss == null ? "YOK" : ss.name + " kural " + KuralSayisi(ss)));
            return ss;
        }
        // İçe aktarılan sayfanın kural sayısı (iç alan, yansıma; Birdie r24–r36 tanısı). Bulunamazsa -1.
        static int KuralSayisi(StyleSheet ss)
        {
            if (ss == null) return 0;
            var t = typeof(StyleSheet); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (var ad in new[] { "rules", "m_Rules" })
            {
                try { var f = t.GetField(ad, bf); if (f != null) { var v = f.GetValue(ss) as System.Array; if (v != null) return v.Length; } } catch (System.Exception) { }
                try { var p = t.GetProperty(ad, bf); if (p != null) { var v = p.GetValue(ss, null) as System.Array; if (v != null) return v.Length; } } catch (System.Exception) { }
            }
            return -1;
        }

        // ---- kare başı: ayırma yok ----
        void Update()
        {
            if (root == null) return;
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null) Iskelet(); return; }
            var d = root.Durum; bool gor = d != GameRoot.EkranDurum.Mac && !root.AcilisAcik;
            if (gor != sonGorunur) { sonGorunur = gor; kok.style.display = gor ? DisplayStyle.Flex : DisplayStyle.None; if (gor) kirli = true; }
            if (!gor) { parmak = -2; return; }
            if (d != sonDurum)
            {
                sonDurum = d; bool sonuc = d == GameRoot.EkranDurum.Sonuc; kirli = true;
                sonucKatman.style.display = sonuc ? DisplayStyle.Flex : DisplayStyle.None;
                sekmeCubugu.style.display = sonuc ? DisplayStyle.None : DisplayStyle.Flex; gorunum.style.display = sonuc ? DisplayStyle.None : DisplayStyle.Flex;
                bool az = HareketAzalt; if (az != sonAzalt) { sonAzalt = az; kok.EnableInClassList("az-hareket", az); }
            }
            GuvenliAlan();
            if (kirli && sonPw > 0) { kirli = false; HepsiniKur(); }
            if (d == GameRoot.EkranDurum.Menu) { Kaydirma(); OnizlemeGuncelle(); }
            // Android geri tuşu: sonuç kartında "Devam", menüde ilk sayfaya (Oyna'dayken sistem kararı, burada iş yok)
            if (Input.GetKeyDown(KeyCode.Escape)) { if (d == GameRoot.EkranDurum.Sonuc) root.MenuyeDon(); else if (aktif > 0) SayfaAc(0, true); }
        }

        // Hareketi azalt: ps_hareket_azalt (menü) ya da açılış/kameranın kullandığı padel_hareket_azalt.
        public static bool HareketAzalt { get { return PlayerPrefs.GetInt("ps_hareket_azalt", 0) == 1 || PlayerPrefs.GetInt("padel_hareket_azalt", 0) == 1; } }

        // Güvenli alan (Screen.safeArea, alt-sol kökenli) panel birimine: s = panel genişliği / ekran genişliği. Zemin taşar (kenara
        // kadar), içerik (gövde) güvenli alanın içinde. Panel boyu değişince (döndürme, ekran turu oranları) ölçek ve ağaç yenilenir.
        void GuvenliAlan()
        {
            float pw = doc.rootVisualElement.layout.width, ph = doc.rootVisualElement.layout.height;
            if (float.IsNaN(pw) || pw <= 0 || float.IsNaN(ph) || ph <= 0 || Screen.width <= 0) return;
            var sa = Screen.safeArea;
            if (sa == sonSafe && Mathf.Abs(pw - sonPw) < .5f && Mathf.Abs(ph - sonPh) < .5f) return;
            bool boyut = Mathf.Abs(pw - sonPw) >= .5f || Mathf.Abs(ph - sonPh) >= .5f;
            sonSafe = sa; sonPw = pw; sonPh = ph;
            float s = pw / Screen.width;
            govde.style.top = Mathf.Max(0, Screen.height - sa.yMax) * s; govde.style.bottom = Mathf.Max(0, sa.yMin) * s;
            govde.style.left = Mathf.Max(0, sa.xMin) * s; govde.style.right = Mathf.Max(0, Screen.width - sa.xMax) * s;
            if (boyut)
            {   // tek ölçek çarpanı: güvenli alan içi yükseklik 740 birimde 1; kısa ekranda (≈600) .82'ye kadar iner, tablette 1,15'te durur
                float ic = ph - (Screen.height - sa.height) * s;
                K = Mathf.Clamp(ic / 740f, .82f, 1.15f);
                var p = doc.panelSettings; if (p != null) p.match = (float)Screen.width / Screen.height > .6f ? 1 : 0;
                kirli = true;
            }
        }

        // ---- sayfalama ----
        public void SayfaAc(int i, bool anim)
        {
            i = Mathf.Clamp(i, 0, SAYFA_N - 1); bool degisti = i != aktif; aktif = i;
            if (!kuruldu) return;   // ağaç henüz yok: Iskelet aktif sayfayı açar
            bool az = !anim || HareketAzalt;
            kok.EnableInClassList("az-hareket", az); sonAzalt = az;   // anim kapalıysa (ekran turu, ilk kurulum) geçiş anında
            serit.style.translate = new Translate(Length.Percent(-100f * i), 0, 0);
            for (int k = 0; k < SAYFA_N; k++)
            {
                sekme[k].EnableInClassList("pk-sekme--secili", k == i);
                var l = sekme[k].Q<Label>(); if (l != null) l.EnableInClassList("pk-kalin", k == i);   // seçili: kalın yazı + limon çizgi (yalnız renk değil)
            }
            if (degisti && anim) Titresim.Cal(Hap.Hafif, .35f);
            if (i == 1) onizlemeKirli = true;
        }

        // Yatay kaydırma (eski Input; UI Toolkit olay sırasına bağlı değil). iOS sol kenar geri hareketiyle çakışmasın diye kenardan
        // 24 pt içeride başlayan dokunuş sayılır. Yatay hareket 12 birimi geçince "kaydırıyor" bayrağı düğmelerin tıkını yutar
        // (geniş satırın üstünden kaydırınca satır seçilmesin). Bırakınca 56 birim ve yatay baskınsa sayfa değişir.
        int parmak = -2; Vector2 basYer; bool kaydiriyor; float kaydirmaBitti = -1;
        bool Kaydiriyor { get { return kaydiriyor || Time.unscaledTime - kaydirmaBitti < .2f; } }
        void Kaydirma()
        {
            float s = sonPw / Mathf.Max(1, Screen.width);   // px → panel birimi
            bool gordu = false, bas = false, bit = false; Vector2 p = Vector2.zero;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (parmak == -2 && t.phase == TouchPhase.Began) { parmak = t.fingerId; bas = true; }
                    if (t.fingerId != parmak && !(parmak == -3 && t.fingerId == kenarParmak)) continue;
                    gordu = true; p = t.position; bit = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled; break;
                }
            }
            else if (Input.GetMouseButtonDown(0)) { bas = true; gordu = true; p = Input.mousePosition; parmak = -1; }
            else if (Input.GetMouseButton(0) && parmak == -1) { gordu = true; p = Input.mousePosition; }
            else if (Input.GetMouseButtonUp(0) && parmak == -1) { gordu = true; bit = true; p = Input.mousePosition; }
            if (!gordu) { if (Input.touchCount == 0 && !Input.GetMouseButton(0)) { parmak = -2; kaydiriyor = false; } return; }
            if (bas)
            {
                float kenar = 24f / Mathf.Max(.0001f, s);   // 24 birim ≈ 24 pt, px'e
                if (p.x < kenar || p.x > Screen.width - kenar) { kenarParmak = parmak; parmak = -3; return; }   // kenardan başladı: sistem hareketi, bizim değil
                basYer = p; kaydiriyor = false; return;
            }
            if (parmak == -3) { if (bit) parmak = -2; return; }
            float dx = (p.x - basYer.x) * s, dy = (p.y - basYer.y) * s;
            if (!kaydiriyor && Mathf.Abs(dx) > 12 && Mathf.Abs(dx) > Mathf.Abs(dy) * 1.4f) kaydiriyor = true;
            if (!bit) return;
            if (kaydiriyor) { kaydirmaBitti = Time.unscaledTime; if (Mathf.Abs(dx) > 56) SayfaAc(aktif + (dx < 0 ? 1 : -1), true); }
            kaydiriyor = false; parmak = -2;
        }
        int kenarParmak = -9;

        // ---- dış çağrılar ----
        public void Kirlet() { kirli = true; }
    }
}
