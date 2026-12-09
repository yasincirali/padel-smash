// Oyunun kökü (Birdie GameRoot kalıbı): sahne boş, her şey burada koddan kurulur. İlk iskelet (2026-12-08): tek maç,
// kamera, kort, top, dört yer tutucu sporcu, kaydırma girdisi, olayların ses kanalı ve geçici skor yazısı.
// Hesap Core'da: burası Mac.Guncelle çağırır, sporcu/top alanlarını çizer, olay kuyruğunu sese ve yazıya çevirir.
// Henüz yok (sıradaki işler): menüler ve kalıcı HUD (UI Toolkit), haptic (Birdie Yerel), gerçek karakter ve klipler,
// kalite ayarı (Birdie Kalite), ekran turu (-bsekran), kariyer/ekonomi katmanları.
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class GameRoot : MonoBehaviour
    {
        Camera cam; Mac mac; TopView topV; public Mac Mac { get { return mac; } }  readonly SporcuView[] sporcuV = new SporcuView[4]; Sfx sfx;
        string mesaj = ""; float mesajT; bool duraklat;
        Acilis acilis; public bool AcilisAcik { get { return acilis != null && acilis.Acik; } } public string SporcuTani(int i) { return sporcuV[i] != null ? sporcuV[i].Tani : "yok"; }
        public int AcilisLamba { get { return acilis != null ? acilis.YananLamba : 4; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { new GameObject("Padel").AddComponent<GameRoot>(); }

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var cg = new GameObject("kamera"); cg.transform.SetParent(transform, false); cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Kit.Hex("#050c1c"); cam.nearClipPlane = .2f; cam.farClipPlane = 120; cam.fieldOfView = 40;
            var lg = new GameObject("isik"); lg.transform.SetParent(transform, false); var sun = lg.AddComponent<Light>(); sun.type = LightType.Directional;
            // Gece: tek yönlü ışık projektörlerin toplamını temsil eder (hafif soğuk beyaz), ortam koyu lacivert. Dört ayrı spot yerine
            // tek ışık: mobilde piksel ışığı sayısı ve gölge maliyeti artmasın.
            sun.intensity = 1.05f; sun.color = Kit.Hex("#eaf1ff"); sun.shadows = LightShadows.Soft; sun.shadowStrength = .5f; lg.transform.rotation = Quaternion.Euler(62, -24, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Kit.Hex("#3b4a6b");
            QualitySettings.shadowDistance = 45; QualitySettings.antiAliasing = 4;
            // Fizik adımı kapalı: top ve sporcular Core'da, Rigidbody/Raycast yok (Birdie 2026-11-12 kararı).
#if UNITY_2022_2_OR_NEWER
            Physics.simulationMode = SimulationMode.Script;
#else
            Physics.autoSimulation = false;
#endif
            KortView.Build(transform); CevreView.Build(transform); topV = TopView.Build(transform); sfx = Sfx.Build(transform);
            if (EkranTuru.Dizin() != null)
            {   // Yalnız CI (-bsekran <klasör>). xvfb'de pencere odak almaz ve ekran 0 Hz'dir: arka planda çalışma ve dikey
                // eşitleme kapalı olmazsa oyuncu ilk karede bekler (PR 1 ilk koşusu: tur başladı, hiç kare çekilmedi).
                Application.runInBackground = true; QualitySettings.vSyncCount = 0;
                gameObject.AddComponent<EkranTuru>().root = this;
            }
            YeniMac();
            // Açılış: sahne Awake'te eşzamanlı kurulduğu için yükleme burada bitmiştir (Ilerleme 1). Karakter, klip ve menü
            // yüklemesi gelince aşamalar Ilerleme'ye yazılır; lambalar ona göre yanar.
            acilis = Acilis.Build(transform); if (acilis != null) acilis.Ilerleme = 1f;
        }

        void YeniMac() { YeniMac(new MacAyar { tohum = (uint)System.Environment.TickCount | 1u }); }
        public void YeniMac(MacAyar ayar)
        {
            mac = new Mac(ayar);
            Color biz = Kit.Hex("#f2f4f7"), onlar = Kit.Hex("#e4572e");
            for (int i = 0; i < 4; i++)
            {
                if (sporcuV[i] != null) Destroy(sporcuV[i].gameObject);
                sporcuV[i] = SporcuView.Build(transform, mac.s[i], i < 2 ? biz : onlar);
            }
            mesaj = ""; KadrajKur();
        }

        // Kadraj: dikey ekranda 10 m genişliğindeki kortun yakın köşeleri ve uzak duvarın üstü görünsün. Eğim sabit, uzaklık
        // ekran oranına göre aranır (düz perspektif; Birdie tuzağı: kaydırılmış izdüşüm kortu çarpıtır).
        // 2026-12-08 ilk gerçek render (ekran-sonuc r2): 40° eğim + 55° açıyla kort telefonda ekranın yalnız orta üçte
        // birini dolduruyordu (genişlik sınırlıyor, boy kısalıyor). 54° eğim + 40° açı kortu boyuna ~%68'e çıkarır.
        int kadrajW, kadrajH;
        void KadrajKur()
        {
            kadrajW = Screen.width; kadrajH = Screen.height;
            float aspect = Mathf.Max(.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            const float EGIM = 54f; Vector3 hedef = new Vector3(0, 0, -.5f);
            cam.transform.rotation = Quaternion.Euler(EGIM, 0, 0); Vector3 ileri = cam.transform.forward;
            float ty = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), tx = ty * aspect;
            for (float d = 14; d <= 100; d += .5f)
            {
                Vector3 pos = hedef - ileri * d; cam.transform.position = pos;
                if (Sigar(new Vector3(Kort.YARI_EN + .4f, 0, -Kort.YARI_BOY - .6f), tx * .97f, ty * .9f) && Sigar(new Vector3(Kort.YARI_EN, Kort.ARKA_UST, Kort.YARI_BOY), tx * .97f, ty * .74f)) break;
            }
        }
        bool Sigar(Vector3 nokta, float tx, float ty)
        {
            Vector3 k = cam.transform.InverseTransformPoint(nokta);
            return k.z > .5f && Mathf.Abs(k.x) / k.z <= tx && Mathf.Abs(k.y) / k.z <= ty;
        }

        void Update()
        {
            if (Screen.width != kadrajW || Screen.height != kadrajH) KadrajKur();
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (!duraklat && !AcilisAcik)
            {
                if (!mac.ayar.insanBot) Girdi();
                mac.Guncelle(dt);
                Olaylar();
            }
            topV.Ciz(mac.top);
            for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, dt);
            if (mesajT > 0) mesajT -= dt;
        }

        void OnApplicationPause(bool p) { duraklat = p; }

        // ---- Girdi: tek parmak. Birdie dersleri: parmak fingerId ile izlenir (GetTouch(0) kenardaki başparmağa takılır),
        // ölçüler 640 px referans yüksekliğe çevrilir ki küçük ve büyük ekranda aynı kaydırma aynı vuruşu versin. ----
        struct Iz { public float x, y, t; }
        readonly List<Iz> iz = new List<Iz>(64); int parmak = -1; bool basili; Vector2 basYer; float basT;

        void Girdi()
        {
            Vector2 pos = Vector2.zero; bool down = false, up = false;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (parmak < 0 && t.phase == TouchPhase.Began) parmak = t.fingerId;
                    if (t.fingerId != parmak) continue;
                    pos = t.position; down = t.phase == TouchPhase.Began; up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                    Isle(pos, down, up); if (up) parmak = -1; return;
                }
                return;
            }
            parmak = -1;
            if (Input.GetMouseButtonDown(0)) Isle(Input.mousePosition, true, false);
            else if (Input.GetMouseButtonUp(0)) Isle(Input.mousePosition, false, true);
            else if (Input.GetMouseButton(0)) Isle(Input.mousePosition, false, false);
        }

        void Isle(Vector2 ham, bool down, bool up)
        {
            float k = 640f / Mathf.Max(1, Screen.height), ms = Time.unscaledTime * 1000f;
            var p = new Iz { x = ham.x * k, y = (Screen.height - ham.y) * k, t = ms };   // y aşağı artar (Core: yukarı kaydırma dy < 0)
            if (down) { iz.Clear(); basili = true; basYer = new Vector2(p.x, p.y); basT = ms; if (mac.faz == Faz.Bitti) { YeniMac(); basili = false; return; } }
            if (!basili) return;
            if (iz.Count < 64) iz.Add(p); else iz[63] = p;
            if (!up) return;
            basili = false; if (iz.Count == 0) return;
            // Son 90 ms'nin vektörü ve hızı (Birdie SwipeVec).
            var son = iz[iz.Count - 1]; var a = iz[0];
            for (int i = 0; i < iz.Count; i++) if (son.t - iz[i].t <= 90) { a = iz[i]; break; }
            float sure = Mathf.Max(16, son.t - a.t), dx = son.x - a.x, dy = son.y - a.y, hiz = Mathf.Sqrt(dx * dx + dy * dy) / sure;
            float toplam = Vector2.Distance(basYer, new Vector2(son.x, son.y));
            bool tap = toplam < 12 && ms - basT < 260;
            // Kavis: kaydırmanın ilk ve son yarısının yönü 0,8 rad'dan fazla ayrışıyorsa kesik (víbora / slice).
            bool kavis = false;
            if (iz.Count >= 6)
            {
                var o = iz[iz.Count / 2]; var b = iz[0];
                float a1 = Mathf.Atan2(o.y - b.y, o.x - b.x), a2 = Mathf.Atan2(son.y - o.y, son.x - o.x);
                kavis = Mathf.Abs(Mathf.DeltaAngle(a1 * Mathf.Rad2Deg, a2 * Mathf.Rad2Deg)) > 46 && toplam > 40;
            }
            if (mac.faz == Faz.ServisBekle) { if (!tap) mac.KaydirServis(dx, dy, hiz); return; }
            // İsabet: dokunuşun başladığı yer topun ekrandaki yerine ne kadar yakın.
            Vector3 ts = cam.WorldToScreenPoint(Kit.W(mac.top.x, mac.top.y, mac.top.z));
            float mesafe = Vector2.Distance(basYer, new Vector2(ts.x * k, (Screen.height - ts.y) * k));
            mac.Kaydir(new Kaydirma { dx = dx, dy = tap ? -1 : dy, speed = hiz, dist = mesafe, R = 46, tap = tap, curved = kavis });
        }

        // ---- Olaylar: Core kuyruğu → ses + yazı. (His kanalı Birdie Yerel taşınınca aynı yere bağlanır.) ----
        static readonly string[] PUAN = { "0", "15", "30", "40", "AV" };
        void Olaylar()
        {
            for (int i = 0; i < mac.olguN; i++)
            {
                var e = mac.olgu[i];
                switch (e.tur)
                {
                    case Ev.Vurus: sfx.Vurus(e.a); if (e.kim == 0 && e.isabet == Isabet.TamOrta) Mesaj("Tam orta!", .7f); break;
                    case Ev.Zemin: sfx.Zemin(e.a); break;
                    case Ev.Cam: sfx.Cam(e.a); break;
                    case Ev.Tel: sfx.Tel(e.a); break;
                    case Ev.File: case Ev.Bant: sfx.File(); break;
                    case Ev.Sayi: sfx.Sayi(e.kim == 0); Mesaj(NedenYazi(e.neden, e.kim == 0), 1.1f); break;
                    case Ev.ServisHata: Mesaj("Servis hatası", .8f); break;
                    case Ev.CiftHata: Mesaj("Çift hata", 1f); break;
                    case Ev.Let: Mesaj("Tekrar", .8f); break;
                    case Ev.Mac: Mesaj(e.kim == 0 ? "Maçı kazandın" : "Maç rakibin", 99); break;
                }
            }
            mac.OlaylariBosalt();
        }
        void Mesaj(string m, float sure) { mesaj = m; mesajT = sure; }
        static string NedenYazi(Neden n, bool benim)
        {
            switch (n)
            {
                case Neden.DisariCikti: return benim ? "Kort dışına çıkardın!" : "Top kort dışına çıktı";
                case Neden.File: return "Fileye takıldı";
                case Neden.Aut: case Neden.DuvarDogrudan: return "Dışarıda";
                case Neden.KendiTeli: case Neden.KendiZemini: return "Hatalı vuruş";
                default: return benim ? "Sayı sizin" : "Sayı rakibin";
            }
        }

        // ---- Skor tabelası (2026-12-09; yasin'e üç yerleşim soruldu, yanıt beklenirken önerilen "A köşe tabela" kuruldu:
        // sol üstte iki satırlı yayın tabelası, altta ipucu hapı). Hâlâ IMGUI: VoiceOver etiketi ve sistem yazı ölçeği yok
        // (Birdie envanteri, tuzak 8); menülerle birlikte UI Toolkit'e taşınacak. Birdie tuzakları: yazı boyu karede
        // değişmez (dinamik font atlası yeniden kurulur → takılma), doku C# alanında tutulur (UnloadUnusedAssets silmesin),
        // metinler yalnız skor değişince yeniden kurulur (karede tahsisat yok). ----
        static readonly Color H_ZEMIN = new Color(.043f, .086f, .188f, .92f), H_YAZI = new Color(.957f, .945f, .918f), H_SOLUK = new Color(.78f, .81f, .89f), H_LIME = new Color(.843f, .949f, .235f), H_CIZGI = new Color(1, 1, 1, .14f);
        Texture2D hYuvarlak, hDaire; GUIStyle hKutu, hAd, hSayi, hPuan, hHap, hMesaj; int hEkran = -1, hImza = -1;
        readonly string[] hPuanY = new string[2], hOyunY = new string[2]; readonly string[,] hSetY = new string[2, Skor.MaksSet]; int hSet;
        static readonly string[] H_AD = { "Siz", "Rakipler" };
        static readonly string[] H_SAYI = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19", "20" };
        static string Sayi(int n) { return n >= 0 && n < H_SAYI.Length ? H_SAYI[n] : n.ToString(); }

        void HudKur(float u)
        {
            if (hYuvarlak == null)
            {   // köşesi yuvarlak beyaz doku (9 dilim) ve servis noktası; renk GUI.color ile verilir
                const int N = 32; const float R = 9;
                hYuvarlak = new Texture2D(N, N, TextureFormat.RGBA32, false); hDaire = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(R - x - .5f, x + .5f - (N - R))), dy = Mathf.Max(0, Mathf.Max(R - y - .5f, y + .5f - (N - R)));
                    hYuvarlak.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy) + .5f)));
                    float d = Mathf.Sqrt((x + .5f - N / 2f) * (x + .5f - N / 2f) + (y + .5f - N / 2f) * (y + .5f - N / 2f));
                    hDaire.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(N / 2f - d)));
                }
                hYuvarlak.Apply(); hDaire.Apply(); hYuvarlak.hideFlags = hDaire.hideFlags = HideFlags.HideAndDontSave;
            }
            hKutu = new GUIStyle(); hKutu.normal.background = hYuvarlak; hKutu.border = new RectOffset(10, 10, 10, 10);
            hAd = Yazi(13 * u, TextAnchor.MiddleLeft, FontStyle.Normal); hSayi = Yazi(13 * u, TextAnchor.MiddleCenter, FontStyle.Bold);
            hPuan = Yazi(14 * u, TextAnchor.MiddleCenter, FontStyle.Bold); hHap = Yazi(14 * u, TextAnchor.MiddleCenter, FontStyle.Bold); hMesaj = Yazi(20 * u, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        static GUIStyle Yazi(float boy, TextAnchor hiza, FontStyle st)
        {
            var g = new GUIStyle(); g.fontSize = Mathf.Max(9, Mathf.RoundToInt(boy)); g.alignment = hiza; g.fontStyle = st; g.normal.textColor = Color.white; g.clipping = TextClipping.Overflow; g.wordWrap = false; return g;
        }
        void Kutu(Rect r, Color c) { GUI.color = c; GUI.Box(r, GUIContent.none, hKutu); GUI.color = Color.white; }
        void Yaz(Rect r, string t, GUIStyle st, Color c) { GUI.color = c; GUI.Label(r, t, st); GUI.color = Color.white; }
        readonly GUIContent hIcerik = new GUIContent();
        void Hap(float merkezY, string t, GUIStyle st, float u)
        {
            hIcerik.text = t; Vector2 b = st.CalcSize(hIcerik); float w = b.x + 32 * u, h = Mathf.Max(44 * u, b.y + 18 * u);   // en az 44 pt: ileride dokunulur olursa hedef hazır
            Rect r = new Rect((Screen.width - w) / 2, merkezY - h / 2, w, h); Kutu(r, H_ZEMIN); Yaz(r, t, st, H_YAZI);
        }

        void OnGUI()
        {
            if (mac == null || AcilisAcik || Event.current.type != EventType.Repaint) return;
            float u = Mathf.Min(Screen.width / 390f, Screen.height / 845f); int ekran = Screen.width * 8192 + Screen.height;
            if (hEkran != ekran || hKutu == null) { hEkran = ekran; HudKur(u); }
            var sk = mac.skor; bool tb = sk.TieBreakMi || sk.SuperTieBreakMi;
            int imza = sk.TamamlananSet;
            for (int t = 0; t < 2; t++) imza = imza * 31 + (tb ? 50 + sk.TieBreakPuan(t) : sk.EkranIndeksi(t)) * 7 + sk.SetOyunu(t);
            if (imza != hImza)
            {   // metinler yalnız skor değişince kurulur
                hImza = imza; hSet = Mathf.Min(sk.TamamlananSet, Skor.MaksSet);
                for (int t = 0; t < 2; t++)
                {
                    hPuanY[t] = tb ? Sayi(sk.TieBreakPuan(t)) : PUAN[Mathf.Clamp(sk.EkranIndeksi(t), 0, 4)]; hOyunY[t] = Sayi(sk.SetOyunu(t));
                    for (int i = 0; i < hSet; i++) hSetY[t, i] = Sayi(sk.SetSkoru(t, i));
                }
            }
            Rect g = Screen.safeArea; float ust = Screen.height - g.yMax, alt = g.yMin;   // safeArea alt-sol kökenli, IMGUI üst-sol
            // tabela: [nokta][ad][biten setler][oyun][puan]
            float sat = 30 * u, adW = 74 * u, sutun = 22 * u, puanW = 34 * u, ic = 8 * u;
            float w = ic + 10 * u + adW + (hSet + 1) * sutun + puanW + ic, x0 = g.xMin + 16 * u, y0 = ust + 12 * u;
            Kutu(new Rect(x0, y0, w, sat * 2), H_ZEMIN);
            GUI.color = H_CIZGI; GUI.DrawTexture(new Rect(x0, y0 + sat - .5f, w, 1), Texture2D.whiteTexture); GUI.color = Color.white;
            int servisTaraf = mac.servisci / 2; bool servisGoster = mac.faz != Faz.Bitti;
            for (int t = 0; t < 2; t++)
            {
                float y = y0 + t * sat, x = x0 + ic;
                if (servisGoster && t == servisTaraf) { GUI.color = H_LIME; GUI.DrawTexture(new Rect(x, y + sat / 2 - 3.5f * u, 7 * u, 7 * u), hDaire); GUI.color = Color.white; }
                x += 10 * u; Yaz(new Rect(x, y, adW, sat), H_AD[t], hAd, H_YAZI); x += adW;
                for (int i = 0; i < hSet; i++) { Yaz(new Rect(x, y, sutun, sat), hSetY[t, i], hSayi, H_SOLUK); x += sutun; }
                Yaz(new Rect(x, y, sutun, sat), hOyunY[t], hSayi, H_YAZI); x += sutun;
                Rect pk = new Rect(x + 2 * u, y + 5 * u, puanW - 4 * u, sat - 10 * u); Kutu(pk, H_YAZI); Yaz(pk, hPuanY[t], hPuan, new Color(.043f, .086f, .188f));
            }
            // sayı sonucu ortada, ipucu altta (güvenli alanın içinde)
            if (mesajT > 0 && mesaj.Length > 0) Hap(Screen.height * .38f, mesaj, hMesaj, u);
            else if (mac.faz == Faz.ServisBekle && mac.servisci == 0 && mac.araT <= 0) Hap(Screen.height - alt - 56 * u, "Servis için yukarı kaydır", hHap, u);
            else if (mac.faz == Faz.Bitti) Hap(Screen.height * .46f, "Yeni maç için dokun", hHap, u);
        }
    }
}
