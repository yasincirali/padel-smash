// Oyunun kökü (Birdie GameRoot kalıbı): sahne boş, her şey burada koddan kurulur. İlk iskelet (2026-12-08): tek maç,
// kamera, kort, top, dört yer tutucu sporcu, kaydırma girdisi, olayların ses kanalı ve geçici skor yazısı.
// Hesap Core'da: burası Mac.Guncelle çağırır, sporcu/top alanlarını çizer, olay kuyruğunu sese ve yazıya çevirir.
// Akış (2026-12-10, menü yön C): açılış → menü (UI Toolkit, Game/UI/MenuKok) → "Oyna" kariyer maçı → maç sonu kartı → menü.
// 2026-12-11 (yasin: "menüler hiç profesyonel değil"): menü ve maç sonu gerçek sahnenin üstünde (Game/UI/Sahne.cs): kamera
// oyuncunun karakterine portre pozunda, diğer üç sporcu ve top gizli, arayüz cam panellerde.
// Durum tek alanda (Durum): Menu ve Sonuc'ta benzetim durur ve oyun girdisi kapalıdır, IMGUI skor şeridi yalnız Mac'ta çizilir.
// İlerleme Core/Ilerleme; PlayerPrefs "ps_ilerleme"ye yalnız maç bitince ve satın alma/giyme/yükseltmede yazılır, ralli
// sırasında asla. Ekran turu (-bsekran) PlayerPrefs'e hiç yazmaz ve bot maçları ilerleme vermez.
// Henüz yok: kalıcı HUD'un UI Toolkit'e taşınması, haptic köprüsü (Birdie Yerel), kalite ayarı (Birdie Kalite).
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    // partial (2026-12-11): menü sahnesi Game/UI/Sahne.cs'te (kamera pozu, aktörler, sahne klibi, deneme giyimi).
    public partial class GameRoot : MonoBehaviour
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
        // Günlük hediye + görevler (2026-12-13, tur 3; Core/Gunluk.cs). Ayrı anahtar: ilerleme kaydı biçimi değişmez.
        const string KAYIT_G = "ps_gunluk", KAYIT_R = "ps_rakip"; RakipGecmis gecmis = new RakipGecmis();   // tur 5d: çiftlerle geçmiş, ayrı anahtar
        Gunluk gunluk = new Gunluk(); readonly MacOzet ozet = new MacOzet();
        public Gunluk Gunluk { get { gunluk.GunuKur(GunNo()); return gunluk; } }
        public int Gun { get { return GunNo(); } }
        public int HediyeAl() { int j = gunluk.HediyeAl(ilerleme, GunNo()); if (j > 0) Kaydet(); return j; }
        public int GorevAl(int i) { int j = gunluk.GorevAl(i, ilerleme, GunNo()); if (j > 0) Kaydet(); return j; }
        public int BekleyeniAl() { int j = gunluk.BekleyeniAl(ilerleme); if (j > 0) Kaydet(); return j; }   // önceki günlerden kalan görev ödülü (Core/Gunluk)
        public void TurGunluk(Gunluk g) { if (g != null) gunluk = g; if (menu != null) menu.Kirlet(); }
        public MenuKok Menu { get { return menu; } }
        const string KAYIT = "ps_ilerleme";
        static bool Tur { get { return EkranTuru.Dizin() != null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // ML-Agents eğitim kipi (2026-12-13, Egitim/PadelEgitim.cs, yalnız ml-egitim.yml derlemesinde): oyun ve menü kurulmaz.
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-padelegitim") >= 0) return;
            new GameObject("Padel").AddComponent<GameRoot>();
        }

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
            gunluk = Gunluk.Yukle(Tur ? null : PlayerPrefs.GetString(KAYIT_G, "")); gunluk.GunuKur(GunNo());
            gecmis = RakipGecmis.Yukle(Tur ? null : PlayerPrefs.GetString(KAYIT_R, ""));
            TemaKur(Tur ? 0 : Ilerleme.BasamakKort(ilerleme.basamak)); topV = TopView.Build(transform); sfx = Sfx.Build(transform);
            his = His.Build(transform, sfx, cam, topV); kamera = Kamera.Build(cam);
            // Göstergeler (2026-12-10, yasin "top perspektifi", "tam ne zaman vurmalıyım"): iniş halkası, vuruş halkası, hale, ok.
            topV.Kam = cam; topV.Ani = temasAni; gosterge = Gosterge.Build(transform, this, cam, topV, his);
            if (EkranTuru.Dizin() != null)
            {   // Yalnız CI (-bsekran <klasör>). xvfb'de pencere odak almaz ve ekran 0 Hz'dir: arka planda çalışma ve dikey
                // eşitleme kapalı olmazsa oyuncu ilk karede bekler (PR 1 ilk koşusu: tur başladı, hiç kare çekilmedi).
                Application.runInBackground = true; QualitySettings.vSyncCount = 0;
                gameObject.AddComponent<EkranTuru>().root = this;
            }
            MacKur(MenuAyar()); Durum = EkranDurum.Menu;
            menu = MenuKok.Kur(this); SahneKur(); SahneGir(true);
            // Açılış: sahne Awake'te eşzamanlı kurulduğu için yükleme burada bitmiştir (Ilerleme 1). Karakter, klip ve menü
            // yüklemesi gelince aşamalar Ilerleme'ye yazılır; lambalar ona göre yanar.
            acilis = Acilis.Build(transform); if (acilis != null) acilis.Ilerleme = 1f;
            // Menüye sinematik giriş (tur 5c): açılış kapanınca kamera filenin üstünden, kort boyunca süzülüp oyuncuya iner.
            perde = gameObject.AddComponent<Perde>(); if (!Tur) MenuGirisiKur();
        }
        const float GIRIS_SN = 1.9f;
        public void MenuGirisiKur() { kamera.MenuGiris(new Vector3(3.4f, 6.2f, 6f), new Vector3(0, .4f, -5f), 50f, GIRIS_SN, false); }
        // Menü arayüzünün görünürlüğü: giriş sürerken sahne tek başına görünür, son üçte birinde arayüz belirir.
        public float MenuUiPay { get { return kamera != null && kamera.GirisSuruyor && !menuDonus ? Mathf.Clamp01((kamera.GirisOran - .55f) / .25f) : 1f; } }
        bool menuDonus { get { return kamera.GirisGoreli; } }

        // Menünün arkasındaki duran maç: oyuncu servis atmıyor (servis pozu yerine hazır duruş; karakter önizlemesi de bunu çizer).
        static MacAyar MenuAyar() { return new MacAyar { tohum = 7, ilkServis = 1 }; }

        // Kort teması (2026-12-10, yasin: "Farklı zemin kortlar bulunsun"). Zemin, cam, çevre ve ışık birlikte değişir; kort
        // ölçüsü ve top fiziği aynıdır (padelde zemin halıdır, renk ve çevre değişir). 2026-12-10: tema kariyer basamağından
        // (menü), PlayerPrefs'e yazılmaz. Kurulum yalnız maç arasında çağrılır (zemin dokusu üretimi onlarca ms, ralliye düşmesin).
        readonly TemasAni temasAni = new TemasAni(); bool temasIlk;   // tur 5a: raket–top temasının tek saati
        public bool KocAcik { get { return kocT > 0 && kocYazi != null; } }
        public TemasAni TemasSaati { get { return temasAni; } }
        Light sun; Transform kortKok, cevreKok;
        public void TemaKur(int i)
        {
            Tema.Sec(((i % Tema.Sayi) + Tema.Sayi) % Tema.Sayi);
            if (kortKok != null) Destroy(kortKok.gameObject); if (cevreKok != null) Destroy(cevreKok.gameObject);
            kortKok = KortView.Build(transform); cevreKok = CevreView.Build(transform); SeyirciKur();
            var t = Tema.Aktif;
            sun.color = t.IsikRenk; sun.intensity = t.IsikSiddet; sun.shadowStrength = t.GolgeGuc; sun.transform.rotation = Quaternion.Euler(t.IsikEuler);
            RenderSettings.ambientLight = t.Ortam; cam.backgroundColor = t.Arkaplan;
        }
        // Seyirci (tur 5f): sayısı kariyer basamağından; kort değişince ve maç başında basamak değiştiyse yeniden kurulur.
        SeyirciView seyirci; int seyirciBasamak = -1;
        void SeyirciKur()
        {
            int b = turSeyirci >= 0 ? turSeyirci : ilerleme != null ? ilerleme.basamak : 0; if (seyirci != null && b == seyirciBasamak) return;
            if (seyirci != null) Destroy(seyirci.gameObject); seyirciBasamak = b; seyirci = SeyirciView.Build(transform, b);
        }
        int turSeyirci = -1; public void TurSeyirci(int b) { turSeyirci = b; SeyirciKur(); }   // ekran turu: basamaktan bağımsız seyirci
        void SeyirciSayi(Olgu e)
        {
            if (seyirci == null || !seyirci.Var || OgreticiAcik) return;
            bool uzun = e.a >= 10 || e.odul != Odul.Yok, benim = e.kim == 0; float d = .16f + .03f * seyirciBasamak;
            if (mac.skor.MacBitti) { his.Alkis(benim ? 2 : 1, d * 2f); seyirci.Sevin(1f); }
            else { his.Alkis(uzun ? 1 : 0, uzun ? d * 1.5f : benim ? d : d * .7f); seyirci.Sevin(uzun ? 1f : benim ? .7f : .4f); }
        }
        // Mırıltı yalnız maçta; altın, maç ve set puanında servis beklenirken ve ralli sürerken susar (kort sessizleşir).
        void SeyirciGuncelle()
        {
            float h = Durum == EkranDurum.Mac && !OgreticiAcik && seyirci != null && seyirci.Var && !MacDurdu ? .05f + .015f * seyirciBasamak : 0f;
            if (h > 0 && baskiSimdi >= 1 && baskiSimdi <= 6 && (mac.faz == Faz.ServisBekle || mac.faz == Faz.Ralli)) h *= .12f;
            if (h != miriltiSon) { miriltiSon = h; his.Mirilti(h); }
            if (seyirci != null) seyirci.YakinGoster(FilmAcik && (filmPlan == FilmPlan.Cift || filmPlan == FilmPlan.Teselli) || Durum == EkranDurum.Sonuc && sahneCift);
        }
        float miriltiSon = 0;
        // Kamera eğimi (2026-12-10, yasin: "açı tüm detayları, vuruşları görebileceğimiz gibi ve oynamayı zorlaştırmayan
        // şekilde olmalı"). 54° kortu doldurur ama sporcuya tepeden bakar, vuruş kolu ve raket gövdenin altında kalır; alçak
        // eğim vuruşu gösterir ama uzak yarı kısalır. Aday değerler ekran turunda çekilir, seçim yasin'in.
        // 2026-12-10 21:08 yasin üç aday kareden (54/46/38) "B. 46 derece"yi seçti: gövde ve vuruş kolu görünür, kort hâlâ büyük.
        public float Egim = 46f;
        public void EgimKur(float e) { Egim = Mathf.Clamp(e, 30f, 65f); KadrajKur(); }
        // Maç başlatır ve menüyü kapatır (ekran turu da bunu doğrudan çağırır: menü ve sonuç kartı gizlenir, kareler eskisi gibi).
        public void YeniMac(MacAyar ayar) { ozet.Sifirla(); denemeId = -1; denemeSet = null; MacKur(ayar); Durum = EkranDurum.Mac; sonucT = -1; SahneCik(); }
        void MacKur(MacAyar ayar)
        {
            if (gosterge != null) gosterge.YaziSil(); FilmKapat(); sahneCift = false; SeyirciKur(); mac = new Mac(ayar); temasAni.Bitir(); if (his != null) his.TemasBirak();
            Color biz = Kit.Hex("#0b1630"), onlar = Kit.Hex("#e4572e");   // 2026-12-11 konsept: bizim takım lacivert forma (limon şerit), rakip mercan (kırık beyaz şerit)
            for (int i = 0; i < 4; i++)
            {
                if (sporcuV[i] != null) { sporcuV[i].gameObject.SetActive(false); Destroy(sporcuV[i].gameObject); }
                sporcuV[i] = i == 0 ? OyuncuKur() : SporcuView.Build(transform, mac.s[i], i < 2 ? biz : onlar);
            }
            sporcuV[0].Ani = temasAni; TekrarSifirla(); mesaj = ""; KadrajKur();
        }

        // Oyuncunun görünümü giydiklerinden (Ilerleme): saç anahtarı, forma, raket, aksesuar (kafa bandı / bileklik) rengi.
        SporcuView OyuncuKur()
        {
            var g = new SporcuView.Gorunum();
            // 2026-12-11: Giyim = giyili eşya, Karakter sayfasında denenen (satın alınmamış) eşya varsa o slotta deneme (Sahne.cs).
            var sac = Giyim(Slot.Sac); if (!string.IsNullOrEmpty(sac.anahtar)) g.sac = sac.anahtar;
            var rk = Giyim(Slot.Raket); if (rk.renk != null) g.raket = Kit.Hex(rk.renk);
            var ak = Giyim(Slot.Aksesuar); g.aksesuar = ak.anahtar ?? "yok"; if (ak.renk != null) g.aksRenk = Kit.Hex(ak.renk);
            var so = Giyim(Slot.Sort); if (so.renk != null) g.sort = Kit.Hex(so.renk);
            var ay = Giyim(Slot.Ayakkabi); if (ay.renk != null) g.aykSaya = Kit.Hex(ay.renk); if (ay.anahtar != null && ay.anahtar.StartsWith("#")) g.aykPanel = Kit.Hex(ay.anahtar);
            var ki = Giyim(Slot.Kiyafet);
            return SporcuView.Build(transform, mac.s[0], ki.renk != null ? Kit.Hex(ki.renk) : Kit.Hex("#0b1630"), g);
        }
        // Menüde giyince/alınca: yalnız oyuncunun görünümü yeniden kurulur (maç arası; FBX örneği birkaç ms, ralliye düşmez).
        public void GorunumYenile()
        {
            if (mac == null) return;
            if (sporcuV[0] != null) { sporcuV[0].gameObject.SetActive(false); Destroy(sporcuV[0].gameObject); }
            sporcuV[0] = OyuncuKur(); sporcuV[0].Ani = temasAni; sporcuV[0].Ciz(mac, 0, 0);
        }

        // "Oyna": kariyer maçı. Basamağın rakip/ortak becerisi ve yetenek bonusları maç ayarına, kort basamağın teması.
        public void Oyna() { if (Tur || perde == null) OynaKur(); else perde.Gec(OynaKur); }   // tur 5c: kurulum perdenin arkasında
        void OynaKur()
        {
            if (!Tur && !OgreticiBitti && !OgreticiAcik) { OgreticiTekrar(); return; }   // ilk "Oyna": uygulamalı öğretici (Ogretici.cs)
            var ayar = new MacAyar { tohum = (uint)System.Environment.TickCount | 1u };
            ilerleme.Uygula(ayar); ayar.yardim = Tur ? Yardim.Yardimli : YardimSecimi;   // 2026-12-13: oyuncunun seçtiği yardım (rehberde)
            int k = Ilerleme.BasamakKort(ilerleme.basamak); if (k % Tema.Sayi != Tema.No || kortKok == null) TemaKur(k);
            // Rakip çift ve açıkça söylenen kolaylık (tur 5d, Core/Rakipler.cs): aynı çifte üst üste ikinci yenilgiden sonra.
            rakipNo = Rakipler.Sec(ilerleme.basamak, ilerleme.BasamakIlerleme); if (!Tur) ayar.rakipBeceri = RakipGecmis.Beceri(ayar.rakipBeceri, gecmis.UstUste(rakipNo));
            YeniMac(ayar); if (!Tur) GirisBaslat();
        }
        // Maç sonu kartı "Devam": menüye, arkada duran yeni bir maçla (basamak atlandıysa yeni kortla).
        public void MenuyeDon() { if (Tur || perde == null) MenuAc(0); else perde.Gec(MenuyeDonKur); }
        void MenuyeDonKur() { MenuAc(0); kamera.MenuGiris(new Vector3(.9f, .9f, 1.9f), new Vector3(0, .15f, 0), 6f, .85f, true); }
        Perde perde;
        public void MenuAc(int sayfa)
        {
            OgrKapat();
            if (!Tur) { int k = Ilerleme.BasamakKort(ilerleme.basamak); if (k % Tema.Sayi != Tema.No) TemaKur(k); }
            denemeId = -1; denemeSet = null; MacKur(MenuAyar()); Durum = EkranDurum.Menu; sonucT = -1; SahneGir(true);
            if (menu != null) { menu.Kirlet(); menu.SayfaAc(sayfa, false); }
        }
        // Maç sonu kartını gösterir (akış MacSonu'ndan; ekran turu hazır ödülle doğrudan).
        public void SonucGoster(MacOdul o) { Durum = EkranDurum.Sonuc; sonucT = -1; SahneSonuc(o.kazandi); if (menu != null) menu.SonucGoster(o, SkorYazi()); }
        void MacSonu()
        {
            ozet.Bitti(sonKazandi); var o = ilerleme.MacBitti(sonKazandi, GunNo()); o.gorevBitti = gunluk.MacEkle(ozet, GunNo());
            // 2026-12-13: maç özeti ve rekorlar sonuç kartı için (MacOzet + Core sayı serisi); rekor Kaydet'ten önce yazılır.
            o.ozVurus = ozet.vurus; o.ozKazanan = ozet.kazanan; o.ozTamOrta = ozet.tamOrta; o.ozRalli = ozet.enUzunRalli; o.ozSeri = mac.enIyiSeri;
            o.ozBandeja = ozet.bandeja; o.ozVibora = ozet.vibora; o.ozSmac = ozet.smac;
            ilerleme.Rekorla(ref o, ozet.enUzunRalli, ozet.tamOrta, mac.enIyiSeri);
            if (!Tur)
            {
                gecmis.Isle(rakipNo, sonKazandi); o.rakipVar = true; o.rakipNo = rakipNo; o.rakipG = gecmis.Galibiyet(rakipNo); o.rakipK = gecmis.Yenilgi(rakipNo);
                o.kolaylik = RakipGecmis.Kolaylik(gecmis.UstUste(rakipNo)) > 0;
            }
            if (!sonKazandi) o.kayip = ozet.EnCokKayip(out o.kayipN);
            Kaydet(true); SonucGoster(o);
        }
        // Maç skoru sonuç kartı için ("4–2"): set bittiyse ilk setin oyunları, yoksa süren setin oyunları. Yalnız sonuçta bir kez.
        string SkorYazi()
        {
            if (mac == null) return "";
            var sk = mac.skor; int a = sk.TamamlananSet > 0 ? sk.SetSkoru(0, 0) : sk.SetOyunu(0), b = sk.TamamlananSet > 0 ? sk.SetSkoru(1, 0) : sk.SetOyunu(1);
            return a + "–" + b;
        }
        static int GunNo() { return (int)(System.DateTime.Now.Date - new System.DateTime(1970, 1, 1)).TotalDays; }   // yerel gün (günün ilk galibiyeti)
        // Disk yazımı (PlayerPrefs.Save, iOS'ta eşzamanlı 5-30 ms, tahmin) maç sonunda sonuç kartının kurulduğu kareye düşmesin
        // (2026-12-13, performans taraması B4): ertele = true ise SetString hemen, Save birkaç kare sonra Update'te. Uygulama
        // arka plana giderse bekleyen yazım hemen yapılır (OnApplicationPause).
        public void Kaydet(bool ertele = false)
        {
            if (Tur) return; PlayerPrefs.SetString(KAYIT, ilerleme.Kaydet()); PlayerPrefs.SetString(KAYIT_G, gunluk.Kaydet()); PlayerPrefs.SetString(KAYIT_R, gecmis.Kaydet());
            if (ertele) kayitKare = 20; else { kayitKare = 0; PlayerPrefs.Save(); }
        }
        int kayitKare;
        // Ekran turu: sabit ilerleme (PlayerPrefs'e yazılmaz), oyuncu görünümü ona göre.
        public void TurIlerleme(Ilerleme il) { if (il == null) return; ilerleme = il; GorunumYenile(); if (menu != null) menu.Kirlet(); }

        // 2026-12-11: eski karakter önizlemesi (ayrı kamera + RenderTexture) kalktı: menü artık gerçek sahnenin kendisi (Sahne.cs),
        // karakter oyunun kamerasıyla büyük çizilir; ikinci kamera ve doku belleği yok.

        // Kadraj: dikey ekranda 10 m genişliğindeki kortun yakın köşeleri ve uzak duvarın üstü görünsün. Eğim sabit, uzaklık
        // ekran oranına göre aranır (düz perspektif; Birdie tuzağı: kaydırılmış izdüşüm kortu çarpıtır).
        // 2026-12-08 ilk gerçek render (ekran-sonuc r2): 40° eğim + 55° açıyla kort telefonda ekranın yalnız orta üçte
        // birini dolduruyordu (genişlik sınırlıyor, boy kısalıyor). 54° eğim + 40° açı kortu boyuna ~%68'e çıkarır.
        int kadrajW, kadrajH; His his; Kamera kamera; const float MAC_FOV = 40f, KADRAJ_ALT = .8f;
        void KadrajKur()
        {
            kadrajW = Screen.width; kadrajH = Screen.height;
            // 2026-12-11: menü sahnesi kamerayı başka açıyla kullanır (Kamera.MenuPoz); taban kadraj hep maç açısıyla çözülsün.
            cam.fieldOfView = MAC_FOV;
            float aspect = Mathf.Max(.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float EGIM = Egim; Vector3 hedef = new Vector3(0, 0, -.5f);
            cam.transform.rotation = Quaternion.Euler(EGIM, 0, 0); Vector3 ileri = cam.transform.forward;
            float ty = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), tx = ty * aspect;
            for (float d = 14; d <= 100; d += .5f)
            {
                Vector3 pos = hedef - ileri * d; cam.transform.position = pos;
                if (Sigar(new Vector3(Kort.YARI_EN + .4f, 0, -Kort.YARI_BOY - .6f), tx * .97f, ty * .9f) && Sigar(new Vector3(Kort.YARI_EN, Kort.ARKA_UST, Kort.YARI_BOY), tx * .97f, ty * .74f)) break;
            }
            // 2026-12-13 (ekran-sonuc r55, telefon): kadrajı genişlik sınırladığı için kortun altında ekranın ~%16'sı boş kalıyordu,
            // skor ve rozetler ise uzak camın üstüne biniyordu. Kamera kendi yukarı ekseninde kaydırılır (eğim ve uzaklık aynı, kort
            // çarpılmaz): yakın köşe ekranın alt %10'una iner, boşluk yukarı, skorun altına geçer. Kaydırma yalnız aşağı doğru ve
            // yakın köşe zaten oradaysa (tablet, boy sınırlı) hiç yok. Servis ipucu (alttan 56 pt) yakın camın önüne düşer, oyuncunun
            // üstüne değil; koç ipucu (alttan 132 pt) oyuncunun ayağının altında kalır.
            Vector3 yk = cam.transform.InverseTransformPoint(new Vector3(Kort.YARI_EN + .4f, 0, -Kort.YARI_BOY - .6f));
            float kay = yk.y + KADRAJ_ALT * ty * yk.z;
            if (kay > 0) cam.transform.position += cam.transform.up * kay;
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
            if (kayitKare > 0 && --kayitKare == 0) PlayerPrefs.Save();
            float dt = Zaman.Dt;   // 2026-12-12: Kit.cs Zaman (video kaydında sabit 1/60), oyunda eskisiyle aynı
            SeyirciGuncelle();
            if (sonucT > 0) { sonucT -= dt; if (sonucT <= 0) { sonucT = -1; MacSonu(); } }
            if (!duraklat && !MacDurdu && !AcilisAcik && Durum == EkranDurum.Mac)
            {
                if (TekrarGuncelle(dt)) { kamera.Guncelle(mac, dt); his.Guncelle(dt); return; }   // tur 5e: tekrar oynarken benzetim durur
                if (!mac.ayar.insanBot && !FilmAcik) Girdi();
                // Vuruş duraklaması (hit-stop): His sert vuruşta zamanı kısa süre durdurur; benzetim ve pozlar onunla ölçeklenir.
                float sdt = dt * his.ZamanOlcegi * OgrZaman * FilmZaman * KritikZaman;   // OgrZaman: öğreticinin 1. adımında ek ağır çekim, yoksa 1
                mac.Guncelle(sdt);
                if (!OgreticiAcik && !mac.ayar.insanBot) ozet.Isle(mac);   // görev sayımı yalnız oyuncunun gerçek maçında
                temasIlk = false; Olaylar(); KocDenetle(); KritikGuncelle(dt);
                temasAni.Ilerle(dt, sdt, mac.saat, temasIlk); his.TemasIlerle(temasAni);   // tur 5a: top, sporcu ve his tek saatten
                if (OgreticiAcik) OgreticiGuncelle(dt);
                if (FilmAcik && FilmGuncelle(dt)) { kamera.Guncelle(mac, dt); his.Guncelle(dt); return; }   // tur 5b: çifti ve kamerayı film kurar
                topV.Ciz(mac.CizTop); gosterge.Ciz(mac);
                // gercekDt (2026-12-11): vuruş klibine geçiş gerçek zamanla ilerler; duraklama (sdt = 0) temas pozunu dondurur ama
                // geçişi dondurmaz (eskiden 72 ms'lik smaç duraklamasında figür %94 eski pozda kalıyordu).
                for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, sdt, dt);
                TekrarKaydet(sdt);
            }
            else if (Durum != EkranDurum.Mac) SahneGuncelle(dt);   // menü ve maç sonu: sahne (yalnız oyuncunun karakteri canlı)
            else { topV.Ciz(mac.CizTop); gosterge.Ciz(mac); for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, 0, 0); }
            // Sıra önemli: önce kamera tabanını yazar, sonra His sarsıntıyı üstüne ekler. İkisi de duraklatmada da çalışır
            // (Birdie 2026-12-07: duraklatılınca sönmeyen sarsıntı ekranı titretiyordu).
            kamera.GirisBekle = AcilisAcik; kamera.Guncelle(mac, dt); his.Guncelle(dt);
            if (mesajT > 0) mesajT -= dt; if (mesaj2T > 0) mesaj2T -= dt; if (kocT > 0 && !MacDurdu) kocT -= dt;
        }

        // Ayarlar ekranı ya da telefonun erişilebilirlik ayarı değişti: kamera, His ve menü yeni değeri alır.
        public void AyarDegisti()
        {
            if (kamera != null) kamera.HareketAzalt(Ayar.HareketAzalt); if (his != null) his.AyarOku(); if (menu != null) menu.AyarYenile();
        }
        void OnApplicationFocus(bool f) { if (f && Ayar.Oku()) AyarDegisti(); }

        // 2026-12-13: uygulama arka plandan dönünce ralli kaldığı yerden aniden sürmesin: maç duraklatma katmanıyla açılır (Devam).
        void OnApplicationPause(bool p)
        {
            if (p && tekrarAcik) TekrarBitir();
            if (p && MacFilm.GirisMi(filmTur)) GirisBitir();
            if (p && FilmAcik) FilmBitir();   // maç bitti: ödül ve kayıt hemen yazılsın, dönüşte kart açık olsun
            duraklat = p; if (p && kayitKare > 0) { kayitKare = 0; PlayerPrefs.Save(); }
            if (p && Durum == EkranDurum.Mac && !Tur && !OgreticiAcik && mac != null && !mac.ayar.insanBot && mac.faz != Faz.Bitti && sonucT <= 0) MacDurdur(true);
        }

        // ---- Girdi: tek parmak. Birdie dersleri: parmak fingerId ile izlenir (GetTouch(0) kenardaki başparmağa takılır),
        // ölçüler 640 px referans yüksekliğe çevrilir ki küçük ve büyük ekranda aynı kaydırma aynı vuruşu versin. ----
        // Gecikme bütçesi (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan oyuncunun yapabilmesi ... arcade
        // hava"). Parmaktan tepkiye yol: (1) eski Input dokunuşu karede bir kez okur (Update başı; ≤ 1 kare, kaçınılmaz); (2) jest
        // tanıma; (3) Core vuruşu; (4) görünür salınım; (5) ses ve titreşim. Eskiden (2) parmak KALKINCA yapılıyordu: tanıma bütün
        // kaydırmayı bekliyordu (60 Hz'de hızlı fiske ~100 ms, orta ~170 ms, yavaş lob ~400 ms). Birdie (GameRoot.ReadInput) parmak
        // ekrandayken vurur: pencere açıkken 70 px + .45 px/ms geçen kaydırma o karede vuruştur, açılmadan geldiyse erken tampona
        // girer. Şimdi aynısı: eşik geçildiği karede (fiske ~35 ms, orta ~60 ms, lob ~140 ms) kaydırma Core'a gider (Komit);
        // parmağın sonraki hareketi o vuruşu değiştirmez. Top henüz erişimde değilse Core kaydırmayı tamponda tutar (Mac.Kaydir).
        // Kalkışta yalnız eşiğe varmamış hareket değerlendirilir: dokunuş (güvenli vuruş), kısa/yavaş kaydırma ve servis (eski yol).
        // Kavis: yay çizen kaydırma eşikte henüz yay okunmaz. Yol bükülmeye başladıysa (KOMIT_BUKUM) Komit yay belli olana (46°)
        // ya da KOMIT_UZUN'a dek bekler: düz kaydırma anında, víbora/kesik için yay çizen oyuncu yalnız kendi çizdiği kadar bekler.
        // Hız: eşikte son 90 ms'nin ortalaması hızlanan fiskeyi düşük okur (smaç bandeja olur); son 45 ms'nin hızıyla büyüğü alınır
        // (Birdie'den bilerek sapma; sabit hızlı kaydırmada ikisi aynıdır).
        // Servis parmak kalkınca kalır (Birdie gibi): zaman baskısı yok, hız bütün hareketten okunur.
        const float KOMIT_PX = 70f, KOMIT_HIZ = .45f, KOMIT_BUKUM = 20f, KOMIT_UZUN = 150f, KAVIS_ACI = 46f;
        struct Iz { public float x, y, t; }
        readonly List<Iz> iz = new List<Iz>(64); int parmak = -1; bool basili, komit; Vector2 basYer; float basT;

        // Ekran turu için sentetik parmak (-bsekran; oyunda hiç kurulmaz): gerçek dokunuş yolunun (Isle) aynısından geçer.
        bool turParmak, turBasili, turOnce; Vector2 turYer;
        public void TurParmak(Vector2 ekran, bool bas) { turParmak = true; turYer = ekran; turBasili = bas; }
        public void TurParmakBitir() { turParmak = false; turBasili = turOnce = false; }
        public Vector2 TopEkran() { var p = cam.WorldToScreenPoint(Kit.W(mac.top.x, mac.top.y, mac.top.z)); return new Vector2(p.x, p.y); }
        // Video kaydı (2026-12-12, EkranTuru.VideoKayit): çizilen topun dünya yeri (TopView alt adım ara değeri + 4,2× çizim
        // yükseltmesi Core yerinden farklı olabilir), ekran izdüşümü, His zaman ölçeği ve olay gözlemcisi. Oyunda TurOlay hep null.
        // Video kaydı (tur 5a): son vuranın çizilen raket kafası ile çizilen topun merkezi arası (m).
        public float RaketTop(Vector3 topYer) { var v = temasAni.Kim >= 0 ? sporcuV[temasAni.Kim] : null; return v != null ? v.RaketUzakligi(topYer) : -1; }
        public Vector3 TopCizilen { get { return topV != null ? topV.CizilenYer : Vector3.zero; } }
        // Sporcunun çizilen yeri, yerde (vuruşta gövde topa göre kayar; yazılar çizilen ayağın altına gelsin).
        public Vector3 SporcuYer(int i) { Vector3 p = sporcuV[i] != null ? sporcuV[i].transform.localPosition : Kit.W(mac.s[i].x, mac.s[i].y, 0); p.y = 0; return p; }
        public Vector3 EkranNokta(Vector3 dunya) { return cam.WorldToScreenPoint(dunya); }
        public float HisZamanOlcegi { get { return his != null ? his.ZamanOlcegi : 1f; } }
        public static System.Action<Olgu> TurOlay;

        // Gecikme ölçümü (ekran turu ve tanı; oyunu etkilemez): dokunuştan Komit'e ve Komit'ten oyuncunun Vurus olayına kare sayısı.
        public int TaniKomitKare = -1, TaniTemasKare = -1, TaniOlcum, TaniTamponlu; public float TaniKomitMs;
        int dokunKare, komitKare; bool olcBekle;
        public string GecikmeTani() { return "komit_kare " + TaniKomitKare + " (" + TaniKomitMs.ToString("0") + " ms) temas_kare " + TaniTemasKare + " olcum " + TaniOlcum + " tamponlu " + TaniTamponlu + " · core tampon alinan " + mac.TamponAlinan + " vuran " + mac.TamponVuran + " dusen " + mac.TamponDusen; }

        void Girdi()
        {
            if (turParmak)
            {   // sentetik parmak: basıldı / sürüyor / kalktı geçişleri gerçek dokunuşla aynı
                bool down = turBasili && !turOnce, up = !turBasili && turOnce; turOnce = turBasili;
                if (turBasili || up) Isle(turYer, down, up);
                return;
            }
            Vector2 pos = Vector2.zero; bool d = false, u = false;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (parmak < 0 && t.phase == TouchPhase.Began) parmak = t.fingerId;
                    if (t.fingerId != parmak) continue;
                    pos = t.position; d = t.phase == TouchPhase.Began; u = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                    Isle(pos, d, u); if (u) parmak = -1; return;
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
            float k = 640f / Mathf.Max(1, Screen.height), ms = Zaman.Simdi * 1000f;
            var p = new Iz { x = ham.x * k, y = (Screen.height - ham.y) * k, t = ms };   // y aşağı artar (Core: yukarı kaydırma dy < 0)
            if (down && (OgrEngel(ham) || DurEngel(ham))) { basili = false; return; }   // öğretici: "Geç" düğmesi ve bitiş ekranı vuruş değildir
            if (down) { iz.Clear(); izKilit = false; izBitT = -1; izJest = Jest.Dokunus; basili = true; komit = false; basYer = new Vector2(p.x, p.y); basT = ms; dokunKare = Time.frameCount; if (mac.faz == Faz.Bitti) { basili = false; return; } }   // maç bitti: sonuç kartı gelir
            if (!basili) return;
            if (iz.Count < 64) iz.Add(p); else iz[63] = p;
            IzJestGuncelle();
            if (up) izBitT = Zaman.Simdi;
            if (!up) { if (!komit && mac.faz == Faz.Ralli) KomitDene(); return; }
            basili = false; if (iz.Count == 0 || komit) return;   // vuruş parmak kalkmadan gitti; kalkış onu değiştirmez
            float dx, dy, hiz; Vektor(90, out dx, out dy, out hiz);
            var son = iz[iz.Count - 1];
            float toplam = Vector2.Distance(basYer, new Vector2(son.x, son.y));
            bool tap = toplam < 12 && ms - basT < 260;
            // Kavis (kalkışta): ilk ve son yarının yönü 46°'den fazla ayrışıyorsa kesik (víbora / slice); eski kural birebir.
            bool kavis = iz.Count >= 6 && toplam > 40 && Bukum() > KAVIS_ACI;
            if (mac.faz == Faz.ServisBekle) { if (!tap && !OgreticiAcik) mac.KaydirServis(dx, dy, hiz); return; }
            Gonder(dx, dy, hiz, tap, kavis);
        }

        // Parmak ekrandayken: eşik geçildiyse kaydırma şimdi gider (yukarıdaki not).
        void KomitDene()
        {
            var son = iz[iz.Count - 1]; float far = Vector2.Distance(basYer, new Vector2(son.x, son.y));
            if (far < KOMIT_PX) return;
            float dx, dy, hiz, hx, hy, hk; Vektor(90, out dx, out dy, out hiz); Vektor(45, out hx, out hy, out hk);
            hiz = Mathf.Max(hiz, hk);
            if (hiz < KOMIT_HIZ) return;
            float bukum = Bukum(); bool kavis = bukum > KAVIS_ACI;
            if (!kavis && bukum > KOMIT_BUKUM && far < KOMIT_UZUN) return;   // yay çiziliyor: belli olsun
            komit = true; Gonder(dx, dy, hiz, false, kavis);
        }

        // Son "pencere" ms'nin vektörü ve hızı (Birdie SwipeVec; 90 ms).
        void Vektor(float pencere, out float dx, out float dy, out float hiz)
        {
            var son = iz[iz.Count - 1]; var a = iz[0];
            for (int i = 0; i < iz.Count; i++) if (son.t - iz[i].t <= pencere) { a = iz[i]; break; }
            float sure = Mathf.Max(16, son.t - a.t); dx = son.x - a.x; dy = son.y - a.y; hiz = Mathf.Sqrt(dx * dx + dy * dy) / sure;
        }
        // Yolun bükülmesi (derece): ilk yarı ile son yarının yön farkı. Yarılardan biri 12 px'ten kısaysa ölçülemez (0): titreyen
        // parmak düz kaydırmayı bekletmesin.
        float Bukum()
        {
            int n = iz.Count; if (n < 3) return 0;
            var b = iz[0]; var o = iz[n / 2]; var son = iz[n - 1];
            float x1 = o.x - b.x, y1 = o.y - b.y, x2 = son.x - o.x, y2 = son.y - o.y;
            if (x1 * x1 + y1 * y1 < 144 || x2 * x2 + y2 * y2 < 144) return 0;
            return Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(y1, x1) * Mathf.Rad2Deg, Mathf.Atan2(y2, x2) * Mathf.Rad2Deg));
        }

        // Kort yönü (2026-12-11; Birdie GameRoot.Yonlu 2026-11-22, yasin: "nereye yapıldıysa vuruş o directiona"). Core yönü ekran
        // oranından okur: r = dx / max(50, |dy|), hedef x = top.x + r · .75 · (hedef y − top.y). .75 kabaca 46° eğimin kısaltmasıdır
        // ve yalnız ekranın ortasında doğrudur: kenarda perspektif çizgileri içe eğilir, yan çizgiye paralel (içe eğik) kaydırma
        // çapraz gidiyordu. Şimdi topun zemindeki izdüşümünden parmak yönünde %8 ekran boyu ilerideki noktanın kort karşılığı alınır
        // ve Core'un formülü o kort yönünü verecek dx'e çevrilir; Core, eşikler ve ±1,3 sınırı (≈ 44° kort açısı) değişmez. Yalnız
        // ileri (yukarı) kaydırmada; aşağı/yana çekişte eski ekran oranı (Birdie ile aynı).
        float KortYonu(float dx, float dy)
        {
            float l = Mathf.Sqrt(dx * dx + dy * dy); if (dy > -1 || l < 1 || mac.s[0].taraf != 0) return dx;
            Vector3 g = cam.WorldToScreenPoint(Kit.W(mac.top.x, mac.top.y, 0)); if (g.z <= 0) return dx;
            float kk = Screen.height * .08f / l;   // ref px (y aşağı) → ekran (y yukarı): dy işaret değiştirir
            Ray ray = cam.ScreenPointToRay(new Vector3(g.x + dx * kk, g.y - dy * kk, 0));
            if (ray.direction.y > -1e-4f) return dx;
            Vector3 w = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
            float ileri = w.z - mac.top.y; if (ileri < .05f) return dx;   // taraf 0'ın ilerisi +y (dünya z)
            return (w.x - mac.top.x) / ileri / .75f * Mathf.Max(50, Mathf.Abs(dy));
        }

        // Kaydırmayı Core'a ver. İsabet: dokunuşun başladığı yer topun ekrandaki yerine ne kadar yakın (gönderildiği an).
        void Gonder(float dx, float dy, float hiz, bool tap, bool kavis)
        {
            float k = 640f / Mathf.Max(1, Screen.height);
            Vector3 ts = cam.WorldToScreenPoint(Kit.W(mac.top.x, mac.top.y, mac.top.z));
            float mesafe = Vector2.Distance(basYer, new Vector2(ts.x * k, (Screen.height - ts.y) * k));
            var sw = new Kaydirma { dx = tap ? dx : KortYonu(dx, dy), dy = tap ? -1 : dy, speed = hiz, dist = mesafe, R = 46, tap = tap, curved = kavis };
            izJest = Mac.JestOku(sw); izKilit = true;   // parmak izi Core'un okuduğu jestin rengine kilitlenir
            bool vurdu = mac.Kaydir(sw);
            TaniKomitKare = Time.frameCount - dokunKare; TaniKomitMs = Zaman.Simdi * 1000f - basT; komitKare = Time.frameCount;
            olcBekle = vurdu || mac.TamponVar;
            // Tampondaki kaydırma (top birkaç kare sonra erişime girecek): parmak hemen hafif bir tık hisseder, vuruşun kendisi
            // temasta gelir. Anında vuran kaydırmada vuruş titreşimi zaten bu karede (His temas başına tek çağrı).
            if (!vurdu && mac.TamponVar) { his.Komit(); TaniTamponlu++; }
        }

        // ---- Olaylar: Core kuyruğu → ses + yazı. (His kanalı Birdie Yerel taşınınca aynı yere bağlanır.) ----
        static readonly string[] PUAN = { "0", "15", "30", "40", "AV" };
        void Olaylar()
        {
            for (int i = 0; i < mac.olguN; i++)
            {
                var e = mac.olgu[i];
                if (TurOlay != null) TurOlay(e);
                switch (e.tur)
                {
                    case Ev.Vurus:
                    {   // üç kanal tek yerden (His): vuruş türü + el + cam çıkışı ses, titreşim ve görseli seçer
                        var sv = mac.s[e.kim];
                        if (OgreticiAcik) OgrVurus(e);
                        if (e.kim == 0 && olcBekle && e.vurus != Vurus.Servis) { olcBekle = false; TaniTemasKare = Time.frameCount - komitKare; TaniOlcum++; }
                        // Temas anı (tur 5a, Core/VurusHis.cs): raket uzaktaysa önce topa girer; ses, titreşim ve halka raketin vardığı
                        // karede (TemasIlerle). Servis ve bot maçı girişsiz: orada raket zaten temasa geri sayıyor.
                        Vector3 ty = Kit.W(e.x, e.y, e.z); bool girer = sv.insan && !mac.ayar.insanBot && e.vurus != Vurus.Servis && sporcuV[e.kim] != null;
                        temasAni.Basla(e.kim, girer ? VurusHis.Giris(sporcuV[e.kim].RaketUzakligi(ty)) : 0, e.x, e.y, e.z, mac.saat - Mathf.Max(0, (1 - sv.sw) / 3.2f)); temasIlk = true;
                        his.Vurus(e.vurus, sv.ters, sv.duvarCikisi, e.a, ty, Kit.W(mac.top.vx, mac.top.vy, mac.top.vz), sv.insan,
                            sv.insan && e.jest != Jest.Yok ? VurusHis.Sinif(e.isabet) : VurusSinif.Temiz, e.kalite, e.guc);
                        if (e.kim == 0 && sv.insan && !OgreticiAcik && !mac.ayar.insanBot) { gosterge.VurusBildir(e.vurus, e.kesik, e.jest); KocVurus(e); }
                        // Güç vuruşu (üç tam zamanlamadan sonraki vuruş): kısa yazı + sarsıntı; ses/titreşim His'in sert vuruş kanalından.
                        if (e.guc) { Mesaj("Güç vuruşu!", .7f); kamera.Sars(.5f); }
                        // Ralli eşikleri (2026-12-13, arcade): 10, 15, 20, sonra her 10 vuruşta bir kısa yazı. Başka yazı varken
                        // ezmez, o eşik geçilir (sayı sonucu ve güç vuruşu önce gelir). Dize yalnız eşikte kurulur (seyrek).
                        if (mac.faz == Faz.Ralli && mac.ralliVurus >= ralliHedef)
                        {
                            if (!OgreticiAcik && mesajT <= 0) Mesaj(Sayi(ralliHedef) + " vuruşluk ralli!", .9f);
                            ralliHedef += ralliHedef < 20 ? 5 : 10;
                        }
                        break;
                    }
                    case Ev.Zemin: his.Zemin(Kit.W(e.x, e.y, e.z), e.a); break;
                    case Ev.Cam: his.Cam(Kit.W(e.x, e.y, e.z), e.a); kamera.Sars(e.a * .6f); if (e.y < 0 && mac.kural.vuran == 1) Koc(3, KOC_CAM); break;
                    case Ev.Tel: his.Tel(Kit.W(e.x, e.y, e.z), e.a); break;
                    case Ev.File: case Ev.Bant: his.File(Kit.W(e.x, e.y, e.z)); break;
                    case Ev.Sayi: ralliHedef = RALLI_KUTLA; his.Sayi(e.kim == 0); kamera.SayiBitti(e.kim); if (!OgreticiAcik) Mesaj(e.odul != Odul.Yok ? OdulYazi(e.odul) : NedenYazi(e.neden, e.kim == 0), e.odul != Odul.Yok ? 1.5f : 1.1f);
                        TekrarSayi(e); SeyirciSayi(e);
                        if (mac.skor.MacBitti && !mac.ayar.insanBot && !OgreticiAcik && !FilmAcik) FilmBaslat(mac.skor.MacKazanan == 0);   // tur 5b: maç sonu sahnesi
                        break;
                    case Ev.ServisHata: ralliHedef = RALLI_KUTLA; Mesaj(e.neden == Neden.TopOyuncuya ? "Servis ortağa değdi" : "Servis hatası", .8f); break;
                    // 2026-12-12 kural turu: üç kanal. Gövde teması: tok ses + titreşim (His.Govde), yazı Sayi'nin neden yazısıyla
                    // gelir ("Top size değdi" / "Top rakibe değdi"). Servis sekmesi: zemin sesi + izi, servisçi oyuncuysa hafif titreşim.
                    // Taraf değişimi: bant yazısı + ses + titreşim (His.TarafDegis); kamera hareketi yok, hareketi azalt bir şey kesmez.
                    case Ev.OyuncuTemas: his.Govde(Kit.W(e.x, e.y, e.z), e.a, mac.s[e.kim].insan); break;
                    case Ev.ServisSekme: his.ServisSekme(Kit.W(e.x, e.y, e.z), e.a, mac.s[e.kim].insan); break;
                    case Ev.TarafDegis: his.TarafDegis(); if (!OgreticiAcik) { mesaj2 = "Taraf değiştir"; mesaj2T = 1.1f + e.a; } break;
                    case Ev.CiftHata: Mesaj("Çift hata", 1f); break;
                    case Ev.Let: Mesaj("Tekrar", .8f); break;
                    case Ev.Mac:
                        if (FilmAcik) break;   // sonuç yazısı ve kart filmden gelir
                        Mesaj(e.kim == 0 ? "Maçı kazandın" : "Maç rakibin", 99);
                        // kariyer maçı: yazı bir an okunsun, sonra sonuç kartı (ödül ve kayıt orada). Bot maçı (ekran turu) ilerleme vermez.
                        if (!mac.ayar.insanBot && Durum == EkranDurum.Mac) { sonKazandi = e.kim == 0; sonucT = 1.4f; }
                        break;
                }
            }
            mac.OlaylariBosalt();
        }
        const int RALLI_KUTLA = 10; int ralliHedef = RALLI_KUTLA;
        void Mesaj(string m, float sure) { mesaj = m; mesajT = sure; }
        // İkinci satır (2026-12-12): taraf değişimi bandı sayı yazısının ALTINDA durur; aynı karede gelen "Sayı sizin" onu ezmesin.
        string mesaj2 = ""; float mesaj2T;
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
                case Neden.TopOyuncuya: return benim ? "Top rakibe değdi" : "Top size değdi";   // FIP Rule 13 (2026-12-12)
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
        string hapT; GUIStyle hapSt, hHapOlcu; Vector2 hapB; float hGucW, hRalliW, h2SW, hSeriW; int hSeriN = -1; string hSeri = "";
        void Hap(float merkezY, string t, GUIStyle st, float u)
        {
            // CalcSize önbelleği (2026-12-13, performans taraması B2): metin ya da stil değişmedikçe ölçü yeniden alınmaz.
            if (!ReferenceEquals(t, hapT) || !ReferenceEquals(st, hapSt)) { hIcerik.text = t; hapB = st.CalcSize(hIcerik); hapT = t; hapSt = st; }
            Vector2 b = hapB; float w = b.x + 32 * u, h = Mathf.Max(44 * u, b.y + 18 * u);   // en az 44 pt: ileride dokunulur olursa hedef hazır
            Rect r = new Rect((Screen.width - w) / 2, merkezY - h / 2, w, h); Kutu(r, H_ZEMIN); Yaz(r, t, st, H_YAZI);
        }

        void OnGUI()
        {
            if (mac == null || AcilisAcik || Durum != EkranDurum.Mac || Event.current.type != EventType.Repaint) return;
            float u = Mathf.Min(Screen.width / 390f, Screen.height / 845f); int ekran = Screen.width * 8192 + Screen.height;
            if (hEkran != ekran || hKutu == null) { hEkran = ekran; HudKur(u); }
            IzCiz(u);   // parmak izi öğreticide de (2026-12-13)
            if (tekrarAcik) { TekrarYazi(u); return; }
            if (FilmAcik && filmPlan != FilmPlan.Genel || MacFilm.GirisMi(filmTur)) { FilmYazi(u); return; }
            if (OgreticiAcik) return;   // öğretici: skor yok, yazılar UI Toolkit'te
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
                hBaski = BaskiKod(); if (hBaski > 0) { hIcerik.text = BASKI[hBaski]; hBaskiW = hHap.CalcSize(hIcerik).x; }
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
            if (hBaski > 0 && mac.faz != Faz.Bitti)
            {   // baskı rozeti (2026-12-13): skorun hemen altında ortada; zincir satırı bir satır aşağı iner
                float bw = hBaskiW + 24 * u; Rect br = new Rect((Screen.width - bw) / 2, ay, bw, 26 * u);
                Kutu(br, H_ZEMIN); Yaz(br, BASKI[hBaski], hHap, BaskiRenk(hBaski)); ay += 32 * u;
            }
            if (!ReferenceEquals(hHap, hHapOlcu)) { hHapOlcu = hHap; hIcerik.text = "Güç hazır"; hGucW = hHap.CalcSize(hIcerik).x; hIcerik.text = "2. servis"; h2SW = hHap.CalcSize(hIcerik).x; hRalliN = -1; hSeriN = -1; }   // stil (ekran boyu) değişince
            if (mac.gucHazir) { float gw = hGucW + 24 * u; Rect gr = new Rect((Screen.width - gw) / 2, ay, gw, 26 * u); Kutu(gr, H_LIME); Yaz(gr, "Güç hazır", hHap, H_ZEMIN); }
            else if (mac.zincir > 0)
            {
                float zw = Mac.ZINCIR_GUC * an + (Mac.ZINCIR_GUC - 1) * aa, zx = (Screen.width - zw) / 2;
                Kutu(new Rect(zx - 10 * u, ay, zw + 20 * u, 22 * u), H_ZEMIN);
                for (int z = 0; z < Mac.ZINCIR_GUC; z++) { GUI.color = z < mac.zincir ? H_LIME : H_CIZGI; GUI.DrawTexture(new Rect(zx + z * (an + aa), ay + 11 * u - an / 2, an, an), hDaire); }
                GUI.color = Color.white;
            }
            // İkinci servis (2026-12-13): ilk servis hatası sonrası gerçek padelde oyuncu bunu bilerek daha güvenli atar; skorun altında
            // ortada, zincir satırının altında. Yazı, renk değil.
            if (mac.faz == Faz.ServisBekle && mac.servisHak == 1)
            {
                float sw2 = h2SW + 24 * u; Rect sr2 = new Rect((Screen.width - sw2) / 2, ay + (mac.gucHazir || mac.zincir > 0 ? 30 * u : 0), sw2, 26 * u);
                Kutu(sr2, H_ZEMIN); Yaz(sr2, "2. servis", hHap, H_YAZI);
            }
            // Sayı serisi (2026-12-13, Core Mac.seri): çiftin art arda kazandığı sayı, 2'den itibaren solda (ralli sayacının karşısı).
            // 4 ve üstü limon; durum yazıyla da ("4 sayı üst üste"). Metin yalnız seri değişince kurulur. Sol üstteki duraklatma
            // düğmesiyle (MenuDurak) çakışmasın diye onun altında.
            if (mac.seri >= 2 && mac.faz != Faz.Bitti)
            {
                if (hSeriN != mac.seri) { hSeriN = mac.seri; hSeri = Sayi(hSeriN) + " sayı üst üste"; hIcerik.text = hSeri; hSeriW = hHap.CalcSize(hIcerik).x; }
                float qw = hSeriW + 24 * u; Rect qr = new Rect(g.xMin + 12 * u, Mathf.Max(ay + 34 * u, ust + 114 * u), qw, 28 * u);   // duraklatma düğmesinin (üstten 58 + 48 pt) altında
                Kutu(qr, H_ZEMIN); Yaz(qr, hSeri, hHap, mac.seri >= 4 ? H_LIME : H_YAZI);
            }
            if (mac.faz == Faz.Ralli && mac.ralliVurus >= RALLI_ESIK)
            {
                if (hRalliN != mac.ralliVurus) { hRalliN = mac.ralliVurus; hRalli = Sayi(hRalliN) + " vuruş"; hIcerik.text = hRalli; hRalliW = hHap.CalcSize(hIcerik).x; }   // metin ve ölçü yalnız sayı değişince
                float rw = hRalliW + 24 * u; Rect rr = new Rect(Screen.width - g.xMin - rw - 12 * u, ay + 34 * u, rw, 28 * u);
                Kutu(rr, H_ZEMIN); Yaz(rr, hRalli, hHap, mac.ralliVurus >= RALLI_UZUN ? H_LIME : H_YAZI);
            }
            // sayı sonucu ortada, ipucu altta (güvenli alanın içinde)
            bool msj = mesajT > 0 && mesaj.Length > 0;
            if (msj) Hap(Screen.height * .38f, mesaj, hMesaj, u);
            if (mesaj2T > 0 && mesaj2.Length > 0) Hap(Screen.height * .38f + 64 * u, mesaj2, hHap, u);   // iki hap 44 pt boy, merkezler 64 pt ara: üst üste binmez
            if (!msj && mac.faz == Faz.ServisBekle && mac.servisci == 0 && mac.araT <= 0 && !mac.ServisDusuyor) Hap(Screen.height - alt - 56 * u, "Servis için yukarı kaydır", hHap, u);
            if (kocT > 0 && kocYazi != null) KocCiz(Screen.height - alt - 132 * u, u);
        }
    }
}
