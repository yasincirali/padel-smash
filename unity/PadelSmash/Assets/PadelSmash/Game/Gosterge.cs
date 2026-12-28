// Oyun göstergeleri (2026-12-10, yasin cihaz testi: "padelde top perspektifini anlayamıyorum özellikle padelde"; "ikisinde de tam
// ne zaman vurmalıyım oyuncu bunu anlayabilmeli"). Yalnız SUNUM: Core'un vuruş başına bir kez yaptığı tahmin ve plandan okur
// (Mac.inis*, planT, planTamBas/Son, planErisBas/Son, IdealKalan, sonKaydirma*), karede yeniden benzetim yapmaz.
// Topun kendi okunurluğu (büyük çizim, kenar, gölge, yükseklik çubuğu) TopView'da; burada topun NEREYE ve NE ZAMAN geleceği.
//
// Birdie'den alınanlar (birdie-smash yalnız okundu):
//  - İniş halkası (ShuttleView "iniş halkası"): rakip topu bizim yarıya düşecekken tahmini ilk sekme noktasında sabit halka,
//    son .9 sn'de büzülen ikinci halka, son .35 sn'de ortada dolu nokta. Yetişiyorsan büzülen halka kalın ve noktalı, değilsen
//    ince: anlam biçimde de var, yalnız renkte değil (Birdie 2026-11-10 inceleme). Birdie halkayı topun düştüğü yerde
//    gösterir; padelde top sekip sonra vurulur, bu yüzden halka "topun yere değeceği yer" ve vuruş halkasından ayrıdır.
//  - Vuruş halesi (Hud.Halo): top erişimdeyken topun ekrandaki yerinde R yarıçaplı halka (R = GameRoot'un isabet yarıçapı,
//    46 px / 640) ve içte tam orta halkası (R × TAM_ORTA, Pro'da TAM_ORTA_PRO). Uzanmada halka kesikli. Core kademeyi tam olarak
//    "dokunuşun topa uzaklığı / R"den verdiği için hale doğrudur: iç halkanın içinden başlayan kaydırma tam ortadır.
//  - Pencere tıkı (GameRoot: pencere açılınca sfx.Tik + Yerel.Hap("tick")): burada tam orta aralığı açıldığı an (His.ZamanTik).
//  - Ekran dışı ok (KadrajIsaret): yüksek lob kadrajın üstüne çıkınca skor şeridinin altında, topun x'inde koyu kenarlı beyaz ok.
//  - Erken/geç yazısı (GameRoot ISKA_NEDEN): Birdie ıskada "Erken"/"Geç" der; burada her oyuncu kaydırmasından sonra.
//
// Vuruş halkası (padele özgü, "halka halkaya oturunca vur"): planlanan temas noktasının yerdeki izdüşümünde (topun gölgesi
// temasta tam oraya gelir) sabit hedef halka (R0 = 0,4 m) ve ona doğru büzülen halka. Yarıçap = R0 + K × (planT − saat),
// K = 1 m/sn, saat Core'un oyun saati: ağır çekimde ve vuruş duraklamasında halka da yavaşlar/durur. Halka planlanan temastan
// GORUN = 0,9 oyun sn önce 1,3 m'de belirir, planT'de hedefe oturur, sonra içine geçer. Kalınlık ve renk Core'un bölgesinden:
//   erişimden önce: ince beyaz (kaydırma vurmaz) · uzanma, erken: orta beyaz (en çok "iyi") · tam orta aralığı: kalın limon
//   + hedefin içi dolar (tam orta mümkün) · uzanma, geç: orta mercan · erişimden sonra: ince mercan, söner.
// Hedefin çevresindeki iki soluk halka tam orta aralığının sınırlarıdır (büzülen halka aralarındayken tam orta mümkün).
// Anlam yalnız renkte değil: halkanın hedefe göre yeri (geometri), kalınlık ve hedefin dolması.
// Tam orta aralığı Core'dan: planlanan alıcının durma noktasından top iç erişimde (r1) iken; kademe yine dokunuşun topa
// uzaklığıyla belirlenir (hale). İkisi birlikte: "halka limonken, topun iç halkasından kaydır" = tam zamanında.
//
// Kademe kuralı: Yardımlı ve Yarı yardımlı her şeyi gösterir. Pro iniş halkasını ve tam orta aralığı sınırlarını gizler; topun
// kendi ipuçları (büyük top, kenar, gölge, yükseklik çubuğu, ekran dışı ok), hale ve vuruş halkası kalır (zamanlamayı okumak
// Pro'da da oyunun dili; düşüş yerini kestirmek Pro'nun işi).
// Hareketi azalt: halkalar bilgi taşır, süs değil; büzülme zamanın kendisidir, kapanmaz (H12'den bilerek sapma: genişleyen
// süs halkası değil). Hale nabız atmaz (zaten atmıyor), sonuç yazısı büyüme animasyonsuz.
// Maliyet: 6 LineRenderer (ortak tek malzeme, renk köşe renginden), 2 quad, 48 noktalı önceden ayrılmış dizi; karede tahsisat yok,
// görünmeyen parça kapalı. IMGUI yalnız Repaint olayında, dokular ve stiller Build'de / ekran değişince.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class Gosterge : MonoBehaviour
    {
        // ---- ayar sabitleri ----
        const int N = 48;
        const float YUK = .02f;                       // zemin üstü (z-fighting olmasın; çizgiler .006–.01'de)
        const float INIS_R = .3f, INIS_BUZ = .75f, INIS_SN = .9f, INIS_NOKTA_SN = .35f;   // Birdie: 9/28 m halka, .9 sn büzülme, .35 sn dolgu
        const float R0 = .4f, K = 1f, GORUN = .9f, R_MIN = .05f, SONRA = .12f;          // vuruş halkası (m, m/sn, oyun sn)
        const float HALE_R = 46f;                     // GameRoot.Isle'deki isabet yarıçapı (640 px referans); değişirse ikisi birlikte
        const float SONUC_SN = .9f;
        static readonly Color LIME = Kit.Hex("#d7f23c"), MERCAN = Kit.Hex("#ff8a5c"), BEYAZ = new Color(.97f, .97f, 1f), ALTIN = new Color(1f, .82f, .23f);

        GameRoot root; Camera cam; TopView top; His his;
        LineRenderer inisHalka, inisBuz, hedef, bandDis, bandIc, halka;
        Transform inisNokta, hedefDolgu; Material noktaM, dolguM;
        readonly Vector3[] buf = new Vector3[N]; static readonly float[] COS = new float[N], SIN = new float[N];
        Texture2D radyal, haleTex, haleKesik, okTex;

        // Ekran turu sayaçları (her plan/vuruş için ilk görünüşte bir kez) ve tanı durumları.
        public int InisSayi, HalkaSayi, TikSayi;
        public bool InisGorunur { get; private set; }
        public bool HalkaGorunur { get; private set; }
        int inisPlan = -1, halkaPlan = -1, tikPlan = -1, sonKaydirma;
        // OnGUI için karede hesaplananlar.
        bool hale, haleUzanma, oyunda; float sonucT; bool temasBekle; string sonucYazi; bool sonucTam; Vector3 sonucYer;
        // Vuruş adı (2026-12-13, yasin "tüm vuruş tiplerini bir şekilde yapabilmek ve tutarlı"): oyuncunun her kaydırma vuruşunda
        // zamanlama yazısının üstünde ne çıktığı ("Bandeja", "Kesik drive"), jestin rengiyle (parmak izi ve rehberle aynı renk).
        // Oyuncu hangi kaydırmanın hangi vuruşu verdiğini her vuruşta görür; rehber tablosu ezber olmaz, maçta öğrenilir.
        float adT; string adYazi; Color adRenk = Color.white;
        public void VurusBildir(Vurus v, bool kesik, Jest j)
        {
            if (v == Vurus.Servis || j == Jest.Yok) return;
            adYazi = GameRoot.VurusAdi(v, kesik); adRenk = JestRenk(j); adT = SONUC_SN;
        }
        // Jest rengi: tek tablo (Gosterge parmak izi, vuruş adı, MenuRehber). Anlam yalnız renkte değil: ad ve rehber satırı da var.
        public static Color JestRenk(Jest j)
        {
            switch (j)
            {
                case Jest.Dokunus: return Kit.Hex("#f3efe4");
                case Jest.Hizli: return Kit.Hex("#ff7a52");
                case Jest.Yavas: return Kit.Hex("#7fd6ff");
                case Jest.Asagi: return Kit.Hex("#c9b4ff");
                case Jest.Kavis: return Kit.Hex("#5fe8c4");
                default: return Kit.Hex("#d7f23c");
            }
        }

        public void YaziSil() { sonucT = adT = 0; temasBekle = false; sonKaydirma = 0; }   // yeni maç: Core'un sayacı sıfırlanır; eskisi kalırsa maç "Geç" yazısıyla açılıyordu
        public static Gosterge Build(Transform kok, GameRoot root, Camera cam, TopView top, His his)
        {
            var g = new GameObject("gosterge"); g.transform.SetParent(kok, false); var v = g.AddComponent<Gosterge>();
            v.root = root; v.cam = cam; v.top = top; v.his = his; v.useGUILayout = false;
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; COS[i] = Mathf.Cos(a); SIN[i] = Mathf.Sin(a); }
            var m = Kit.Clear(Color.white);   // ortak: renk LineRenderer köşe renginden (Sprites/Default köşe rengini çarpar)
            v.inisHalka = v.Cizgi("inis", m); v.inisBuz = v.Cizgi("inis_buzul", m);
            v.hedef = v.Cizgi("vurus_hedef", m); v.bandDis = v.Cizgi("vurus_band_dis", m); v.bandIc = v.Cizgi("vurus_band_ic", m); v.halka = v.Cizgi("vurus_halka", m);
            v.radyal = Kit.RadialTex();
            v.noktaM = Kit.Clear(LIME, v.radyal); v.dolguM = Kit.Clear(new Color(LIME.r, LIME.g, LIME.b, .3f), v.radyal);
            v.inisNokta = Kit.Prim(PrimitiveType.Quad, "inis_nokta", g.transform, Vector3.zero, Vector3.one * .2f, v.noktaM).transform;
            v.hedefDolgu = Kit.Prim(PrimitiveType.Quad, "vurus_dolgu", g.transform, Vector3.zero, Vector3.one * R0 * 2.2f, v.dolguM).transform;
            v.inisNokta.rotation = v.hedefDolgu.rotation = Quaternion.Euler(90, 0, 0);
            v.inisNokta.gameObject.SetActive(false); v.hedefDolgu.gameObject.SetActive(false);
            v.haleTex = HaleTex(128, 4f, false); v.haleKesik = HaleTex(128, 4f, true); v.okTex = OkTex();
            return v;
        }

        // Zemine yatık kapalı çizgi (Birdie Kit.Line flat: transform 90° X, hizalama TransformZ).
        LineRenderer Cizgi(string ad, Material m)
        {
            var g = new GameObject(ad); g.transform.SetParent(transform, false); g.transform.rotation = Quaternion.Euler(90, 0, 0);
            var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = m; l.loop = true; l.useWorldSpace = true; l.alignment = LineAlignment.TransformZ;
            l.numCapVertices = 0; l.numCornerVertices = 0; l.positionCount = N;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false;
            return l;
        }
        void Daire(LineRenderer l, float cx, float cy, float r, float w, Color c)
        {
            for (int i = 0; i < N; i++) buf[i] = Kit.W(cx + COS[i] * r, cy + SIN[i] * r, YUK);
            l.SetPositions(buf); l.widthMultiplier = w; l.startColor = c; l.endColor = c; l.enabled = true;
        }
        static Color A(Color c, float a) { c.a = a; return c; }

        public void SayacSifirla() { InisSayi = HalkaSayi = TikSayi = 0; inisPlan = halkaPlan = tikPlan = -1; }

        // Kare başına (GameRoot.Update, TopView.Ciz'den sonra).
        public void Ciz(Mac m)
        {
            oyunda = m != null && root.Durum == GameRoot.EkranDurum.Mac && !root.AcilisAcik;
            bool insan = oyunda && (!m.ayar.insanBot || root.GostergeHep);
            bool pro = oyunda && m.ayar.yardim == Yardim.Pro;

            // ---- iniş halkası: rakibin topu bizim yarıya ilk kez sekecek ----
            bool inis = oyunda && !pro && m.faz == Faz.Ralli && m.kural.canli && m.kural.vuran == 1 && m.kural.sek == 0 && m.inisVar
                && !(m.alan >= 0 && m.planYetisir && m.planVole);   // vole planlandıysa top sekmeyecek: halka yanıltır
            float kalan = oyunda ? m.inisT - m.saat : 0; if (kalan < -.05f) inis = false;
            InisGorunur = inis; inisHalka.enabled = inisBuz.enabled = false; inisNokta.gameObject.SetActive(false);
            if (inis)
            {
                if (m.planNo != inisPlan) { inisPlan = m.planNo; InisSayi++; }
                Daire(inisHalka, m.inisX, m.inisY, INIS_R, .035f, A(BEYAZ, .75f));
                bool yetisir = m.alan >= 0 && m.alan < 2 && m.planYetisir;   // bizim çift yetişiyor
                if (kalan < INIS_SN)
                {
                    float f = Mathf.Max(0, kalan / INIS_SN);
                    Daire(inisBuz, m.inisX, m.inisY, INIS_R + INIS_BUZ * f, yetisir ? .07f : .03f, yetisir ? A(LIME, .85f) : A(BEYAZ, .55f));
                }
                if (kalan < INIS_NOKTA_SN && yetisir) { inisNokta.gameObject.SetActive(true); inisNokta.position = Kit.W(m.inisX, m.inisY, YUK + .001f); }
            }

            // ---- vuruş halkası: oyuncu planlanan alıcı ----
            bool vh = insan && m.InsanAlici && m.IdealKalan <= GORUN && m.saat <= m.planErisSon + SONRA;
            HalkaGorunur = vh; hedef.enabled = bandDis.enabled = bandIc.enabled = halka.enabled = false; hedefDolgu.gameObject.SetActive(false);
            if (vh)
            {
                if (m.planNo != halkaPlan) { halkaPlan = m.planNo; HalkaSayi++; }
                float t = m.saat, cx = m.planX, cy = m.planY;
                int bolge = t < m.planErisBas ? -2 : t < m.planTamBas ? -1 : t <= m.planTamSon && m.planTamVar ? 0 : t <= m.planErisSon ? 1 : 2;
                float r = Mathf.Max(R_MIN, R0 + K * m.IdealKalan);
                Daire(hedef, cx, cy, R0, .04f, A(BEYAZ, .95f));
                if (!pro && m.planTamVar)
                {   // tam orta aralığının sınırları: büzülen halkanın o anlardaki yarıçapı
                    float rd = R0 + K * (m.planT - m.planTamBas), ri = Mathf.Max(R_MIN, R0 - K * (m.planTamSon - m.planT));
                    if (rd - R0 > .02f) Daire(bandDis, cx, cy, rd, .02f, A(BEYAZ, .32f));
                    if (R0 - ri > .02f) Daire(bandIc, cx, cy, ri, .02f, A(BEYAZ, .32f));
                }
                float w; Color c;
                switch (bolge)
                {
                    case -2: w = .03f; c = A(BEYAZ, .55f); break;
                    case -1: w = .05f; c = A(BEYAZ, .9f); break;
                    case 0: w = .085f; c = LIME; break;
                    case 1: w = .05f; c = A(MERCAN, .85f); break;
                    default: w = .03f; c = A(MERCAN, .5f * Mathf.Clamp01(1 - (t - m.planErisSon) / SONRA)); break;
                }
                Daire(halka, cx, cy, r, w, c);
                if (bolge == 0) { hedefDolgu.gameObject.SetActive(true); hedefDolgu.position = Kit.W(cx, cy, YUK - .002f); }
                // Tık: tam orta aralığı açıldığı an, plan başına bir kez.
                if (bolge >= 0 && tikPlan != m.planNo) { tikPlan = m.planNo; if (bolge == 0) { TikSayi++; if (his != null) his.ZamanTik(); } }
            }

            // ---- hale (ekran uzayı, OnGUI çizer) ----
            bool uz = false; hale = insan && m.faz == Faz.Ralli && m.Erisim(m.s[0], out uz); haleUzanma = uz;

            // ---- son kaydırmanın sonucu ----
            if (oyunda && m.sonKaydirmaNo != sonKaydirma)
            {
                sonKaydirma = m.sonKaydirmaNo;
                string y = SonucYazi(m, out sonucTam);
                if (y != null && !m.ayar.insanBot) { sonucYazi = y; sonucT = SONUC_SN; if (!m.sonKaydirmaVurdu) adT = 0; sonucYer = root.SporcuYer(0); }
            }
            temasBekle = oyunda && root.TemasSaati.Kim == 0 && !root.TemasSaati.Vardi;   // tur 5a: raket topa varmadan söz yok
            if (!temasBekle) { if (sonucT > 0) sonucT -= Zaman.Dt; if (adT > 0) adT -= Zaman.Dt; }
            if (!oyunda) { sonucT = 0; adT = 0; hale = false; }
        }

        // Core'un kademesi ve bölgesi → tek kelime. Erken/geç Core'dan (sonKaydirmaBolge: planlanan temas çevresindeki erişim
        // bölgeleri); "iyi"/"tam" Core'un kademesi. Kötü kademe zamanlamadan değil dokunuşun topa uzaklığından gelir (IsabetOku):
        // ona "erken/geç" demek yalan olur, ne yapacağını söyler.
        static string SonucYazi(Mac m, out bool tam)
        {
            tam = false;
            if (float.IsNaN(m.sonKaydirmaFark) && !m.sonKaydirmaVurdu) return null;   // plan bizim değildi, vurmadı: söyleyecek söz yok
            if (!m.sonKaydirmaVurdu) return m.sonKaydirmaBolge < 0 || m.sonKaydirmaFark < 0 ? "Erken" : "Geç";
            switch (m.sonKaydirmaIsabet)
            {
                case Isabet.TamOrta: tam = true; return "Tam zamanında";
                case Isabet.Iyi: return m.sonKaydirmaBolge == -1 ? "Erken" : m.sonKaydirmaBolge == 1 ? "Geç" : "İyi";
                default: return "Topun üstünden kaydır";
            }
        }

        // ================= Ekran uzayı (IMGUI) =================
        GUIStyle yaziSt; int stEkran = -1;
        void OnGUI()
        {
            GUI.depth = 1;   // GameRoot'un skor şeridi ve mesajının arkasında
            if (Event.current.type != EventType.Repaint || !oyunda || cam == null) return;
            var m = root.Mac; if (m == null) return;
            float u = Mathf.Min(Screen.width / 390f, Screen.height / 845f); int ekran = Screen.width * 8192 + Screen.height;
            if (stEkran != ekran || yaziSt == null)
            {
                stEkran = ekran; yaziSt = new GUIStyle(); yaziSt.fontSize = Mathf.Max(11, Mathf.RoundToInt(19 * u)); yaziSt.fontStyle = FontStyle.Bold;
                yaziSt.alignment = TextAnchor.MiddleCenter; yaziSt.normal.textColor = Color.white; yaziSt.clipping = TextClipping.Overflow; yaziSt.wordWrap = false;
            }
            Vector3 sp = cam.WorldToScreenPoint(top.Yer); float px = sp.x, py = Screen.height - sp.y;

            // Hale: dış halka = isabet yarıçapı R, iç altın halka = tam orta (R × TamOrtaOran). Uzanmada dış halka kesikli.
            if (hale && sp.z > 0)
            {
                float R = HALE_R * Screen.height / 640f, ri = R * m.TamOrtaOran;
                GUI.color = A(LIME, .85f); GUI.DrawTexture(new Rect(px - R, py - R, 2 * R, 2 * R), haleUzanma ? haleKesik : haleTex);
                GUI.color = A(ALTIN, .95f); GUI.DrawTexture(new Rect(px - ri, py - ri, 2 * ri, 2 * ri), haleTex);
                GUI.color = Color.white;
            }

            // Ekran dışı ok: top skor şeridinin altındaki çizginin üstüne çıktıysa (yüksek lob), topun x'inde.
            Rect g = Screen.safeArea; float ust = Screen.height - g.yMax, sinir = ust + 92 * u;
            if (m.faz == Faz.Ralli && !m.top.disarda && sp.z > 0 && py < sinir + 24 * u)
            {
                float al = Mathf.Clamp01((sinir + 24 * u - py) / (40 * u)), w = 22 * u, h = 18 * u, x = Mathf.Clamp(px, g.xMin + w, g.xMax - w);
                GUI.color = new Color(1, 1, 1, .92f * al); GUI.DrawTexture(new Rect(x - w / 2, sinir - h, w, h), okTex); GUI.color = Color.white;
            }

            YaziCiz(u);
        }

        // Vuruş adı + zamanlama, TEK satır ve oyuncunun ayaklarının altında (tur 5a). Eskiden iki satır başın 2,3 m üstündeydi: vole ve
        // baş üstü vuruşta tam raketle topun üstüne düşüyor, temas anını örtüyordu (r74 karesi 360). Ayak altı boş zemindir; alt kenarda
        // koç ipucunun ve servis ipucunun üstünde kalır. Ölçü yalnız yazı ya da ekran değişince.
        readonly GUIContent icerik = new GUIContent(); string olcAd, olcSonuc; int olcEkran; float adW, sonucW;
        void YaziCiz(float u)
        {
            if (temasBekle) return;
            bool ad = adT > 0 && adYazi != null, so = sonucT > 0 && sonucYazi != null; if (!ad && !so) return;
            if (!ReferenceEquals(olcAd, adYazi) || !ReferenceEquals(olcSonuc, sonucYazi) || olcEkran != stEkran)
            {
                olcAd = adYazi; olcSonuc = sonucYazi; olcEkran = stEkran;
                icerik.text = adYazi ?? ""; adW = yaziSt.CalcSize(icerik).x; icerik.text = sonucYazi ?? ""; sonucW = yaziSt.CalcSize(icerik).x;
            }
            Vector3 ys = cam.WorldToScreenPoint(sonucYer); if (ys.z <= 0) return;
            Rect g = Screen.safeArea; float ara = ad && so ? 10 * u : 0, w = (ad ? adW : 0) + ara + (so ? sonucW : 0), h = 28 * u;
            float y = Mathf.Min(Screen.height - ys.y + 14 * u, Screen.height - g.y - (root.KocAcik ? 214 : 92) * u - h);
            float x = Mathf.Clamp(ys.x - w / 2, g.xMin + 10 * u, Mathf.Max(g.xMin + 10 * u, g.xMax - 10 * u - w));
            if (ad) { GolgeliYazi(new Rect(x, y, adW, h), adYazi, adRenk, Mathf.Clamp01(adT / .25f), u); x += adW + ara; }
            if (so) GolgeliYazi(new Rect(x, y, sonucW, h), sonucYazi, sonucTam ? LIME : BEYAZ, Mathf.Clamp01(sonucT / .25f), u);
            GUI.color = Color.white;
        }
        void GolgeliYazi(Rect r, string yazi, Color c, float a, float u)
        {
            Rect r2 = r; r2.x += 1.5f * u; r2.y += 1.5f * u;
            GUI.color = new Color(0, 0, 0, .75f * a); GUI.Label(r2, yazi, yaziSt); GUI.color = A(c, a); GUI.Label(r, yazi, yaziSt);
        }

        // ================= Dokular (Build'de bir kez) =================
        // Hale halkası: kalınlık piksel, koyu dış kenarla (her zeminde okunur); kesikli: 16 dilim, yarısı boş.
        static Texture2D HaleTex(int n, float kalin, bool kesik)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp; var px = new Color32[n * n];
            float R = n / 2f - 3;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy), e = Mathf.Abs(d - (R - kalin / 2));
                float ic = Mathf.Clamp01(kalin / 2 + .5f - e), dis = Mathf.Clamp01(kalin / 2 + 2f - e);
                if (kesik) { float a = Mathf.Atan2(dy, dx) / (Mathf.PI * 2) * 16; if (a - Mathf.Floor(a) > .55f) { ic = 0; dis = 0; } }
                byte v = (byte)(255 * ic); px[y * n + x] = new Color32(v, v, v, (byte)(255 * Mathf.Max(ic, dis * .6f)));
            }
            t.SetPixels32(px); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t;
        }
        // Birdie KadrajIsaret.OkTex: 64 px yukarı bakan üçgen, beyaz iç, koyu 5 px kenar.
        static Texture2D OkTex()
        {
            const int S = 64; var t = new Texture2D(S, S, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S]; Vector2 a = new Vector2(S / 2f, S - 4), b = new Vector2(4, 8), c = new Vector2(S - 4, 8);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float d = Mathf.Min(Kenar(p, a, b), Mathf.Min(Kenar(p, b, c), Kenar(p, c, a)));
                float al = Mathf.Clamp01(d + .5f); Color k = d > 5 ? Color.white : new Color(.03f, .06f, .12f);
                px[y * S + x] = new Color(k.r, k.g, k.b, al * (d > 5 ? 1 : .85f));
            }
            t.SetPixels32(px); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t;
        }
        static float Kenar(Vector2 p, Vector2 a, Vector2 b) { var v = b - a; var n = new Vector2(-v.y, v.x).normalized; return Vector2.Dot(p - a, n); }
    }
}
