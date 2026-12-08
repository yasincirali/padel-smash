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

        // ---- Geçici skor yazısı (IMGUI). Kalıcı HUD ve menüler UI Toolkit ile yazılacak: IMGUI'de VoiceOver etiketi ve
        // yazı ölçeği yok (Birdie envanteri, tuzak 8). Burada yalnız iskeletin cihazda okunabilmesi için. ----
        GUIStyle stil;
        void OnGUI()
        {
            if (mac == null || AcilisAcik) return;
            if (stil == null) { stil = new GUIStyle(GUI.skin.label); stil.alignment = TextAnchor.MiddleCenter; stil.fontStyle = FontStyle.Bold; stil.normal.textColor = Color.white; }
            float u = Screen.height / 640f; Rect g = Screen.safeArea; float ust = Screen.height - g.yMax;
            var sk = mac.skor;
            string puan = sk.TieBreakMi || sk.SuperTieBreakMi ? sk.TieBreakPuan(0) + " - " + sk.TieBreakPuan(1) : PUAN[Mathf.Clamp(sk.EkranIndeksi(0), 0, 4)] + " - " + PUAN[Mathf.Clamp(sk.EkranIndeksi(1), 0, 4)];
            stil.fontSize = Mathf.RoundToInt(22 * u);
            GUI.Label(new Rect(0, ust + 8 * u, Screen.width, 30 * u), puan, stil);
            stil.fontSize = Mathf.RoundToInt(13 * u);
            GUI.Label(new Rect(0, ust + 36 * u, Screen.width, 20 * u), "Oyun " + sk.SetOyunu(0) + " - " + sk.SetOyunu(1), stil);
            if (mesajT > 0 && mesaj.Length > 0) { stil.fontSize = Mathf.RoundToInt(20 * u); GUI.Label(new Rect(0, Screen.height * .36f, Screen.width, 34 * u), mesaj, stil); }
            else if (mac.faz == Faz.ServisBekle && mac.servisci == 0 && mac.araT <= 0) { stil.fontSize = Mathf.RoundToInt(14 * u); GUI.Label(new Rect(0, Screen.height * .78f, Screen.width, 24 * u), "Servis için yukarı kaydır", stil); }
            else if (mac.faz == Faz.Bitti) { stil.fontSize = Mathf.RoundToInt(14 * u); GUI.Label(new Rect(0, Screen.height * .44f, Screen.width, 24 * u), "Yeni maç için dokun", stil); }
        }
    }
}
