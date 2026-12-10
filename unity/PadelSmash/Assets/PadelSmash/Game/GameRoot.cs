// Oyunun kökü (Birdie GameRoot kalıbı): sahne boş, her şey burada koddan kurulur. İlk iskelet (2026-12-08): tek maç,
// kamera, kort, top, dört yer tutucu sporcu, kaydırma girdisi, olayların ses kanalı ve geçici skor yazısı.
// Hesap Core'da: burası Mac.Guncelle çağırır, sporcu/top alanlarını çizer, olay kuyruğunu sese ve yazıya çevirir.
// Akış (2026-12-10, menü yön C): açılış → menü (UI Toolkit, Game/UI/MenuKok) → "Oyna" kariyer maçı → maç sonu kartı → menü.
// Durum tek alanda (Durum): Menu ve Sonuc'ta benzetim durur ve oyun girdisi kapalıdır, IMGUI skor şeridi yalnız Mac'ta çizilir.
// İlerleme Core/Ilerleme; PlayerPrefs "ps_ilerleme"ye yalnız maç bitince ve satın alma/giyme/yükseltmede yazılır, ralli
// sırasında asla. Ekran turu (-bsekran) PlayerPrefs'e hiç yazmaz ve bot maçları ilerleme vermez.
// Henüz yok: kalıcı HUD'un UI Toolkit'e taşınması, haptic köprüsü (Birdie Yerel), kalite ayarı (Birdie Kalite).
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class GameRoot : MonoBehaviour
    {
        Gosterge gosterge; public Gosterge Gosterge { get { return gosterge; } }
        // Ekran turu: bot maçında (insanBot) da oyuncunun (slot 0) vuruş halkası ve halesi çizilsin (kareler ve sayaçlar için).
        [System.NonSerialized] public bool GostergeHep;
        Camera cam; Mac mac; TopView topV; public Mac Mac { get { return mac; } }  readonly SporcuView[] sporcuV = new SporcuView[4]; Sfx sfx;
        string mesaj = ""; float mesajT; bool duraklat;
        Acilis acilis; public bool AcilisAcik { get { return acilis != null && acilis.Acik; } } public string SporcuTani(int i) { return sporcuV[i] != null ? sporcuV[i].Tani : "yok"; }
        // CI ekran turu için: ayak kayması (kilit öncesi → sonrası, cm/sn), prosedürel adım sayısı ve kamera durumu.
        public string AyakTani(int i) { var v = sporcuV[i]; return v == null ? "yok" : v.TaniHamKayma.ToString("0.0") + " -> " + v.TaniKayma.ToString("0.0") + " cm/sn adim " + v.TaniAdim; }
        public string KameraTani() { return kamera != null ? kamera.Tani() : "yok"; }
        public int AcilisLamba { get { return acilis != null ? acilis.YananLamba : 4; } }

        // ---- Menü ve ilerleme (2026-12-10) ----
        public enum EkranDurum { Menu, Mac, Sonuc }
        public EkranDurum Durum { get; private set; }
        Ilerleme ilerleme; MenuKok menu; float sonucT = -1; bool sonKazandi;
        public Ilerleme Ilerleme { get { return ilerleme; } }
        public MenuKok Menu { get { return menu; } }
        const string KAYIT = "ps_ilerleme";
        static bool Tur { get { return EkranTuru.Dizin() != null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { new GameObject("Padel").AddComponent<GameRoot>(); }

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var cg = new GameObject("kamera"); cg.transform.SetParent(transform, false); cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .2f; cam.farClipPlane = 120; cam.fieldOfView = 40;
            var lg = new GameObject("isik"); lg.transform.SetParent(transform, false); sun = lg.AddComponent<Light>(); sun.type = LightType.Directional;
            // Gece: tek yönlü ışık projektörlerin toplamını temsil eder (hafif soğuk beyaz), ortam koyu lacivert. Dört ayrı spot yerine
            // tek ışık: mobilde piksel ışığı sayısı ve gölge maliyeti artmasın.
            // 2026-12-10: ışık, ortam ve gökyüzü rengi temadan gelir (TemaKur); tema 0 eski gece değerleridir.
            sun.shadows = LightShadows.Soft; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            QualitySettings.shadowDistance = 45; QualitySettings.antiAliasing = 4;
            // Fizik adımı kapalı: top ve sporcular Core'da, Rigidbody/Raycast yok (Birdie 2026-11-12 kararı).
#if UNITY_2022_2_OR_NEWER
            Physics.simulationMode = SimulationMode.Script;
#else
            Physics.autoSimulation = false;
#endif
            // 2026-12-10: kort kariyer basamağından gelir (Ilerleme.BasamakKort); eski "her açılış sıradaki zemin" dönüşü kalktı.
            // Ekran turu hep tema 0 ile başlar ki kareler koşudan koşuya kıyaslanabilsin.
            ilerleme = Ilerleme.Yukle(Tur ? null : PlayerPrefs.GetString(KAYIT, ""));
            TemaKur(Tur ? 0 : Ilerleme.BasamakKort(ilerleme.basamak)); topV = TopView.Build(transform); sfx = Sfx.Build(transform);
            his = His.Build(transform, sfx, cam, topV); kamera = Kamera.Build(cam);
            // Göstergeler (2026-12-10, yasin "top perspektifi", "tam ne zaman vurmalıyım"): iniş halkası, vuruş halkası, hale, ok.
            topV.Kam = cam; gosterge = Gosterge.Build(transform, this, cam, topV, his);
            if (EkranTuru.Dizin() != null)
            {   // Yalnız CI (-bsekran <klasör>). xvfb'de pencere odak almaz ve ekran 0 Hz'dir: arka planda çalışma ve dikey
                // eşitleme kapalı olmazsa oyuncu ilk karede bekler (PR 1 ilk koşusu: tur başladı, hiç kare çekilmedi).
                Application.runInBackground = true; QualitySettings.vSyncCount = 0;
                gameObject.AddComponent<EkranTuru>().root = this;
            }
            MacKur(MenuAyar()); Durum = EkranDurum.Menu;
            menu = MenuKok.Kur(this);
            // Açılış: sahne Awake'te eşzamanlı kurulduğu için yükleme burada bitmiştir (Ilerleme 1). Karakter, klip ve menü
            // yüklemesi gelince aşamalar Ilerleme'ye yazılır; lambalar ona göre yanar.
            acilis = Acilis.Build(transform); if (acilis != null) acilis.Ilerleme = 1f;
        }

        // Menünün arkasındaki duran maç: oyuncu servis atmıyor (servis pozu yerine hazır duruş; karakter önizlemesi de bunu çizer).
        static MacAyar MenuAyar() { return new MacAyar { tohum = 7, ilkServis = 1 }; }

        // Kort teması (2026-12-10, yasin: "Farklı zemin kortlar bulunsun"). Zemin, cam, çevre ve ışık birlikte değişir; kort
        // ölçüsü ve top fiziği aynıdır (padelde zemin halıdır, renk ve çevre değişir). 2026-12-10: tema kariyer basamağından
        // (menü), PlayerPrefs'e yazılmaz. Kurulum yalnız maç arasında çağrılır (zemin dokusu üretimi onlarca ms, ralliye düşmesin).
        Light sun; Transform kortKok, cevreKok;
        public void TemaKur(int i)
        {
            Tema.Sec(((i % Tema.Sayi) + Tema.Sayi) % Tema.Sayi);
            if (kortKok != null) Destroy(kortKok.gameObject); if (cevreKok != null) Destroy(cevreKok.gameObject);
            kortKok = KortView.Build(transform); cevreKok = CevreView.Build(transform);
            var t = Tema.Aktif;
            sun.color = t.IsikRenk; sun.intensity = t.IsikSiddet; sun.shadowStrength = t.GolgeGuc; sun.transform.rotation = Quaternion.Euler(t.IsikEuler);
            RenderSettings.ambientLight = t.Ortam; cam.backgroundColor = t.Arkaplan;
        }
        // Kamera eğimi (2026-12-10, yasin: "açı tüm detayları, vuruşları görebileceğimiz gibi ve oynamayı zorlaştırmayan
        // şekilde olmalı"). 54° kortu doldurur ama sporcuya tepeden bakar, vuruş kolu ve raket gövdenin altında kalır; alçak
        // eğim vuruşu gösterir ama uzak yarı kısalır. Aday değerler ekran turunda çekilir, seçim yasin'in.
        // 2026-12-10 21:08 yasin üç aday kareden (54/46/38) "B. 46 derece"yi seçti: gövde ve vuruş kolu görünür, kort hâlâ büyük.
        public float Egim = 46f;
        public void EgimKur(float e) { Egim = Mathf.Clamp(e, 30f, 65f); KadrajKur(); }
        // Maç başlatır ve menüyü kapatır (ekran turu da bunu doğrudan çağırır: menü ve sonuç kartı gizlenir, kareler eskisi gibi).
        public void YeniMac(MacAyar ayar) { MacKur(ayar); Durum = EkranDurum.Mac; sonucT = -1; }
        void MacKur(MacAyar ayar)
        {
            mac = new Mac(ayar);
            Color biz = Kit.Hex("#f2f4f7"), onlar = Kit.Hex("#e4572e");
            for (int i = 0; i < 4; i++)
            {
                if (sporcuV[i] != null) { sporcuV[i].gameObject.SetActive(false); Destroy(sporcuV[i].gameObject); }
                sporcuV[i] = i == 0 ? OyuncuKur() : SporcuView.Build(transform, mac.s[i], i < 2 ? biz : onlar);
            }
            mesaj = ""; KadrajKur();
        }

        // Oyuncunun görünümü giydiklerinden (Ilerleme): saç anahtarı, forma, raket, aksesuar (kafa bandı / bileklik) rengi.
        SporcuView OyuncuKur()
        {
            var g = new SporcuView.Gorunum();
            var sac = ilerleme.GiyiliEsya(Slot.Sac); if (!string.IsNullOrEmpty(sac.anahtar)) g.sac = sac.anahtar;
            var rk = ilerleme.GiyiliEsya(Slot.Raket); if (rk.renk != null) g.raket = Kit.Hex(rk.renk);
            var ak = ilerleme.GiyiliEsya(Slot.Aksesuar); g.aksesuar = ak.anahtar ?? "yok"; if (ak.renk != null) g.aksRenk = Kit.Hex(ak.renk);
            var ki = ilerleme.GiyiliEsya(Slot.Kiyafet);
            return SporcuView.Build(transform, mac.s[0], ki.renk != null ? Kit.Hex(ki.renk) : Kit.Hex("#f2f4f7"), g);
        }
        // Menüde giyince/alınca: yalnız oyuncunun görünümü yeniden kurulur (maç arası; FBX örneği birkaç ms, ralliye düşmez).
        public void GorunumYenile()
        {
            if (mac == null) return;
            if (sporcuV[0] != null) { sporcuV[0].gameObject.SetActive(false); Destroy(sporcuV[0].gameObject); }
            sporcuV[0] = OyuncuKur(); sporcuV[0].Ciz(mac, 0, 0);
        }

        // "Oyna": kariyer maçı. Basamağın rakip/ortak becerisi ve yetenek bonusları maç ayarına, kort basamağın teması.
        public void Oyna()
        {
            var ayar = new MacAyar { tohum = (uint)System.Environment.TickCount | 1u };
            ilerleme.Uygula(ayar);
            int k = Ilerleme.BasamakKort(ilerleme.basamak); if (k % Tema.Sayi != Tema.No || kortKok == null) TemaKur(k);
            YeniMac(ayar);
        }
        // Maç sonu kartı "Devam": menüye, arkada duran yeni bir maçla (basamak atlandıysa yeni kortla).
        public void MenuyeDon() { MenuAc(0); }
        public void MenuAc(int sayfa)
        {
            if (!Tur) { int k = Ilerleme.BasamakKort(ilerleme.basamak); if (k % Tema.Sayi != Tema.No) TemaKur(k); }
            MacKur(MenuAyar()); Durum = EkranDurum.Menu; sonucT = -1;
            if (menu != null) { menu.Kirlet(); menu.SayfaAc(sayfa, false); }
        }
        // Maç sonu kartını gösterir (akış MacSonu'ndan; ekran turu hazır ödülle doğrudan).
        public void SonucGoster(MacOdul o) { Durum = EkranDurum.Sonuc; sonucT = -1; if (menu != null) menu.SonucGoster(o); }
        void MacSonu()
        {
            var o = ilerleme.MacBitti(sonKazandi, GunNo()); Kaydet(); SonucGoster(o);
        }
        static int GunNo() { return (int)(System.DateTime.Now.Date - new System.DateTime(1970, 1, 1)).TotalDays; }   // yerel gün (günün ilk galibiyeti)
        public void Kaydet() { if (Tur) return; PlayerPrefs.SetString(KAYIT, ilerleme.Kaydet()); PlayerPrefs.Save(); }
        // Ekran turu: sabit ilerleme (PlayerPrefs'e yazılmaz), oyuncu görünümü ona göre.
        public void TurIlerleme(Ilerleme il) { if (il == null) return; ilerleme = il; GorunumYenile(); if (menu != null) menu.Kirlet(); }

        // Karakter önizlemesi (menü Karakter sayfası): ayrı, kapalı bir kamera oyuncuyu önden çerçeveler ve verilen dokuya bir kez
        // çizer. Diğer üç sporcu ve top o çizim için gizlenir. Kare başı değil: yalnız sayfa açılınca ve görünüm değişince.
        Camera onizCam; readonly List<Renderer> onizGizli = new List<Renderer>(64);
        public bool OnizlemeCiz(RenderTexture rt)
        {
            if (rt == null || sporcuV[0] == null) return false;
            if (onizCam == null)
            {
                var g = new GameObject("onizleme_kamera"); g.transform.SetParent(transform, false); onizCam = g.AddComponent<Camera>(); onizCam.enabled = false;
                onizCam.fieldOfView = 28; onizCam.nearClipPlane = .2f; onizCam.farClipPlane = 60; onizCam.clearFlags = CameraClearFlags.SolidColor;
                onizCam.allowMSAA = false; onizCam.allowHDR = false;
            }
            onizCam.backgroundColor = cam.backgroundColor;
            // figür ~2,1 m (BUYUT); 28° dikey açıyla 4,7 m'den 2,3 m görünür. Biraz sağdan ve yukarıdan: yüz ve raket kolu birlikte.
            Vector3 p = sporcuV[0].transform.position;
            onizCam.transform.position = p + new Vector3(.7f, 1.55f, 4.6f); onizCam.transform.LookAt(p + new Vector3(0, 1.08f, 0));
            onizGizli.Clear();
            for (int i = 1; i < 4; i++) if (sporcuV[i] != null) Gizle(sporcuV[i].transform);
            if (topV != null) Gizle(topV.transform);
            var once = RenderTexture.active; onizCam.targetTexture = rt; onizCam.Render(); onizCam.targetTexture = null; RenderTexture.active = once;
            for (int i = 0; i < onizGizli.Count; i++) if (onizGizli[i] != null) onizGizli[i].enabled = true;
            onizGizli.Clear();
            return true;
        }
        void Gizle(Transform t) { foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; onizGizli.Add(r); } }

        // Kadraj: dikey ekranda 10 m genişliğindeki kortun yakın köşeleri ve uzak duvarın üstü görünsün. Eğim sabit, uzaklık
        // ekran oranına göre aranır (düz perspektif; Birdie tuzağı: kaydırılmış izdüşüm kortu çarpıtır).
        // 2026-12-08 ilk gerçek render (ekran-sonuc r2): 40° eğim + 55° açıyla kort telefonda ekranın yalnız orta üçte
        // birini dolduruyordu (genişlik sınırlıyor, boy kısalıyor). 54° eğim + 40° açı kortu boyuna ~%68'e çıkarır.
        int kadrajW, kadrajH; His his; Kamera kamera;
        void KadrajKur()
        {
            kadrajW = Screen.width; kadrajH = Screen.height;
            float aspect = Mathf.Max(.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float EGIM = Egim; Vector3 hedef = new Vector3(0, 0, -.5f);
            cam.transform.rotation = Quaternion.Euler(EGIM, 0, 0); Vector3 ileri = cam.transform.forward;
            float ty = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), tx = ty * aspect;
            for (float d = 14; d <= 100; d += .5f)
            {
                Vector3 pos = hedef - ileri * d; cam.transform.position = pos;
                if (Sigar(new Vector3(Kort.YARI_EN + .4f, 0, -Kort.YARI_BOY - .6f), tx * .97f, ty * .9f) && Sigar(new Vector3(Kort.YARI_EN, Kort.ARKA_UST, Kort.YARI_BOY), tx * .97f, ty * .74f)) break;
            }
            // Çözülen poz dinamik kameranın TABANIDIR (2026-12-10, yasin TestFlight 1: "Dinamik kamera açıları olmalı"):
            // Kamera bu pozun çevresinde topu izler, serviste alçalır, sayıda yaklaşır; kortun görünürlüğü tabana göre korunur.
            if (kamera != null) kamera.Taban(cam.transform.position, cam.transform.rotation, cam.fieldOfView);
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
            if (sonucT > 0) { sonucT -= dt; if (sonucT <= 0) { sonucT = -1; MacSonu(); } }
            if (!duraklat && !AcilisAcik && Durum == EkranDurum.Mac)
            {
                if (!mac.ayar.insanBot) Girdi();
                // Vuruş duraklaması (hit-stop): His sert vuruşta zamanı kısa süre durdurur; benzetim ve pozlar onunla ölçeklenir.
                float sdt = dt * his.ZamanOlcegi;
                mac.Guncelle(sdt);
                Olaylar();
                topV.Ciz(mac.top); gosterge.Ciz(mac);
                for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, sdt);
            }
            else { topV.Ciz(mac.top); gosterge.Ciz(mac); for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, 0); }
            // Sıra önemli: önce kamera tabanını yazar, sonra His sarsıntıyı üstüne ekler. İkisi de duraklatmada da çalışır
            // (Birdie 2026-12-07: duraklatılınca sönmeyen sarsıntı ekranı titretiyordu).
            kamera.Guncelle(mac, dt); his.Guncelle(dt);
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
            if (down) { iz.Clear(); basili = true; basYer = new Vector2(p.x, p.y); basT = ms; if (mac.faz == Faz.Bitti) { basili = false; return; } }   // maç bitti: sonuç kartı gelir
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
                    case Ev.Vurus:
                    {   // üç kanal tek yerden (His): vuruş türü + el + cam çıkışı ses, titreşim ve görseli seçer
                        var sv = mac.s[e.kim];
                        if (sv.insan) his.Zamanlama(e.jest != Jest.Yok ? e.kalite : e.isabet == Isabet.TamOrta ? 1f : e.isabet == Isabet.Iyi ? .5f : 0f);   // Vurus'tan ÖNCE: perde ve titreşim ona göre
                        his.Vurus(e.vurus, sv.ters, sv.duvarCikisi, e.a, Kit.W(e.x, e.y, e.z), sv.insan);
                        // Güç vuruşu (üç tam zamanlamadan sonraki vuruş): kısa yazı + sarsıntı; ses/titreşim His'in sert vuruş kanalından.
                        if (e.guc) { Mesaj("Güç vuruşu!", .7f); kamera.Sars(.5f); }
                        break;
                    }
                    case Ev.Zemin: his.Zemin(Kit.W(e.x, e.y, e.z), e.a); break;
                    case Ev.Cam: his.Cam(Kit.W(e.x, e.y, e.z), e.a); kamera.Sars(e.a * .6f); break;
                    case Ev.Tel: his.Tel(Kit.W(e.x, e.y, e.z), e.a); break;
                    case Ev.File: case Ev.Bant: his.File(Kit.W(e.x, e.y, e.z)); break;
                    case Ev.Sayi: his.Sayi(e.kim == 0); kamera.SayiBitti(e.kim); Mesaj(e.odul != Odul.Yok ? OdulYazi(e.odul) : NedenYazi(e.neden, e.kim == 0), e.odul != Odul.Yok ? 1.5f : 1.1f); break;
                    case Ev.ServisHata: Mesaj("Servis hatası", .8f); break;
                    case Ev.CiftHata: Mesaj("Çift hata", 1f); break;
                    case Ev.Let: Mesaj("Tekrar", .8f); break;
                    case Ev.Mac:
                        Mesaj(e.kim == 0 ? "Maçı kazandın" : "Maç rakibin", 99);
                        // kariyer maçı: yazı bir an okunsun, sonra sonuç kartı (ödül ve kayıt orada). Bot maçı (ekran turu) ilerleme vermez.
                        if (!mac.ayar.insanBot && Durum == EkranDurum.Mac) { sonKazandi = e.kim == 0; sonucT = 1.4f; }
                        break;
                }
            }
            mac.OlaylariBosalt();
        }
        void Mesaj(string m, float sure) { mesaj = m; mesajT = sure; }
        static string OdulYazi(Odul o) { return o == Odul.DuvarCikisi ? "Camdan çıkış sayısı!" : o == Odul.PorTres ? "Arkadan dışarı, x3!" : "Yandan dışarı, x4!"; }
        static string NedenYazi(Neden n, bool benim)
        {
            switch (n)
            {
                case Neden.DisariCikti: return benim ? "Kort dışına çıkardın!" : "Top kort dışına çıktı";
                case Neden.File: return "Fileye takıldı";
                case Neden.FileUstu: return "Top fileyi geçmeden vuruldu";
                case Neden.Aut: case Neden.DuvarDogrudan: return "Dışarıda";
                case Neden.KendiTeli: case Neden.KendiZemini: return "Hatalı vuruş";
                default: return benim ? "Sayı sizin" : "Sayı rakibin";
            }
        }

        // ---- Skor şeridi (2026-12-09; yasin'e üç yerleşim soruldu, "B. Orta şerit"i seçti: üstte ortada tek satırlık hap, altta
        // ipucu hapı). Hâlâ IMGUI: VoiceOver etiketi ve sistem yazı ölçeği yok (Birdie envanteri, tuzak 8); menülerle birlikte
        // UI Toolkit'e taşınacak. Birdie tuzakları: yazı boyu karede değişmez (dinamik font atlası yeniden kurulur → takılma),
        // doku C# alanında tutulur (UnloadUnusedAssets silmesin), metinler yalnız skor değişince kurulur (karede tahsisat yok). ----
        static readonly Color H_ZEMIN = new Color(.043f, .086f, .188f, .92f), H_YAZI = new Color(.957f, .945f, .918f), H_SOLUK = new Color(.78f, .81f, .89f), H_LIME = new Color(.843f, .949f, .235f), H_CIZGI = new Color(1, 1, 1, .14f);
        Texture2D hYuvarlak, hDaire; GUIStyle hKutu, hAd, hPuan, hHap, hMesaj; int hEkran = -1, hImza = -1;
        string hOrta, hAlt, hRalli = ""; float[] hGenis; int hRalliN = -1; const int RALLI_ESIK = 6, RALLI_UZUN = 12;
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
            hAd = Yazi(13 * u, TextAnchor.MiddleLeft, FontStyle.Normal); hGenis = null;
            hPuan = Yazi(20 * u, TextAnchor.MiddleCenter, FontStyle.Bold); hHap = Yazi(14 * u, TextAnchor.MiddleCenter, FontStyle.Bold); hMesaj = Yazi(20 * u, TextAnchor.MiddleCenter, FontStyle.Bold);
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
            if (mac == null || AcilisAcik || Durum != EkranDurum.Mac || Event.current.type != EventType.Repaint) return;
            float u = Mathf.Min(Screen.width / 390f, Screen.height / 845f); int ekran = Screen.width * 8192 + Screen.height;
            if (hEkran != ekran || hKutu == null) { hEkran = ekran; HudKur(u); }
            var sk = mac.skor; bool tb = sk.TieBreakMi || sk.SuperTieBreakMi;
            int imza = sk.TamamlananSet;
            for (int t = 0; t < 2; t++) imza = imza * 31 + (tb ? 50 + sk.TieBreakPuan(t) : sk.EkranIndeksi(t)) * 7 + sk.SetOyunu(t);
            if (imza != hImza || hGenis == null)
            {   // metinler ve genişlikler yalnız skor değişince kurulur
                hImza = imza;
                hOrta = (tb ? Sayi(sk.TieBreakPuan(0)) : PUAN[Mathf.Clamp(sk.EkranIndeksi(0), 0, 4)]) + " : " + (tb ? Sayi(sk.TieBreakPuan(1)) : PUAN[Mathf.Clamp(sk.EkranIndeksi(1), 0, 4)]);
                hAlt = (sk.TamamlananSet > 0 ? "Set " + Sayi(sk.SetKazanilan(0)) + "-" + Sayi(sk.SetKazanilan(1)) + "  " : "") + "Oyun " + Sayi(sk.SetOyunu(0)) + "-" + Sayi(sk.SetOyunu(1));
                hGenis = new float[4];
                hIcerik.text = H_AD[0]; hGenis[0] = hAd.CalcSize(hIcerik).x; hIcerik.text = hOrta; hGenis[1] = hPuan.CalcSize(hIcerik).x;
                hIcerik.text = H_AD[1]; hGenis[2] = hAd.CalcSize(hIcerik).x; hIcerik.text = hAlt; hGenis[3] = hAd.CalcSize(hIcerik).x;
            }
            Rect g = Screen.safeArea; float ust = Screen.height - g.yMax, alt = g.yMin;   // safeArea alt-sol kökenli, IMGUI üst-sol
            // orta şerit (yasin 2026-12-09 kartta "B. Orta şerit" seçti): [nokta] Siz  0 : 15  Rakipler [nokta]  Oyun 0-0, tek satır, üstte ortada.
            // Servis sırası yalnız renkle değil konumla da verilir: nokta servis atan tarafın adının dışında durur.
            float sat = 36 * u, ic = 14 * u, ara = 9 * u, nokta = 7 * u;
            float w = ic + nokta + ara * .6f + hGenis[0] + ara + hGenis[1] + ara + hGenis[2] + ara * .6f + nokta + ara * 1.4f + hGenis[3] + ic;
            float x0 = Mathf.Max(g.xMin + 8 * u, g.xMin + (g.width - w) / 2), y0 = ust + 12 * u, x = x0 + ic;
            Kutu(new Rect(x0, y0, w, sat), H_ZEMIN);
            int servisTaraf = mac.servisci / 2; bool servisGoster = mac.faz != Faz.Bitti;
            if (servisGoster && servisTaraf == 0) { GUI.color = H_LIME; GUI.DrawTexture(new Rect(x, y0 + sat / 2 - nokta / 2, nokta, nokta), hDaire); GUI.color = Color.white; }
            x += nokta + ara * .6f; Yaz(new Rect(x, y0, hGenis[0], sat), H_AD[0], hAd, H_SOLUK); x += hGenis[0] + ara;
            Yaz(new Rect(x, y0, hGenis[1], sat), hOrta, hPuan, H_YAZI); x += hGenis[1] + ara;
            Yaz(new Rect(x, y0, hGenis[2], sat), H_AD[1], hAd, H_SOLUK); x += hGenis[2] + ara * .6f;
            if (servisGoster && servisTaraf == 1) { GUI.color = H_LIME; GUI.DrawTexture(new Rect(x, y0 + sat / 2 - nokta / 2, nokta, nokta), hDaire); GUI.color = Color.white; }
            x += nokta + ara * 1.4f; Yaz(new Rect(x, y0, hGenis[3], sat), hAlt, hAd, H_SOLUK);
            // Arcade şeridi (2026-12-10, yasin "arcade olabilmeli"): skorun altında üç zincir noktası (tam zamanlama serisi) ve
            // uzun rallide vuruş sayacı. Durum yalnız renkle değil sayıyla/yazıyla da verilir: zincir dolunca "Güç hazır" yazar.
            float ay = y0 + sat + 8 * u, an = 9 * u, aa = 7 * u;
            if (mac.gucHazir) { hIcerik.text = "Güç hazır"; float gw = hHap.CalcSize(hIcerik).x + 24 * u; Rect gr = new Rect((Screen.width - gw) / 2, ay, gw, 26 * u); Kutu(gr, H_LIME); Yaz(gr, "Güç hazır", hHap, H_ZEMIN); }
            else if (mac.zincir > 0)
            {
                float zw = Mac.ZINCIR_GUC * an + (Mac.ZINCIR_GUC - 1) * aa, zx = (Screen.width - zw) / 2;
                Kutu(new Rect(zx - 10 * u, ay, zw + 20 * u, 22 * u), H_ZEMIN);
                for (int z = 0; z < Mac.ZINCIR_GUC; z++) { GUI.color = z < mac.zincir ? H_LIME : H_CIZGI; GUI.DrawTexture(new Rect(zx + z * (an + aa), ay + 11 * u - an / 2, an, an), hDaire); }
                GUI.color = Color.white;
            }
            if (mac.faz == Faz.Ralli && mac.ralliVurus >= RALLI_ESIK)
            {
                if (hRalliN != mac.ralliVurus) { hRalliN = mac.ralliVurus; hRalli = Sayi(hRalliN) + " vuruş"; }   // metin yalnız sayı değişince kurulur
                hIcerik.text = hRalli; float rw = hHap.CalcSize(hIcerik).x + 24 * u; Rect rr = new Rect(Screen.width - g.xMin - rw - 12 * u, ay + 34 * u, rw, 28 * u);
                Kutu(rr, H_ZEMIN); Yaz(rr, hRalli, hHap, mac.ralliVurus >= RALLI_UZUN ? H_LIME : H_YAZI);
            }
            // sayı sonucu ortada, ipucu altta (güvenli alanın içinde)
            if (mesajT > 0 && mesaj.Length > 0) Hap(Screen.height * .38f, mesaj, hMesaj, u);
            else if (mac.faz == Faz.ServisBekle && mac.servisci == 0 && mac.araT <= 0) Hap(Screen.height - alt - 56 * u, "Servis için yukarı kaydır", hHap, u);
        }
    }
}
