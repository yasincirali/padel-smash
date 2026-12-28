// Menü kabuğu. 2026-12-10: yasin tasarım sayfasından yön C "Maç kartı"nı seçti ("C ile devam; ileride çevrim içi arkadaşınla
// aynı takımda ya da dört arkadaş; ya da tek başına kariyer; tek karakteri yönetiyorsun").
// 2026-12-11 yeniden kurulum (yasin cihazda: "menüler hiç profesyonel değil; modern, profesyonel, ilgi çekici bir oyun olması lazım;
// içime tam sinen örnek Birdie Smash"). r19 karesindeki sorunlar: düz mavi örtü, yalnız yazı, ana sayfada karakter yok, ~450 px
// boşluk, derinlik ve hareket yok. Yeni yapı (Birdie AnaEkran + Dolap + §6 cam + §6.5 sayfa iskeleti):
//  - Zemin yok: arkada gerçek 3B sahne (Game/UI/Sahne.cs), oyuncunun karakteri kortta büyük durur; arayüz cam panellerde yüzer.
//  - Üstte gezinme katmanı (seviye hapı + xp çubuğu, jeton, yetenek puanı); altta üç sekmeli gezinme çubuğu (Birdie §6.5.4: sekmeler
//    altta, başparmak bölgesi; dikey telefonda üst sekmeler ekranın en uzak yerindeydi). Karakter ve Yetenekler hep bir dokunuş.
//  - Ortada boşluk karakterindir: MenuKok o boşluğun sınırlarını sahneye bildirir (SahneBildir), kamera karakteri oraya oturtur.
//  - Kariyer haritası Oyna'daki kariyer kartından açılan tam ekran katman (geri düğmesi, sol kenardan sağa kaydırma, Android geri).
//  - Maç sonu: sahnede karakterin galibiyet/yenilgi hareketi + alttan cam sonuç sayfası.
// Kurulum Birdie UiKok kalıbıyla çalışma zamanında (CI'da doğru çizildiği kanıtlanan yol, değişmedi): UIDocument + PanelSettings
// (Resources/ui/padel_panel varsa o: Editor'de DemoKurulum üretir ve UI Toolkit shader başvurusunu taşır; yoksa CreateInstance), tema
// Resources/ui/padel_tema.tss (unity-theme://default'u içe aktarır: yazı tipi ondan gelir; tema da yoksa yerleşik LegacyRuntime
// yazı tipine düşülür), biçim Resources/ui/padel_menu.uss benzersiz adla. Birdie tuzağı: .uss ile aynı Resources adlı .uxml olursa
// Load<StyleSheet> boş alt varlığı döndürür; bu yüzden UXML yok, ağaç kodda, sayfa adıyla doğrulanır ve kural sayısı günlüğe yazılır.
// Ölçek (2026-12-26): 1 birim = 1 pt, her ekranda (OlcekKur). Yazı telefonun yazı boyuyla büyür (F, en çok ×2); büyük yazıda
// sayfanın alt bloğu kayar, birincil düğme yerinde kalır (BlokBitir). İçerik 560 birimlik ortalı sütunda kalır (.pk-sutun).
// Performans: ağaç yalnız veri değişince (dokunuş, maç sonu, ekran boyu) yeniden kurulur; Update'te ayırma yok (sahne bandı
// worldBound okur, maç sonu sayacı önbellekli dize kullanır). Maçta kök display:none (çizim ve dokunma yok).
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok : MonoBehaviour
    {
        public GameRoot root;
        UIDocument doc; bool temaYok, kuruldu; StyleSheet uss;
        VisualElement kok, govde, ust, gorunum, serit, sekmeCubugu, sonucKatman, kariyerKatman;
        public const int SAYFA_N = 4;
        static readonly string[] SEKME_AD = { "Oyna", "Karakter", "Yetenekler", "Market" };   // 2026-12-13 Market sona (sayfa sırası ekran turunda sabit)
        readonly VisualElement[] sayfa = new VisualElement[SAYFA_N], sekme = new VisualElement[SAYFA_N], altBlok = new VisualElement[SAYFA_N];
        readonly Label[] sekmeYazi = new Label[SAYFA_N];
        int aktif; bool kirli = true; float F = 1, K = 1; bool kisaEkran, kariyerAcik;
        GameRoot.EkranDurum sonDurum = (GameRoot.EkranDurum)(-1); bool sonGorunur = true, sonAzalt;
        Rect sonSafe; float sonPw = -1, sonPh = -1, safeUst, safeAlt, safeSol, safeSag;

        public int AktifSayfa { get { return aktif; } }
        public bool KariyerAcik { get { return kariyerAcik; } }
        public VisualElement KokEleman { get { return kok; } }

        public static MenuKok Kur(GameRoot r)
        {
            var g = new GameObject("menu_ui"); g.SetActive(false); g.transform.SetParent(r.transform, false);
            var m = g.AddComponent<MenuKok>(); m.root = r; m.doc = g.AddComponent<UIDocument>(); m.doc.panelSettings = m.Panel();
            MenuSes.Kur(g.transform);
            g.SetActive(true); if (m.doc.rootVisualElement != null) m.Iskelet(); return m;   // kök henüz yoksa Update'te kurulur
        }

        PanelSettings Panel()
        {
            var p = Resources.Load<PanelSettings>("ui/padel_panel"); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); p.name = "padel_panel_calisma"; }
            OlcekKur(p);
            p.sortingOrder = 10;
            if (p.themeStyleSheet == null) { var tema = Resources.Load<ThemeStyleSheet>("ui/padel_tema"); if (tema != null) p.themeStyleSheet = tema; }
            temaYok = p.themeStyleSheet == null;
            if (temaYok) Debug.LogError("Padel menü: Resources/ui/padel_tema.tss yok; yerleşik yazı tipine düşülüyor");
            return p;
        }

        // 1 birim = 1 pt, her ekranda (şartname 2026-12-26): referans genişlik ekranın pt genişliği. Eskiden 350 birim ekrana
        // geriliyordu; aynı düğme SE'de 44, büyük telefonda 60 pt oluyor, tablette yazılar iki katına çıkıyordu.
        static void OlcekKur(PanelSettings p)
        {
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 0;
            int g = Mathf.Max(240, Mathf.RoundToInt(Ayar.EkranPt())); p.referenceResolution = new Vector2Int(g, Mathf.RoundToInt(g * 2.1f));
        }

        void Iskelet()
        {
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore;
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            uss = StilSayfasi(); if (uss != null) r.styleSheets.Add(uss); else Debug.LogError("Padel menü: Resources/ui/padel_menu.uss yok ya da boş");
            kok = Y("pk-kok", r); kok.name = "padel_menu"; kok.pickingMode = PickingMode.Ignore;
            kok.style.display = DisplayStyle.None; sonGorunur = false;   // açılışın üstünde bir kare bile görünmesin
            if (temaYok)
            {   // tema yoksa yazı tipi de yok: yerleşik çalışma zamanı yazı tipi (Unity 2022.2+ adı LegacyRuntime.ttf, öncesi Arial.ttf)
                Font f = null;
                try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { }
                if (f == null) try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { }
                if (f != null) kok.style.unityFontDefinition = FontDefinition.FromFont(f);
            }
            govde = Sabit("pk-govde", kok);
            ust = Sabit("pk-ust", govde);
            gorunum = Sabit("pk-gorunum", govde);
            serit = Sabit("pk-serit", gorunum);
            for (int i = 0; i < SAYFA_N; i++) { sayfa[i] = Sabit("pk-sayfa", serit); sayfa[i].style.left = Length.Percent(100 * i); }
            // alt gezinme: glif hapı + ad; seçili sekme limon hap + kalın yazı (yalnız renk değil: hap şekli ve ağırlık)
            sekmeCubugu = Y("pk-sekmeler", govde);
            var sic = Sabit("pk-satirlar", sekmeCubugu); sic.AddToClassList("pk-sutun");
            for (int i = 0; i < SAYFA_N; i++)
            {
                int n = i; var s = Y("pk-sekme", sic); sekme[i] = s; s.name = "sekme_" + SEKME_AD[i];
                var hap = Sabit("pk-sekme-hap", s);
                hap.Add(i == 0 ? Ucgen(16) : i == 1 ? Kisi(17) : i == 2 ? Cubuklar(16) : Canta(16));
                sekmeYazi[i] = Yazi(SEKME_AD[i], 13, "pk-orta"); s.Add(sekmeYazi[i]);
                Bagla(s, () => SayfaAc(n, true));
            }
            sonucKatman = Sabit("pk-sonuc", kok); sonucKatman.style.display = DisplayStyle.None;
            kariyerKatman = Y("pk-katman", kok); kariyerKatman.AddToClassList("pk-kariyer"); kariyerKatman.AddToClassList("pk-gecis"); kariyerKatman.style.display = DisplayStyle.None;
            DurakKur(r);   // maç içi duraklatma katmanı (MenuDurak.cs), kökten ayrı: kok maçta gizli
            kuruldu = true; kirli = true; SayfaAc(aktif, false);
        }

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
        bool sahneAninda = true; float sonUiPay = 1f;
        void Update()
        {
            if (root == null) return;
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null) Iskelet(); return; }
            var d = root.Durum; bool gor = d != GameRoot.EkranDurum.Mac && !root.AcilisAcik;
            if (gor != sonGorunur)
            {
                sonGorunur = gor; kok.style.display = gor ? DisplayStyle.Flex : DisplayStyle.None;
                if (gor) { kirli = true; sahneAninda = true; bool az = HareketAzalt; if (az != sonAzalt) { sonAzalt = az; kok.EnableInClassList("az-hareket", az); } }
            }
            float uiPay = gor ? root.MenuUiPay : 1f; if (uiPay != sonUiPay) { sonUiPay = uiPay; kok.style.opacity = uiPay; kok.style.translate = new Translate(0, 14 * (1 - uiPay)); }   // tur 5c: giriş
            DurakGuncelle(); ErisimGuncelle();
            if (!gor) { parmak = -2; return; }
            if (d != sonDurum)
            {
                sonDurum = d; bool sonuc = d == GameRoot.EkranDurum.Sonuc; kirli = true; sahneAninda = true;
                if (sonuc && kariyerAcik) KariyerKapat(false);
                sonucKatman.style.display = sonuc ? DisplayStyle.Flex : DisplayStyle.None;
                govde.style.display = sonuc ? DisplayStyle.None : DisplayStyle.Flex;
                bool az = HareketAzalt; if (az != sonAzalt) { sonAzalt = az; kok.EnableInClassList("az-hareket", az); }
            }
            GuvenliAlan();
            if (kirli && sonPw > 0) { kirli = false; HepsiniKur(); }
            if (d == GameRoot.EkranDurum.Menu) Kaydirma();
            SahneBildir();
            if (d == GameRoot.EkranDurum.Sonuc) SayacGuncelle(Zaman.Dt);
            // Android geri tuşu: kariyer haritası kapanır; sonuç kartında "Devam"; menüde ilk sayfaya (Oyna'dayken sistemin kararı)
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (d == GameRoot.EkranDurum.Sonuc) root.MenuyeDon();
                else if (kariyerAcik) KariyerKapat(true);
                else if (aktif > 0) SayfaAc(0, true);
            }
        }

        // Hareketi azalt: oyunun ayarı ya da telefonunki (Ayar.cs).
        public static bool HareketAzalt { get { return Ayar.HareketAzalt; } }

        // Ayar ya da telefonun yazı boyu değişti (GameRoot.AyarDegisti, uygulamaya dönüş).
        public void AyarYenile()
        {
            if (!kuruldu) return;
            bool az = HareketAzalt; if (az != sonAzalt) { sonAzalt = az; kok.EnableInClassList("az-hareket", az); }
            sonPw = -1; kirli = true; durPw = -1;
        }

        // Güvenli alan (Screen.safeArea, alt-sol kökenli) panel birimine: s = panel genişliği / ekran genişliği. Sahne kenara kadar
        // görünür; içerik güvenli alanın içinde. Alt gezinme çubuğunun camı ekranın altına kadar iner, içeriği ev çubuğunun üstünde
        // kalır (iç boşluk = güvenli alt pay). Panel boyu değişince (döndürme, ekran turu oranları) ölçek ve ağaç yenilenir.
        void GuvenliAlan()
        {
            float pw = doc.rootVisualElement.layout.width, ph = doc.rootVisualElement.layout.height;
            if (float.IsNaN(pw) || pw <= 0 || float.IsNaN(ph) || ph <= 0 || Screen.width <= 0) return;
            var sa = Screen.safeArea;
            if (sa == sonSafe && Mathf.Abs(pw - sonPw) < .5f && Mathf.Abs(ph - sonPh) < .5f) return;
            bool boyut = Mathf.Abs(pw - sonPw) >= .5f || Mathf.Abs(ph - sonPh) >= .5f;
            sonSafe = sa; sonPw = pw; sonPh = ph;
            float s = pw / Screen.width;
            safeUst = Mathf.Max(0, Screen.height - sa.yMax) * s; safeAlt = Mathf.Max(0, sa.yMin) * s;
            safeSol = Mathf.Max(0, sa.xMin) * s; safeSag = Mathf.Max(0, Screen.width - sa.xMax) * s;
            govde.style.top = safeUst; govde.style.bottom = 0; govde.style.left = safeSol; govde.style.right = safeSag;
            sekmeCubugu.style.paddingBottom = Mathf.Max(8f, safeAlt);
            kariyerKatman.style.paddingTop = safeUst; kariyerKatman.style.paddingBottom = safeAlt;
            kariyerKatman.style.paddingLeft = safeSol; kariyerKatman.style.paddingRight = safeSag;
            sonucKatman.style.paddingTop = safeUst; sonucKatman.style.paddingLeft = safeSol; sonucKatman.style.paddingRight = safeSag;
            if (boyut)
            {   // yazı telefonun boyuyla (F), glifler onunla ama en çok ×1,5 (K). Kısa ekranda (SE) yalnız dev rakam küçülür.
                float ic = ph - (Screen.height - sa.height) * s;
                F = Ayar.YaziOlcek; K = Mathf.Min(F, 1.5f); kisaEkran = ic < 640;
                var p = doc.panelSettings; if (p != null) OlcekKur(p);
                // kenar 16; 600 pt'den geniş ekranda 24, 840'tan genişte 32
                var r = doc.rootVisualElement; r.EnableInClassList("pk-en-dar", pw < 360); r.EnableInClassList("pk-en-orta", pw >= 600 && pw < 840); r.EnableInClassList("pk-en-genis", pw >= 840); r.EnableInClassList("pk-buyuk-yazi", F > 1.15f);
                sahneAninda = true;
            }
            kirli = true;
        }

        // ---- sahne bandı ----
        // Karakterin durduğu boşluk: üst şeridin altı ile sayfanın alt bloğunun (kart / alt sayfa) üstü, ekran oranı olarak (0 alt,
        // 1 üst). Değişince (sayfa, slot, ekran boyu, yazı ölçeği) GameRoot.SahnePoz kadrajı yeniden çözer; değişmeyen karede iş yok.
        // Oyna'da ayaklar kartın 10 birim üstünde biter (tam boy); Karakter ve Yetenekler'de dizler alt sayfa kenarına oturur.
        GameRoot.SahneTur sonTur = (GameRoot.SahneTur)(-1); float sonVu = -1, sonVa = -1;
        void SahneBildir()
        {
            if (sonPh <= 0) return;
            GameRoot.SahneTur t; VisualElement alt; float ustY;
            if (root.Durum == GameRoot.EkranDurum.Sonuc) { t = GameRoot.SahneTur.Sonuc; alt = sonucSheet; ustY = safeUst + 12; }
            else
            {
                int sf = kariyerAcik ? 0 : aktif;
                t = sf == 0 ? GameRoot.SahneTur.Oyna : sf == 2 ? GameRoot.SahneTur.Yetenek : sf == 3 ? GameRoot.SahneTur.Market
                  : slotSec == Slot.Sac ? GameRoot.SahneTur.KarakterUst : slotSec == Slot.Aksesuar ? GameRoot.SahneTur.KarakterAks
                  : slotSec == Slot.Sort || slotSec == Slot.Ayakkabi ? GameRoot.SahneTur.KarakterAlt : GameRoot.SahneTur.Karakter;
                alt = altBlok[sf]; ustY = ust.layout.height > 0 ? ust.worldBound.yMax + 8 : safeUst + 60;
            }
            if (alt == null || alt.panel == null) return;
            float h = alt.layout.height; if (float.IsNaN(h) || h <= 0) return;
            float altY = alt.worldBound.yMin - (t == GameRoot.SahneTur.Oyna ? 10 : 0);
            float vU = 1 - ustY / sonPh, vA = 1 - altY / sonPh;
            if (t == sonTur && Mathf.Abs(vU - sonVu) < .004f && Mathf.Abs(vA - sonVa) < .004f) return;
            sonTur = t; sonVu = vU; sonVa = vA;
            root.SahnePoz(t, vU, vA, sahneAninda || HareketAzalt); sahneAninda = false;
        }

        // ---- sayfalama ----
        public void SayfaAc(int i, bool anim)
        {
            i = Mathf.Clamp(i, 0, SAYFA_N - 1); bool degisti = i != aktif; int onceki = aktif; aktif = i;
            if (!kuruldu) return;   // ağaç henüz yok: Iskelet aktif sayfayı açar
            // Karakter'den çıkış: deneme geri alınır (satın alınmayan eşya karakterde kalmaz), seçim giyiliye döner
            if ((onceki == 1 || onceki == 3) && i != onceki) { root.DenemeBitir(true); esyaSec = -1; setSec = -1; kirli = true; }
            if (i == 1 && esyaSec >= 0 && root.Durum == GameRoot.EkranDurum.Menu) root.Dene(slotSec, esyaSec);
            if (i == 3 && root.Durum == GameRoot.EkranDurum.Menu && root.Ilerleme != null)
            { if (setSec < 0) setSec = VarsayilanSet(root.Ilerleme); if (!root.Ilerleme.SetGiyili(setSec)) root.DeneSet(setSec); }
            // 2026-12-11: .az-hareket yalnız Hareketi azalt ayarını yansıtır. Eskiden hareketsiz sayfa açılışı (ilk kurulum) da bu
            // sınıfı koyuyordu ve kullanıcı ilk kez sekme değiştirene dek basış ve katman geçişleri kapalı kalıyordu. Hareketsiz
            // açılış artık yalnız şeridin bu tek geçişini keser (.pk-aninda, 100 ms sonra kalkar).
            bool az = HareketAzalt; if (az != sonAzalt) { sonAzalt = az; kok.EnableInClassList("az-hareket", az); }
            if (!anim)
            {
                sahneAninda = true;   // ekran turu ve ilk kurulum: kamera da kesmeyle (kareler yarım kalmış süzülme çekmesin)
                serit.AddToClassList("pk-aninda"); serit.schedule.Execute(() => serit.RemoveFromClassList("pk-aninda")).StartingIn(100);
            }   // anim kapalıysa (ekran turu, ilk kurulum) geçiş anında
            serit.style.translate = new Translate(Length.Percent(-100f * i), 0, 0);
            for (int k = 0; k < SAYFA_N; k++)
            {
                sekme[k].EnableInClassList("pk-sekme--secili", k == i);
                sekmeYazi[k].EnableInClassList("pk-kalin", k == i);   // seçili: hap + kalın yazı (yalnız renk değil)
            }
            if (degisti && anim) Titresim.Cal(Hap.Hafif, .35f);
            if (degisti && anim && i == 2) root.SahneKlip(YetenekKlip(yetSec), .25f);   // yetenek sayfası açılınca seçili vuruş bir kez
        }

        // Yatay kaydırma (eski Input; UI Toolkit olay sırasına bağlı değil). iOS sol kenar geri hareketiyle çakışmasın diye kenardan
        // 24 pt içeride başlayan dokunuş sayılır. Yatay hareket 12 birimi geçince "kaydırıyor" bayrağı düğmelerin tıkını yutar
        // (geniş kartın üstünden kaydırınca kart açılmasın). Bırakınca 56 birim ve yatay baskınsa sayfa değişir.
        // 2026-12-11: eşya şeridi (yatay ScrollView) kendi kaydırmasını yapar; orada başlayan dokunuş sayfa değiştirmez. Kariyer
        // haritası açıkken yalnız sol kenardan sağa kaydırma sayılır ve haritayı kapatır (iOS geri hareketinin karşılığı).
        int parmak = -2; Vector2 basYer; bool kaydiriyor, kenarGeri, karusel; float kaydirmaBitti = -1;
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
                bool solKenar = p.x < kenar, kenarda = solKenar || p.x > Screen.width - kenar;
                kenarGeri = false;
                if (kariyerAcik) { if (solKenar) { kenarGeri = true; basYer = p; kaydiriyor = false; } else { kenarParmak = parmak; parmak = -3; } return; }
                if (kenarda) { kenarParmak = parmak; parmak = -3; return; }   // sistem hareketi
                karusel = Engelde(p, s);   // eşya şeridi: sayfa değişmez ama sürükleme kartın tıkını yutar
                basYer = p; kaydiriyor = false; return;
            }
            if (parmak == -3) { if (bit) parmak = -2; return; }
            float dx = (p.x - basYer.x) * s, dy = (p.y - basYer.y) * s;
            if (!kaydiriyor && Mathf.Abs(dx) > 12 && Mathf.Abs(dx) > Mathf.Abs(dy) * 1.4f) kaydiriyor = true;
            if (!bit) return;
            if (kaydiriyor)
            {
                kaydirmaBitti = Time.unscaledTime;
                if (kenarGeri) { if (dx > 56) KariyerKapat(true); }
                else if (!karusel && Mathf.Abs(dx) > 56) SayfaAc(aktif + (dx < 0 ? 1 : -1), true);
            }
            kaydiriyor = false; kenarGeri = false; karusel = false; parmak = -2;
        }
        int kenarParmak = -9;
        // Dokunuş eşya şeridinin içinde mi (panel koordinatı: x · s, (ekran boyu − y) · s)?
        bool Engelde(Vector2 p, float s)
        {
            var hs = aktif == 1 ? karuselSv : aktif == 3 ? marketSv : null;   // 2026-12-13: Market set şeridi de
            if (aktif == 1 && raySv != null && raySv.panel != null) { var rb = raySv.worldBound; if (rb.Contains(new Vector2(p.x * s, (Screen.height - p.y) * s))) return true; }
            if (hs == null || hs.panel == null) return false;
            var b = hs.worldBound; float x = p.x * s, y = (Screen.height - p.y) * s;
            return b.Contains(new Vector2(x, y));
        }

        // ---- katmanlar ----
        void KatmanAc(VisualElement k, bool anim)
        {
            k.style.display = DisplayStyle.Flex;
            if (anim && !HareketAzalt) { k.AddToClassList("pk-giris"); k.schedule.Execute(() => k.RemoveFromClassList("pk-giris")).StartingIn(16); }
            else k.RemoveFromClassList("pk-giris");
        }
        void KariyerAc(bool anim)
        {
            if (root.Ilerleme == null) return;
            katman = 0; kariyerAcik = true; KariyerKur(root.Ilerleme); KatmanAc(kariyerKatman, anim);
        }
        void KariyerKapat(bool anim)
        {
            if (!kariyerAcik) return;
            kariyerAcik = false; kariyerKatman.style.display = DisplayStyle.None; kariyerKatman.Clear();
            if (anim) Titresim.Cal(Hap.Hafif, .3f);
        }

        // ---- dış çağrılar ----
        public void Kirlet() { kirli = true; }
        // Ekran turu: kariyer haritası (hareketsiz açılış).
        public void TurKariyer(bool ac) { if (ac) KariyerAc(false); else KariyerKapat(false); }
    }
}
