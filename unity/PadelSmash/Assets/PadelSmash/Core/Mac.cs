// Maç: dört sporcu (oyuncu + otomatik ortak, rakip çift), servis düzeni, ralli, vuruş penceresi, yapay zekâ.
// Birdie'nin Match.cs'inin padel karşılığı; his mekanikleri bilerek aynı (yasin 2026-12-08: "mekanikler benzer olsun, aynı
// zevk"): top erişime girince zaman yavaşlar (vuruş penceresi), kaydırmanın yönü hedefi, hızı vuruş türünü, topa yakınlığı
// isabeti belirler; dokunuş güvenli vuruştur. Padele özgü olan: vurmayıp topu cama bırakmak da bir karardır (pencere
// sekmeden ve camdan sonra yeniden açılır), çift birlikte fileye çıkar ya da geri çekilir.
// Görünüm yalnız sporcu alanlarını ve olay kuyruğunu okur. UnityEngine yok; adım içinde tahsisat yok.
using System;

namespace PadelSmash.Core
{
    public enum Faz { ServisBekle, Ralli, Ara, Bitti }
    public enum Ev { Vurus, Zemin, Cam, Tel, File, Bant, Disari, Sayi, ServisHata, CiftHata, Let, Oyun, Set, Mac, Pencere, ServisHazir, OyuncuTemas, ServisSekme, TarafDegis }
    // 2026-12-12 kural turu (yasin "kuralları da okuyup buna göre davranmanı istiyorum"; kurallar-denetim.md 2.1, 2.2, 2.5), sona eklendi:
    // OyuncuTemas: top bir sporcunun gövdesine değdi (kim = sporcu); hakem kararı (Sayi / ServisHata / Let) hemen arkasından gelir.
    // ServisSekme: servisçinin bıraktığı top vuruştan önce yerde seker (kim = servisçi, a = çarpma hızı).
    // TarafDegis: tek oyun sonrası (tie-break'te 6 puanda bir) taraf değişimi arası (Sayi'nin hemen ardından; a = ek ara sn).
    public enum Isabet { Kotu, Iyi, TamOrta }

    // jest ve kalite (2026-12-10) yalnız oyuncunun kaydırmayla vurduğu Vurus olayında dolar; YZ ve servis için Jest.Yok / 0.
    // kalite: isabetin sürekli hâli (0 kötü … 1 tam orta; TamOrta ≥ .75, Iyi .4–.75, Kotu < .4), geri bildirim yayı için.
    // kesik: kavisli kaydırmayla kesilmiş top (slice vole/yer vuruşu; víbora zaten kesiktir, orada false).
    // guc (2026-12-10 arcade): oyuncunun güç vuruşu (tam orta zinciri doldu, bkz. Mac.zincir). odul: yalnız Sayi olayında;
    // oyuncunun kendi vuruşuyla kazandığı gösterişli sayı (HUD küçük ödül gösterir).
    public struct Olgu { public Ev tur; public int kim; public Vurus vurus; public Isabet isabet; public Neden neden; public float x, y, z, a; public Jest jest; public float kalite; public bool kesik; public bool guc; public Odul odul; }

    // Oyuncunun sayıyı kazandığı gösterişli vuruş (2026-12-10): DuvarCikisi = arka/yan camdan dönen topu (salida) vurup kazandı;
    // PorTres / PorCuatro = smaçı sekip arka duvarın (x3) ya da yan duvarın (x4) üstünden kort dışına çıktı (Kural DisariCikti).
    public enum Odul { Yok, DuvarCikisi, PorTres, PorCuatro }

    // Tanınan kaydırma sınıfı (2026-12-10, yasin "tek parmakla rahat kontrol"; tablo docs'taki yayımlanan tasarım):
    // tür = sınıf × bölge (file önü / dip / baş üstü). Görünüm "ne anladık"ı bununla gösterir.
    public enum Jest { Yok, Dokunus, Hizli, Orta, Yavas, Asagi, Kavis }
    // Yardım kademesi (Birdie adları: Yardımlı · Yarı yardımlı · Pro). Padelde koşu hep otomatik; kademe erişimi, yavaşlamayı,
    // tam orta halkasını, "kötü yok" notunu ve yön düzeltmesini ayarlar.
    public enum Yardim { Yardimli, YariYardimli, Pro }
    // Kaydırmanın vuruş planı: canlı önizleme ve gerçek vuruş aynı planı kullanır (Birdie ShotPlan ilkesi).
    // dik (2026-12-12, B4): file önünde yüksek topa hızlı smaç, kısa ve dik hedef (por tres denemesi); isabet derinliği ters işler.
    public struct AtisPlani { public Vurus tur; public Jest jest; public bool kesik, guvenli, dik; public float tx, ty, guc; }

    // Kaydırma girdisi (Birdie SwipeInput ile aynı anlam): dx, dy 640 px referans yükseklikte ekran pikseli (yukarı = dy < 0),
    // speed px/ms, dist = dokunuşun topun ekrandaki merkezine uzaklığı, R = isabet yarıçapı.
    public struct Kaydirma { public float dx, dy, speed, dist, R; public bool tap, curved; }

    public class Sporcu
    {
        public int taraf, no;             // no 0 = çiftin sağ oyuncusu (kendi bakışına göre), 1 = sol
        public bool insan;
        public float x, y, vx, vy, tx, ty;
        public float hiz = 4.8f, beceri = .6f;
        public float yanX;                // bu sayıda tuttuğu yarı (x işareti); servis atan o sayıda attığı yanda kalır
        // Görünüm için: son vuruş, el, salınım sayacı (1 → 0), hazırlanılan vuruş.
        public Vurus vurus, hazir; public bool ters; public float sw, hazirT = -1;
        public float split;               // rakip vururken küçük sıçrama (1 → 0)
        public bool duvarCikisi;          // son vuruş cam sonrası alındı (klip seçimi)
        public Jest jest; public bool kesik;   // son vuruşun kaydırma sınıfı ve kesik (slice) olup olmadığı (2026-12-10)
        // Son vuruşun istenen hedefi (sapmasız; 2026-12-11 girdi gecikmesi turu): görünüm gövdeyi vuruş anında bu yöne çevirir
        // (yasin "kaydırmam birebir, anında"; parmağın yönü gövdede de okunsun). Yalnız görünüm okur, oyun mantığı kullanmaz.
        public float hedefX, hedefY;
        // Topun Core vuruş anındaki yeri (2026-12-12, tur-2 B1): görünüm raket kafasını bu noktaya getirir (klip harmanı + kök
        // kaydırması) ve ekran turu raket–top uzaklığını buna göre ölçer. Yalnız görünüm okur.
        public float temasX, temasY, temasZ;
    }

    public class MacAyar
    {
        public SkorAyar skor = new SkorAyar { altinPuan = true, setOyun = 4, kazanilacakSet = 1, tieBreak = 5 };   // mobil kısa maç; mağaza sürümü ayarı sonra
        public uint tohum = 1;
        public Yardim yardim = Yardim.Yardimli;
        // Eski ad (2026-12-10'a kadar tek bayrak): true = Yardımlı, false = Pro. Okuyan/yazan kod kırılmasın diye özellik.
        public bool kolay { get { return yardim == Yardim.Yardimli; } set { yardim = value ? Yardim.Yardimli : Yardim.Pro; } }
        public bool insanBot;             // oyuncuyu da yapay zekâ oynatır (bot maçı, vitrin)
        public float ortakBeceri = .6f, rakipBeceri = .5f, insanBeceri = .6f;
        public int ilkServis = 0;
        // Yetenek bonusları (2026-12-10, ilerleme çekirdeği; Ilerleme.Uygula yazar): oran, 0 = bonus yok (eski davranış birebir).
        // Yalnız oyuncuya (s[0]) uygulanır: servis hızı, smaç hızı, kesik topun ilk sekmeden sonraki hızı, cam sonrası vuruşun
        // sapması, koşu hızı. Seviye başı oranlar Ilerleme'de (tahmin, yasin onaylamadı); tavanda bile zamanlama belirleyici kalır.
        public float yServis, ySmac, yKesik, yCam, yAyak;
        // Uygulamalı öğretici (2026-12-11, tur-1 fikir 12): top yalnız Mac.Besle ile oyuna girer. Rakip ve ortak vurmaz, YZ servis
        // atmaz, oyuncunun yarısında alıcı hep oyuncudur (s[0]). false = eski davranış birebir (normal maç ve BotMac bu yola girmez).
        public bool ogretici;
    }

    public class Mac
    {
        public readonly Top top = new Top();
        public readonly Kural kural = new Kural();
        public readonly Skor skor = new Skor();
        public readonly Sporcu[] s = new Sporcu[4];   // 0 oyuncu, 1 ortak (taraf 0); 2, 3 rakip çift (taraf 1)
        public readonly bool[] filede = new bool[2];  // çift file önünde mi (hücum konumu)
        public MacAyar ayar;
        public Faz faz; public float saat, araT; public int servisHak, servisci;
        public int ralliVurus, toplamVurus, sayiNo;

        // Arcade durumu (2026-12-10; HUD okur, yalnız Core yazar). zincir: oyuncunun art arda tam orta (TamOrta) kaydırma vuruşu.
        // Tam orta olmayan oyuncu vuruşu (dokunuş dahil: güvenli vuruş zincir kurmaz) ve oyuncunun çiftinin kaybettiği sayı zinciri
        // sıfırlar; kazanılan sayı zinciri korur (ralliler arası seri, arcade "combo"). zincir ZINCIR_GUC'a varınca gucHazir açılır:
        // sonraki oyuncu vuruşu (türü ne olursa) güç vuruşudur, sonra zincir ve gucHazir sıfırlanır; güç vuruşu zincire sayılmaz.
        // sonOdul: son sayının ödülü (Sayi olayının odul alanıyla aynı); yeni sayıda üzerine yazılır.
        public const int ZINCIR_GUC = 3;
        public int zincir { get; private set; }
        public bool gucHazir { get; private set; }
        public Odul sonOdul { get; private set; }
        // Sayı serisi (2026-12-13, yasin: "Gerçekçilik korunsun ama arcade eğlenceli de olsun"): oyuncunun çiftinin art arda kazandığı
        // sayı. Gerçek padelde de seri (racha) momentumdur; burada yalnız gösterilir, oyunu değiştirmez (YZ okumaz, güç vermez).
        // Kaybedilen sayı sıfırlar, servis hatası (sayı değil) dokunmaz; çift hata sayıdır, sıfırlar. enIyiSeri maç içi en iyi seri.
        public int seri { get; private set; }
        public int enIyiSeri { get; private set; }
        // Son sayıyı kim vurdu (Sporcu indeksi, -1: yok). Görünüm sayı arası sevincinde okur (kazanan vuruşu yapan sevinir).
        public int SonVuran { get { return sonVuranI; } }
        // Son vuruşun zayıflığı (0 sağlam … 1 hazır top), oyuncu vuruşunda dolar; YZ cezalandırmak için okur (2026-12-10 denge).
        float topZayif; int sonVuranI = -1;
        // Kesik vuruş yeteneği (2026-12-10): oyuncunun kesik topu ilk zemin sekmesinden sonra (1 − yKesik) hızla çıkar (daha yavaş
        // ve alçak). Dönüşü artırmak yerine sekme sonrası hız ölçeklenir: uçuş ve hedef aynı kalır, etki tasarım sayfasındaki
        // "sektikten sonra %2 yavaş/alçak" tanımına birebir uyar. Tahmin aynı ölçeklemeyi yapar ki YZ'nin planı canlı topla eş olsun.
        bool kesikBonus;

        // Olay kuyruğu: görünüm her kare okur, sonra OlaylariBosalt çağırır.
        public readonly Olgu[] olgu = new Olgu[32]; public int olguN;
        public void OlaylariBosalt() { olguN = 0; }
        void Yay(Ev e, int kim, float x, float y, float z, float a) { if (olguN >= olgu.Length) return; olgu[olguN] = new Olgu { tur = e, kim = kim, x = x, y = y, z = z, a = a }; olguN++; }

        // Tahmin: son vuruştan itibaren topun yolu (120 Hz örnek). Hakemin kopyası da ileri sarılır ki "top ne zamana kadar oyunda" bilinsin.
        const int TN = 600; const float TDT = Top.DT * 2;
        readonly float[] px = new float[TN], py = new float[TN], pz = new float[TN], pvz = new float[TN]; readonly byte[] psek = new byte[TN]; readonly bool[] pduvar = new bool[TN];
        // Sayı arası sunum topu (Faz.Ara): görünüm CizTop'u çizer.
        public readonly Top araTop = new Top(); public Top CizTop { get { return faz == Faz.Ara ? araTop : top; } }
        int pN; float pBas; readonly Top gTop = new Top(); readonly Kural gKural = new Kural();
        // Plan: karşılayan çiftte topu kim, nerede, ne zaman alacak.
        public int alan = -1; public float planT, planX, planY, planZ; public bool planVole, planDuvar, planYetisir; public float planBaski;   // baski: yetişmek için gereken hız / sporcunun hızı (0 rahat, 1 son anda)

        // ---- Gösterge verisi (2026-12-10, yasin cihaz testi: "padelde top perspektifini anlayamıyorum"; "ikisinde de tam ne
        // zaman vurmalıyım oyuncu bunu anlayabilmeli"). YALNIZ OKUNUR: Tahmin/Planla vuruş başına bir kez yazar, Kaydir son
        // kaydırmanın sonucunu yazar. Rastgele sayı çekmez, hiçbir oyun alanını değiştirmez (core_test bantları aynı kalır).
        // Görünüm (Game/Gosterge) karede yeniden benzetim yapmaz, bu alanları okur.
        // Zamanlamanın gerçeği: kademe (TamOrta/Iyi/Kotu) dokunuşun topun ekrandaki yerine uzaklığından gelir (IsabetOku);
        // zaman iki yoldan girer: (1) Erisim: top erişimde değilse kaydırma hiç vurmaz; (2) uzanma: top iç erişimin (r1)
        // dışında, dış erişimde (r2, alçak top) ise tam orta Iyi'ye düşer. Yani zaman çizgisi üç bölgedir:
        //   [planErisBas, planTamBas)  yalnız Iyi (uzanma, erken)   [planTamBas, planTamSon]  tam orta mümkün
        //   (planTamSon, planErisSon]  yalnız Iyi (uzanma, geç)      dışı: kaydırma vurmaz ("erken"/"geç")
        // planT bu bölgenin önerilen ortasıdır (planlayıcının seçtiği en rahat temas; YZ de burada vurur).
        // Erişim aralığı alıcının durma noktasından (tx, ty) ölçülür; sporcu oraya koşarken gerçek konumu biraz farklıdır (yaklaşık).
        public int planNo { get; private set; }               // her Planla'da artar (görünüm "yeni plan" anlar)
        public float planTamBas, planTamSon, planErisBas, planErisSon;
        public bool planTamVar;                                 // planlanan temas anında top iç erişimde (r1) mi
        public bool inisVar; public float inisX, inisY, inisT;  // alıcı yarıda tahmin edilen ilk zemin sekmesi (oyun saati)
        public float IdealKalan { get { return planT - saat; } }                       // planlanan temasa kalan oyun saniyesi
        public bool InsanAlici { get { return alan == 0 && planYetisir && faz == Faz.Ralli && kural.canli; } }   // s[0] planlanan alıcı (insanBot'ta da doğru)
        public bool PencereAcik { get { return pencereAcik; } }                        // ağır çekim penceresi (insanBot'ta hep false)
        public float TamOrtaOran { get { return ayar.yardim == Yardim.Pro ? TAM_ORTA_PRO : TAM_ORTA; } }   // isabet halkası (dist / R)
        // Son oyuncu kaydırması (Kaydir yazar). sonKaydirmaFark = saat − planT (oyun sn; − erken, + geç), plan oyuncunun değilse NaN.
        // sonKaydirmaBolge: −2 erişimden önce (vurmadı), −1 uzanma bölgesi erken, 0 tam orta bölgesi, +1 uzanma geç, +2 erişimden
        // sonra (vurmadı); plan yoksa 0. Kademe sonKaydirmaIsabet'te (vurduysa).
        public int sonKaydirmaNo { get; private set; }
        public bool sonKaydirmaVurdu { get; private set; }
        public Isabet sonKaydirmaIsabet { get; private set; }
        public float sonKaydirmaFark { get; private set; }
        public int sonKaydirmaBolge { get; private set; }

        uint rs;
        float R01() { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; }
        float Gauss() { return (R01() + R01() + R01() - 1.5f) * 1.4f; }
        static float Hyp(float a, float b) { return (float)Math.Sqrt(a * a + b * b); }
        static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

        public Mac(MacAyar a)
        {
            ayar = a; rs = a.tohum * 2654435761u | 1u; top.tohum = rs ^ 0x9E3779B9u | 1u;
            for (int i = 0; i < 4; i++) s[i] = new Sporcu { taraf = i / 2, no = i % 2 };
            s[0].insan = true; s[0].beceri = a.insanBeceri; s[1].beceri = a.ortakBeceri; s[2].beceri = s[3].beceri = a.rakipBeceri;
            s[0].hiz *= 1 + a.yAyak;   // Ayak hızı yeteneği (2026-12-10): Planla aynı hızı kullanır, yetişme planı tutarlı kalır
            skor.Sifirla(a.skor, a.ilkServis);
            kural.letErtele = true;   // 2026-12-10 kural denetimi (FIP Kural 9): file servisi kararı ikinci sekmeye/tele kadar bekler
            ServisKur(.6f);
            // Maç başında sporcular yerlerinde başlar (2026-12-12, tur-2): eskiden dördü de (0, 0)'da doğup ilk adımda file dibine
            // (±0,5 m) ışınlanıyor, sonra servis yerlerine koşuyordu.
            for (int i = 0; i < 4; i++) { s[i].x = s[i].tx; s[i].y = s[i].ty; }
            ServisTopu();
        }

        // ---- Konum ----
        // Taraf 0'ın sağı +x, taraf 1'in sağı −x (Kort.ServisKutusunda ile aynı kural).
        static float SagX(int taraf) { return taraf == 0 ? 1f : -1f; }
        static float YSign(int taraf) { return taraf == 0 ? -1f : 1f; }
        public static float EV_FILE = 2.7f, EV_DIP = 8.1f, EV_X = 2.5f, EV_X_FILE = 2.0f;
        // File önü yan duruş (2026-12-13, ML ölçümü e11 + core_test orta): EV_X_FILE eskiden dipteki gibi 2,5 m idi; ortaya, fileden
        // ~5 m'ye atılan düz drive iki file oyuncusunun arasından (4,6–5 m boşluk) geçiyor, vole "son anda" (baskı ~.9) alınıp
        // ıskalanıyordu: kural YZ'sine karşı orta drive sayıların %63'ünü alıyordu, eğitilen model bunu buldu. Gerçek padelde file
        // çifti ortayı kapatır. 2,0 m: orta drive %63 → %49, kenar drive (x 3,5) %42 → %43 (açılmadı); botmac: acemi dokunan
        // 11,1 → 12,3 vuruş/sayı, Pro/.85 %60. 1,7 m ortayı %43'e indirir ama kenarı denemedik.
        // Planlayıcının tepki payı ve baskı eşiği (2026-12-12, B3). Eskiden koşu süresi d / azami hız idi ve TEPKI .27 sn bunu dengeleyen
        // genel bir paydı (ivme 18 m/s²'de kalkış kaybı ~.13 sn). Koşu süresi artık ivmeli modelden (KosuSure) geldiği için kalkış payı
        // içinde; gövde Core'da rakibin vuruş karesinde koşmaya başlar, ayrı bir gecikme yok. TEPKI .27 kalsaydı yakın toplarda
        // baskı ikiye katlanıyordu (√(2d/a) kısa yolda d/v'den büyük): ölçüm (BOTMAC_HIZLI, eşit YZ) vuruş/sayı 11,0 → 6,4, YZ ıskası
        // ve "yetişemez" planlar arttı. Tarama (vuruş/sayı): tepki .27 → 6,4 · 0 → 8,4 · .1 + baskı eşiği .6 → 10,7. Baskı eşiği
        // (YZ ıskası, oyuncunun geç top hatası, uyumsuzluk) bu yüzden BASKI_ESIK kadar kaydı (eski .5/.4 → .6/.5).
        const float TEPKI = .1f, BASKI_ESIK = .1f;

        void EvKonumu(Sporcu a, out float x, out float y)
        {
            x = a.yanX * (filede[a.taraf] ? EV_X_FILE : EV_X); y = YSign(a.taraf) * (filede[a.taraf] ? EV_FILE : EV_DIP);
            // Çift birlikte kayar: top hangi yandaysa ikisi de o yana yarım adım kapanır (ortayı açık bırakmamak için).
            if (faz == Faz.Ralli) x += Clamp(top.x * .28f, -1.1f, 1.1f);
            x = Clamp(x, -4.5f, 4.5f);
        }

        void ServisKur(float bekle)
        {
            faz = Faz.ServisBekle; araT = bekle; servisHak = 2; ralliVurus = 0; alan = -1; tamponVar = false; servisDusus = false;
            int st = skor.ServisciTaraf; servisci = st * 2 + skor.ServisciOyuncu; bool sag = skor.ServisSagdan;
            for (int i = 0; i < 4; i++) s[i].yanX = SagX(s[i].taraf) * (s[i].no == 0 ? 1 : -1);
            // Servis atan o sayıda attığı yanda kalır; ortağı öbür yarıyı alır.
            var sv = s[servisci]; var so = s[st * 2 + (1 - sv.no)];
            sv.yanX = SagX(st) * (sag ? 1 : -1); so.yanX = -sv.yanX;
            filede[st] = true; filede[1 - st] = false;
            for (int i = 0; i < 4; i++) { float hx, hy; EvKonumu(s[i], out hx, out hy); s[i].tx = hx; s[i].ty = hy; s[i].hazirT = -1; s[i].hazir = Vurus.Yok; }
            sv.tx = sv.yanX * 2.2f; sv.ty = YSign(st) * (Kort.SERVIS_CIZGI + .35f);
            ServisTopu();
        }
        // Servis topu servisçinin GERÇEK konumunda (2026-12-12, tur-2 ölçümü): eskiden hedef noktada (tx, ty) duruyordu; sayı bitince
        // servis yerine yürüyen oyuncu araT dolunca kaydırabildiği için top gövdeden 4,8 m'ye kadar uzakta, havada asılı vuruluyordu
        // (core_test dinamik, 8 maç). Şimdi top elde taşınır gibi sporcuyla gelir ve servis ancak sporcu yerine varınca açılır
        // (SERVIS_YERINDE; YZ servisçisi zaten bu eşikle atıyordu). Servis çizgisinin gerisi Yuru'nun sınırıyla korunur.
        public const float SERVIS_YERINDE = .3f;
        void ServisTopu() { var sv = s[servisci]; top.Koy(sv.x + SagX(sv.taraf) * .35f, sv.y, .85f); top.durdu = true; }

        // ---- Servis sekmesi (2026-12-12, FIP Rule 6; kurallar-denetim.md 2.2, P1: "ilk görülen kural farkı") ----
        // Padelde servisçi topu bırakır, top servis çizgisinin gerisinde bir kez yerde seker, bel hizasında ya da altında vurulur.
        // Eskiden top elde asılıydı ve kaydırma anında vuruluyordu. Artık kaydırma (ya da YZ'nin servis kararı) yalnız BIRAKIŞI
        // başlatır: hedef, hız ve sapma o anda sabitlenir, top Core'un gerçek fiziğiyle (Top.Adim: yerçekimi, direnç, hıza bağlı
        // sekme) düşer, seker ve yükselir; vuruş, sekmeden sonra top SERVIS_VURUS_Z'ye çıktığı (ya da tepeye vardığı) 240 Hz adımda
        // olur (temas beklemesi gibi: oyuncu ne zaman kaydırırsa kaydırsın temas o andadır). Hakem bu sürede kapalıdır (kural.canli
        // false): bırakılan topun sekmesi servis değildir.
        // Süre (yasin akıcılık; denetim ≤ 0,35–0,45 sn): 0,9 m'den serbest düşüş tek başına 0,43 sn sürer ve sekme bırakış boyuna
        // çıkamaz (e .775). Bu yüzden top aşağı sektirilir (SERVIS_ITIS 5 m/s; oyuncular da topu çoğu kez böyle vurarak sektirir):
        // 0,95 m → sekme (6,6 m/s, hıza bağlı sekme eşiğinin altında) → 0,85 m'ye çıkış 0,37 sn (core_test kuralmac ölçer, sınır 0,45).
        // Temas 0,85 m: bel altı (Rule 6) ve eski elde tutma boyuyla AYNI, servis yolu ve hata oranı değişmez. İlk deneme 0,9 m /
        // 3,5 m/s / 0,7 m (0,42 sn) idi: servis daha alçaktan çıkınca bütün ralli sıraları değişti ve tampon testinin iki tohumu,
        // gösterge testinin üç planı farklı durumlara düştü; aynı temas boyu bu kaymayı ortadan kaldırdı.
        // ServisKalan: görünüm servisçinin klibini temasa geri sayar (vuruşta sw = 1 aynı temas karesinden devam eder).
        public const float SERVIS_BIRAK_Z = .95f, SERVIS_ITIS = 5f, SERVIS_VURUS_Z = .85f, SERVIS_DUSUS_ENCOK = .8f;
        bool servisDusus, sdSekti; float sdTx, sdTy, sdGuc, sdSapma, sdBas, sdTemasSaat;
        public bool ServisDusuyor { get { return servisDusus; } }
        public float ServisKalan { get { return servisDusus ? Math.Max(0, sdTemasSaat - saat) : 0; } }
        static bool ServisVurusAni(Top t, bool sekti) { return sekti && (t.vz <= 0 || t.z >= SERVIS_VURUS_Z); }
        void ServisBirak(float tx, float ty, float guc, float sapma)
        {
            var sv = s[servisci];
            sdTx = tx; sdTy = ty; sdGuc = guc; sdSapma = sapma; servisDusus = true; sdSekti = false; sdBas = saat;
            top.Koy(sv.x + SagX(sv.taraf) * .35f, sv.y, SERVIS_BIRAK_Z); top.vz = -SERVIS_ITIS;
            // Temas anı aynı fizikle bir kez ileri sarılır (tahmin kopyası; vuruşta Tahmin zaten üzerine yazar). Tahsisat yok.
            top.Kopyala(gTop); bool sk = false; int n = 0;
            while (n < (int)(SERVIS_DUSUS_ENCOK / Top.DT)) { gTop.Adim(); n++; for (int k = 0; k < gTop.temasN; k++) if (gTop.temas[k].yuzey == Yuzey.Zemin) sk = true; if (ServisVurusAni(gTop, sk)) break; }
            sdTemasSaat = saat + n * Top.DT;
            sv.hazir = Vurus.Servis; sv.hazirT = sdTemasSaat;
        }
        void ServisDususAdim()
        {
            top.Adim();
            for (int k = 0; k < top.temasN; k++)
                if (top.temas[k].yuzey == Yuzey.Zemin && !sdSekti) { sdSekti = true; Yay(Ev.ServisSekme, servisci, top.temas[k].x, top.temas[k].y, top.temas[k].z, top.temas[k].hiz); }
            // Emniyet: fizik beklenmedik bir yol çizerse (olmamalı) servis yine de atılır, oyun asılı kalmaz.
            if (!ServisVurusAni(top, sdSekti) && saat - sdBas < SERVIS_DUSUS_ENCOK) return;
            servisDusus = false; faz = Faz.Ralli;
            Vur(s[servisci], Vurus.Servis, sdTx, sdTy, sdGuc, sdSapma, Isabet.Iyi);
        }
        bool ServisciYerinde() { var sv = s[servisci]; return Hyp(sv.x - sv.tx, sv.y - sv.ty) < SERVIS_YERINDE; }

        // Dururken ya da giderken d metreyi koşma süresi (Yuru'nun modeli: IVME, FREN, azami hız; split bonusu yok sayılır,
        // planlayıcı temkinli kalsın). (hx, hy, hl): hedefe yön ve uzaklık; hızın hedef yönündeki bileşeni başlangıç hızıdır,
        // ters yöndeyse önce durulur. Yanal hız yok sayılır. Tahsisat yok.
        public static float KosuSure(Sporcu a, float hx, float hy, float hl, float d)
        {
            if (d <= 0) return 0;
            float v0 = hl > 1e-3f ? (a.vx * hx + a.vy * hy) / hl : 0, t = 0, vm = YonHiz(a, hx, hy);
            if (v0 < 0) { t = -v0 / FREN; d += v0 * v0 / (2 * FREN); v0 = 0; }
            if (v0 > vm) v0 = vm;
            float d1 = (vm * vm - v0 * v0) / (2 * IVME);
            if (d <= d1) return t + (-v0 + (float)Math.Sqrt(v0 * v0 + 2 * IVME * d)) / IVME;
            return t + (vm - v0) / IVME + (d - d1) / vm;
        }
        // Yöne bağlı azami hız (2026-12-19, tur-4a; yasin "adımlamalar"). Sporcu hep fileye bakar (taraf 0 +y, taraf 1 −y). Eskiden
        // her yönde aynı azami hız vardı: 6 m geri koşu 4 m ileri koşudan hızlı ortalamaya çıkıyordu (core_test dinamik [2]); lobun
        // üstünden aşıp arka cama gitmesi çifte bedava geliyordu. İnsan geri koşuda ileri koşunun ort. %69,8'ine çıkar (%60–79, K31
        // Bates); padelde uzun geri koşuda oyuncu kalçasını çevirip çapraz adım atar, saf geri adımdan biraz hızlıdır: GERI_K .72.
        // Yan kaydırma (chassé) arada, YAN_K .88 (tahmin, kaynak yok). Ara yönler bakış açısının kosinüsüyle doğrusal. Yuru,
        // planlayıcı (KosuSure) ve tampon tahmini (KosuYol) aynı değeri kullanır: yetişme planı tutarlı kalır.
        public const float YAN_K = .88f, GERI_K = .72f;
        public static float YonHiz(Sporcu a, float dx, float dy)
        {
            float l = Hyp(dx, dy); if (l < 1e-4f) return a.hiz;
            float c = (a.taraf == 0 ? dy : -dy) / l;
            return a.hiz * (c >= 0 ? YAN_K + (1 - YAN_K) * c : YAN_K + (GERI_K - YAN_K) * -c);
        }
        // t saniyede koşulabilecek yol (v0: hedef yönündeki başlangıç hızı, ≥ 0).
        public static float KosuYol(float v0, float vm, float t)
        {
            if (t <= 0) return 0; if (v0 < 0) v0 = 0; if (v0 > vm) v0 = vm;
            float t1 = (vm - v0) / IVME;
            return t <= t1 ? v0 * t + .5f * IVME * t * t : v0 * t1 + .5f * IVME * t1 * t1 + vm * (t - t1);
        }

        // ---- Erişim ----
        // Raket kolu ~1,2 m (Kolay 1,5); alçak topa uzanma daha geniş. Baş üstü 2,9 m'ye kadar (sıçrayarak).
        public bool Erisim(Sporcu a, out bool uzanma)
        {
            uzanma = false;
            if (faz != Faz.Ralli || !kural.canli || kural.vuran == a.taraf || top.disarda) return false;
            if (Kort.TarafOf(top.y) != a.taraf || top.z < .15f || top.z > 2.9f) return false;
            if (kural.servis && kural.sek == 0) return false;                       // servis sekmeden karşılanmaz
            if (kural.servis && a != Karsilayan()) return false;                     // servisi yalnız çaprazdaki karşılar
            float d = Hyp(top.x - a.x, top.y - a.y), r1 = a.insan ? ERISIM_IC[(int)ayar.yardim] : 1.2f, r2 = a.insan ? ERISIM_DIS[(int)ayar.yardim] : 1.8f;
            if (d <= r1) return true;
            if (d <= r2 && top.z < 1.4f) { uzanma = true; return true; }
            return false;
        }
        // Kademe başına erişim (Yardımlı, Yarı, Pro). Yardımlı ve Pro eski Kolay/Usta değerleri; Yarı ikisinin arası (2026-12-10).
        public static readonly float[] ERISIM_IC = { 1.5f, 1.35f, 1.2f }, ERISIM_DIS = { 2.2f, 2.0f, 1.8f };
        Sporcu Karsilayan() { int rt = 1 - kural.vuran; return s[rt * 2 + (kural.servisSagdan ? 0 : 1)]; }

        // ---- Vuruş penceresi (Birdie ile aynı sabitler) ----
        // 2026-12-12 (yasin TF 10: "hala top havada uçuyor gibi", "top fiziğini anladığını sanmıyorum"): ağır çekim tabanı
        // .56/.64/.72 → .85/.90/.95. Görünen yerçekimi tabanın karesiyle ölçeklenir (%31/%41/%52 idi, şimdi %72/%81/%90):
        // her vuruştan önce top havada asılı kalıyordu. Tüy top kendiliğinden yavaşladığı için Birdie'de doğal duran pencere
        // padel topunda (balistik) süzülme gibi okunuyor. Bağışlama artık erken kaydırma tamponu ve temas beklemesinden gelir.
        public const float PENCERE_KOLAY = .85f, PENCERE_USTA = .95f, PENCERE_IN = .12f, PENCERE_OUT = .15f, PENCERE_VURUS_OUT = .05f;
        public const float PENCERE_YARI = .90f;   // 2026-12-10: Yarı yardımlı, Kolay ile Usta tabanının ortası
        public float PencereTaban() { return ayar.yardim == Yardim.Yardimli ? PENCERE_KOLAY : ayar.yardim == Yardim.YariYardimli ? PENCERE_YARI : PENCERE_USTA; }
        public float pencereK = 1; bool pencereVurus, pencereAcik;
        // Pencere yalnız vuruş anının çevresinde (2026-12-10, yasin build 2: "yerçekimi ... sorunlu"). Ağır çekim k, görünen
        // yerçekimini k² ile çarpar (Yardımlı .45 → 0,2 g). Eskiden pencere top erişimde olduğu sürece açıktı: dipteki oyuncuya
        // gelen top sekmeden önce erişime girip sekme, yükseliş ve iniş boyunca ağır çekimde kalıyordu; zeminle etkileşimin en
        // okunur anı "ay yerçekimi"nde oynuyordu. Birdie'nin tüy topu dirençle zaten süzülür, orada bu fark görünmez; padel topu
        // balistiktir. Şimdi: oyuncu bu topu planlanan alıcıysa (alan == 0, yetişir) pencere planlanan temastan PENCERE_ONCE oyun
        // saniyesi önce açılır, sekme gerçek hızda görünür; giriş rampası Birdie'deki gibi (PencereYakin, 2026-10-27) temastan
        // PENCERE_ONCE + PencereOn önce başlar ki pencere açıldığında taban tam olsun. Oyuncu planlanmamışsa (ortağın topuna
        // atlama, beklenmedik dönüş) eski kural: erişimde açık. Taban sabitleri Birdie'yle aynı kalır (telefonda kaydırmaya
        // yetişmek için gerekli; bilerek gerçeklikten sapma). Vuruşla erken kaydırmak serbest, yalnız ağır çekimsiz.
        // .22 sn (tahmin): Yardımlı'da ≈ .5 sn gerçek zaman. Ölçüm (20 maç, plan anında kaydıran bot): oyuncu vuruşlarının %96'sı
        // ağır çekimde (önce %94); oyuncu yarısındaki zemin sekmelerinin ağır çekimde görüneni %21 → %6.
        // 2026-12-10 yasin (build 2): "top mekaniği gerçekçi değil ... yerçekimi". 0,45 tabanda görünen yerçekimi gerçeğin
        // %20'siydi (g ∝ ölçek²), top sekmede asılı kalıyordu. Taban .56/.64/.72'ye çıktı (görünen yerçekimi %31-52); tenis de
        // aynı bulguyla tabanını yükseltti. Tepki süresi daralır: cihazda denenecek, gerekirse pencere öne alınır.
        public const float PENCERE_ONCE = .22f;
        public float PencereOn() { return PENCERE_IN * (1 + PencereTaban()) / 2; }
        void PencereAdim(float dt)
        {
            bool uz; bool erisir = !ayar.insanBot && Erisim(s[0], out uz);
            bool planli = !ayar.insanBot && alan == 0 && planYetisir && faz == Faz.Ralli && kural.canli;
            float kalan = planT - saat;
            bool pencere = erisir && (!planli || kalan <= PENCERE_ONCE);
            bool rampa = planli && !pencere && kalan <= PENCERE_ONCE + PencereOn() && kalan > -.3f;
            if (pencere && !pencereAcik) Yay(Ev.Pencere, 0, top.x, top.y, top.z, 0);
            pencereAcik = pencere;
            float taban = PencereTaban(), hedef = pencere || rampa ? taban : 1, aralik = 1 - taban;
            if (pencere) pencereVurus = false;
            if (pencereK > hedef) pencereK = Math.Max(hedef, pencereK - aralik * dt / PENCERE_IN);
            else if (pencereK < hedef) pencereK = Math.Min(hedef, pencereK + aralik * dt / (pencereVurus ? PENCERE_VURUS_OUT : PENCERE_OUT));
        }

        // ---- Döngü ----
        float birikim;
        // dt: gerçek kare süresi. Pencere çarpanı içeride uygulanır; fizik 240 Hz sabit adımla ilerler.
        public void Guncelle(float dt)
        {
            if (faz == Faz.Bitti) return;
            PencereAdim(dt);
            birikim += dt * pencereK; int n = 0;
            while (birikim >= Top.DT && n++ < 16) { birikim -= Top.DT; Adim(); }
            if (birikim > Top.DT) birikim = 0;   // uzun kare (duraklama dönüşü): arayı kapatmaya çalışma
            // Erken kaydırma tamponu gerçek zamanla yaşlanır (pencere çarpanı uygulanmaz: insanın tepki payı gerçek zamandadır).
            // Bu karenin adımları tamponu zaten denedi; süre bittiyse kaydırma "erken" ıskadır (TamponDus).
            // Temas beklemesinde (top erişimde, rakete gelmesi bekleniyor) tolerans süresi işlemez; yalnız emniyet sınırı var.
            if (tamponVar)
            {
                tamponYas += dt;
                if (!tamponTemas) { if (tamponYas > TamponSure) TamponDus(); }
                else if (tamponYas > TEMAS_BEKLE_ENCOK)
                {
                    bool tuz; if (Erisim(s[0], out tuz)) { bool erken = tamponErken; tamponVar = false; TamponVuran++; KaydirVur(tamponSw, tuz, erken); } else TamponDus();
                }
            }
            top.araOran = Clamp(birikim / Top.DT, 0, 1); top.zamanK = pencereK; araTop.araOran = top.araOran; araTop.zamanK = 1;   // yalnız sunum (TopView ara değerleme)
        }

        void Adim()
        {
            const float dt = Top.DT; saat += dt;
            top.onX = top.x; top.onY = top.y; top.onZ = top.z;   // Ara/servis adımında top durur: ara değerleme titremesin
            for (int i = 0; i < 4; i++) Yuru(s[i], dt);
            switch (faz)
            {
                case Faz.ServisBekle:
                    if (servisDusus) { ServisDususAdim(); break; }
                    ServisTopu();
                    // Bekleme bitse de servisçi yerine varana kadar araT sıfırın hemen üstünde tutulur: "servis hazır" ipucu, oyuncunun
                    // kaydırması (KaydirServis araT <= 0 ister) ve YZ servisi aynı anda açılır.
                    if (araT > 0) { araT -= dt; if (araT <= 0) { if (!ServisciYerinde()) araT = 1e-6f; else Yay(Ev.ServisHazir, servisci, top.x, top.y, top.z, servisHak); } break; }
                    var sv = s[servisci];
                    if (!ayar.ogretici && (!sv.insan || ayar.insanBot) && Hyp(sv.x - sv.tx, sv.y - sv.ty) < .3f) YzServis(sv);
                    break;
                case Faz.Ralli:
                    top.Adim();
                    for (int k = 0; k < top.temasN; k++)
                    {
                        var t = top.temas[k];
                        Yay(t.yuzey == Yuzey.Zemin ? Ev.Zemin : t.yuzey == Yuzey.Cam ? Ev.Cam : t.yuzey == Yuzey.Tel ? Ev.Tel : t.yuzey == Yuzey.File ? Ev.File : t.yuzey == Yuzey.Bant ? Ev.Bant : Ev.Disari, -1, t.x, t.y, t.z, t.hiz);
                        Karar kr = kural.TemasAl(ref t);
                        if (kr != Karar.Yok) { KararUygula(kr); return; }
                        if (kesikBonus && t.yuzey == Yuzey.Zemin) { KesikSekme(top); kesikBonus = false; }
                        if (t.yuzey == Yuzey.Bant || t.yuzey == Yuzey.File) Tahmin();   // file topun yolunu değiştirdi
                    }
                    // Erken kaydırma tamponu (2026-12-11): erişime girdiği İLK 240 Hz örnekte vurulur, YZ'den önce (oyuncunun isteği).
                    if (tamponVar)
                    {
                        bool tuz;
                        if (Erisim(s[0], out tuz))
                        {
                            if (!tamponTemas) { tamponTemas = true; tamponYas = 0; KaydirmaKaydi(); }   // erişime girdi: kayıt bir kez, artık temas beklenir
                            if (TemasYakin(s[0], tuz, tamponPlan.tur)) { bool erken = tamponErken; tamponVar = false; TamponVuran++; KaydirVur(tamponSw, tuz, erken); if (faz != Faz.Ralli) break; }
                        }
                        // Beklerken erişim kısa süre kapanabilir (top sekmeden hemen önce .15 m altına iner, sonra yükselir: tohum 5309);
                        // o zaman beklemeye devam. Yalnız top gerçekten gittiğinde (karşı yarı, dışarı, sayı bitti) ıska.
                        else if (tamponTemas && (Kort.TarafOf(top.y) != 0 || top.disarda || !kural.canli || kural.vuran == 0)) TamponDus();
                    }
                    if (alan >= 0 && !ayar.ogretici) { var a = s[alan]; if (!a.insan || ayar.insanBot) YzVurusDene(a); }
                    if (faz != Faz.Ralli) break;
                    if (kural.canli && !ayar.ogretici && GovdeDenetle()) break;
                    // Güvenlik: hakemin karar veremediği bir durumda (olmamalı) ralli asılı kalmasın.
                    if (top.durdu && kural.canli) { durTemas.x = top.x; durTemas.y = top.y; KararUygula(kural.TemasAl(ref durTemas) == Karar.Yok ? Karar.Let : Karar.Sayi); }
                    break;
                case Faz.Ara:
                    // Sayı arasında top fiziği sürer (2026-12-12, tarama oyun-tasarimi.md 1; ekran turu r36 top.csv kare 436+): eskiden top
                    // sayının bittiği karede havada donuyordu, "top havada asılı" okunuyordu. Yalnız sunum kopyası (araTop) yürür: maçın topu
                    // ve hakem dokunulmaz (ilk denemede asıl top yürüyünce sporcuların sayı arası yerleşimi değişti, botmac dengesi kaydı).
                    if (!araTop.durdu)
                    {
                        araTop.Adim();
                        for (int k = 0; k < araTop.temasN; k++) { var t = araTop.temas[k]; if ((t.yuzey == Yuzey.Zemin || t.yuzey == Yuzey.Cam) && t.hiz > 1.5f && !araTop.yuvar) Yay(t.yuzey == Yuzey.Zemin ? Ev.Zemin : Ev.Cam, -1, t.x, t.y, t.z, t.hiz); }
                    }
                    araT -= dt;
                    if (araT <= 0) { if (skor.MacBitti) { faz = Faz.Bitti; Yay(Ev.Mac, skor.MacKazanan, 0, 0, 0, 0); } else ServisKur(.5f); }
                    break;
            }
            for (int i = 0; i < 4; i++) { var a = s[i]; if (a.sw > 0) a.sw = Math.Max(0, a.sw - dt * 3.2f); if (a.split > 0) a.split = Math.Max(0, a.split - dt * 3.5f); }
        }
        Temas durTemas = new Temas { yuzey = Yuzey.Zemin };

        // Koşu dinamiği (2026-12-12, tur-2 B3; yasin "gerçekçi, kontrol edilebilir, kayma yok"). Eskiden tek ivme 18 m/s² (her yönde,
        // fren dahil): %90 hıza 0,24 sn, tam hızda ters dönüş 0,51 sn; insan çıkış ivmesinin [T 4–7 m/s²] ~3 katı, "kayma" hissinin
        // Core tarafı. Şimdi:
        //  - IVME: hızlanma (hız yönünde artış ve yön değiştirmenin yanal bileşeni) 9,5 m/s² [T, B3 kararı 9–10].
        //  - FREN: yavaşlama 16 m/s² (insan durmayı kalkıştan hızlı yapar [T]); varışta hedef hız frenle durulabilecek hızla sınırlı
        //    (√(2·FREN·.85·d)), yani aşma yok. Yön değiştirmek zaman alır: tam hızda ters dönüş = fren + yeniden kalkış.
        //  - Split step: rakip vururken yapılan küçük sıçrama (a.split 1 → 0, ~0,3 sn) ilk adıma SPLIT_BONUS ek ivme verir.
        // Planlayıcı (KosuSure) ve tampon tahmini (KosuYol) aynı modeli kullanır: yetişemeyeceği topa koşmaya başlamaz.
        // Oyuncunun koşusu yine otomatik ve rakibin vuruş karesinde başlar (Vur → Tahmin → Planla aynı adımda).
        public const float IVME = 9.5f, FREN = 16f, SPLIT_BONUS = .35f;
        // Hareket alanı (2026-12-19, tur-4a): hedef de alanın içine kırpılır. Eskiden yalnız konum kırpılıyordu: cama yapışık topa
        // planlanan duruş (y ≈ 9,9) alanın 0,3 m dışındaydı, sporcu tam hızla 9,6 m sınırına koşup tek karede duruyor (0,1 sn'de
        // 45 m/s² "ivme", core_test gercek), iç hızı sıfırlanmadığı için sonraki karelerde sınıra karşı "yerinde koşuyordu".
        // Şimdi fren modeli sınırda durur; sınıra yine çarpılırsa (ani hedef değişimi) o yöndeki hız sıfırlanır.
        public const float ALAN_X = 4.6f, ALAN_ON = .5f, ALAN_ARKA = 9.6f;
        void Yuru(Sporcu a, float dt)
        {
            float ys0 = YSign(a.taraf), tyk = Clamp(a.ty * ys0, ALAN_ON, ALAN_ARKA) * ys0, ayOnce = a.y * ys0;
            float dx = Clamp(a.tx, -ALAN_X, ALAN_X) - a.x, dy = tyk - a.y, d = Hyp(dx, dy);
            float hedef = Math.Min(YonHiz(a, dx, dy), Math.Min((float)Math.Sqrt(2 * FREN * .85f * Math.Max(0, d - .01f)), d * 12f));   // varışta frenle dur
            float hx = d > 1e-3f ? dx / d * hedef : 0, hy = d > 1e-3f ? dy / d * hedef : 0;
            float ex = hx - a.vx, ey = hy - a.vy, ivme = IVME * (1 + SPLIT_BONUS * a.split), v = Hyp(a.vx, a.vy);
            if (v > .05f)
            {   // hız yönünde bileşen: azalıyorsa fren, artıyorsa ivme; yanal bileşen (dönüş) ivme sınırında
                float ux = a.vx / v, uy = a.vy / v, ep = ex * ux + ey * uy, nx = ex - ep * ux, ny = ey - ep * uy, en = Hyp(nx, ny), my = ivme * dt;
                ep = ep < 0 ? Math.Max(ep, -FREN * dt) : Math.Min(ep, ivme * dt);
                if (en > my) { nx *= my / en; ny *= my / en; }
                ex = ep * ux + nx; ey = ep * uy + ny;
            }
            else { float e = Hyp(ex, ey), m = ivme * dt; if (e > m) { ex *= m / e; ey *= m / e; } }
            a.vx += ex; a.vy += ey; a.x += a.vx * dt; a.y += a.vy * dt;
            if (a.x > ALAN_X || a.x < -ALAN_X) { a.x = Clamp(a.x, -ALAN_X, ALAN_X); a.vx = 0; }
            // Servisçi servis çizgisinin önüne geçmez; ama sayı fileye yakın bittiyse oraya YÜRÜR (2026-12-12, tur-2 ölçümü: sınır
            // eskiden ilk adımda uygulanıyordu, fileden 6,6 m geri tek karede ışınlanıyordu, 8 maçta 269 kare; servis artık ancak
            // yerine varınca açıldığı için ileride atılamaz). Çizginin gerisine geçtikten sonra öne kaymayı yine sınır keser.
            float ys = YSign(a.taraf), cizgi = Kort.SERVIS_CIZGI + .2f, ay0 = a.y * ys; float ay = Clamp(ay0, ALAN_ON, ALAN_ARKA);
            if (ay != ay0) a.vy = 0;
            // 2026-12-19 (tur-4c): yalnız çizgiyi ÖNE doğru geçerken durdurur. Eskiden çizginin 5 cm önündeki bant her adımda çizgiye
            // kırpıyordu: fileden geri yürüyen servisçi banda girince 3–5 cm geriye atlıyordu (core_test gercek, servis hatası
            // sonrası 0,1 sn'de ~43 m/s²).
            if (faz == Faz.ServisBekle && a == s[servisci] && ayOnce >= cizgi && ay < cizgi) { ay = cizgi; a.vy = 0; }
            a.y = ay * ys;
        }

        // ---- Topun oyuncuya değmesi (2026-12-12, FIP Rule 13; kurallar-denetim.md 2.1, P1: "gövdeye çarpan smaç devam ediyordu") ----
        // Gövde dikey silindir: yarıçap GOVDE_R (omuz yarı genişliği, ~0,25 m), boy 0–GOVDE_BOY (Core sporcuları gerçek ölçekte, ~1,8 m;
        // görünümün BUYUT büyütmesi yalnız okunurluk içindir, kural ona bakmaz). Top merkezinin bu adımdaki yolu (önceki → şimdiki konum,
        // 240 Hz'de en çok ~0,14 m) silindire Top.R kadar yaklaşırsa temas. Raket önceliği: değen sporcu o anda topa vurabiliyorsa
        // (Erisim: vuruş sırası onun çiftinde, top erişimde) önce raket denenir; oyuncuda bekleyen kaydırma (tampon) hemen vurur, YZ
        // refleksle (YzRefleks) vurur. Vuramazsa (kaydırma yok, refleks ıskası) top gövdeye değer. Vuranın kendisi vuruştan sonra
        // GOVDE_MUAF süresince sayılmaz: temas noktası raket (gövdeden 0,6–1 m, KlipTemas); topun ilk adımları gövdenin yanından
        // geçebilir, bu kural dışı bir model artığıdır. Az önce ıskalayan YZ'nin (iskaI, "raket geç kalır") refleks hakkı yoktur: raketi
        // topu geçti; eskiden o top ikinci sekmeyle aynı sayıyı kaybettiriyordu, şimdi gövdeye değerse aynı sayı daha erken ve
        // doğru adla biter (sonuç değişmez, botmac ayrı sayar). Öğreticide kapalı: besleme vuruşu öğretir, kural dersi değildir.
        // Biçim (ilk ölçümden sonra, aynı gün): tek silindir (0,25 m, 1,8 m) baş hizasından geçen lobların %40'ını "kafaya değdi"
        // sayıyordu; baş omuz genişliği değildir. Gövde 0–GOVDE_OMUZ yarıçap GOVDE_R, baş GOVDE_OMUZ–GOVDE_BOY yarıçap GOVDE_BAS.
        public const float GOVDE_R = .25f, GOVDE_OMUZ = 1.5f, GOVDE_BAS = .11f, GOVDE_BOY = 1.78f, GOVDE_MUAF = .15f;
        float vurusSaat = -1; int iskaI = -1;   // iskaI: bu topu az önce ıskalayan YZ (raketi geçti; refleks hakkı yok)
        public int GovdeTemasN { get; private set; }   // tanı (core_test botmac): maçtaki gövde teması sayısı
        public int GovdeIskaN { get; private set; }    // bunların ıskadan sonra gelenleri (raket geç kaldı, top gövdeye çarptı)
        bool GovdeDenetle()
        {
            if (top.disarda || top.durdu || vurusSaat == saat) return false;   // bu adımda vuruş oldu: yol vuruştan önceki konumdan ölçülür
            for (int i = 0; i < 4; i++)
            {
                var a = s[i];
                if (i == sonVuranI && saat - vurusSaat < GOVDE_MUAF) continue;
                if (!GovdeKesisir(a)) continue;
                bool uz;
                if (i != iskaI && Erisim(a, out uz))
                {
                    if (a.insan && !ayar.insanBot) { if (tamponVar) { bool erken = tamponErken; tamponVar = false; TamponVuran++; KaydirVur(tamponSw, uz, erken); return true; } }
                    else { YzVurusDene(a, true); if (vurusSaat == saat || faz != Faz.Ralli || !kural.canli) return true; }
                }
                GovdeTemasN++; if (i == iskaI) GovdeIskaN++;
                Karar kr = kural.OyuncuTemas(a.taraf);
                if (kr == Karar.Yok) return false;
                Yay(Ev.OyuncuTemas, i, top.x, top.y, top.z, top.Hiz());
                KararUygula(kr); return true;
            }
            return false;
        }
        bool GovdeKesisir(Sporcu a)
        {
            float ax = top.onX, ay = top.onY, az = top.onZ, dx = top.x - ax, dy = top.y - ay, dz = top.z - az, ll = dx * dx + dy * dy;
            float u = ll > 1e-8f ? Clamp(((a.x - ax) * dx + (a.y - ay) * dy) / ll, 0, 1) : 1;
            float cx = ax + dx * u - a.x, cy = ay + dy * u - a.y, cz = az + dz * u, r = (cz > GOVDE_OMUZ ? GOVDE_BAS : GOVDE_R) + Top.R;
            return cx * cx + cy * cy <= r * r && cz >= 0 && cz <= GOVDE_BOY + Top.R;
        }

        void KararUygula(Karar kr)
        {
            // Sayı bitti ama bekleyen kaydırma vuramadı: ıskadır, göstergede yazılsın ("Erken"/"Geç"; eskiden kaydırma anında yazılırdı).
            if (tamponVar) TamponDus();
            alan = -1; pencereAcik = false;
            if (kr == Karar.Let) { Yay(Ev.Let, kural.vuran, top.x, top.y, top.z, 0); faz = Faz.ServisBekle; araT = .7f; HazirSifirla(); return; }
            if (kr == Karar.ServisHata)
            {
                servisHak--;
                if (servisHak > 0) { Yay(Ev.ServisHata, kural.vuran, top.x, top.y, top.z, (float)kural.neden); olgu[olguN - 1].neden = kural.neden; faz = Faz.ServisBekle; araT = .8f; HazirSifirla(); return; }
                Yay(Ev.CiftHata, kural.vuran, top.x, top.y, top.z, 0);
                SayiVer(1 - kural.vuran, kural.neden); return;
            }
            SayiVer(kural.kazanan, kural.neden);
        }
        void HazirSifirla() { for (int i = 0; i < 4; i++) { s[i].hazirT = -1; s[i].hazir = Vurus.Yok; } var sv = s[servisci]; sv.tx = sv.yanX * 2.2f; sv.ty = YSign(sv.taraf) * (Kort.SERVIS_CIZGI + .35f); }

        public int sonKazanan = -1; public Neden sonNeden;
        public const float TARAF_ARA = 1.2f;            // tahmin: yazının okunacağı ve ritüelin hissedileceği en kısa ara (gerçek: 90 sn)
        public int TarafDegisN { get; private set; }
        void SayiVer(int taraf, Neden n)
        {
            sonKazanan = taraf; sonNeden = n; sayiNo++;
            int ns = olguN; Yay(Ev.Sayi, taraf, top.x, top.y, top.z, ralliVurus); if (olguN > ns) olgu[ns].neden = n;
            Olay o = skor.SayiVer(taraf);
            if ((o & Olay.Oyun) != 0) Yay(Ev.Oyun, skor.OlayTaraf, 0, 0, 0, 0);
            if ((o & Olay.Set) != 0) Yay(Ev.Set, skor.OlayTaraf, 0, 0, 0, 0);
            top.Kopyala(araTop); faz = Faz.Ara; araT = (o & (Olay.Oyun | Olay.Set)) != 0 ? 1.6f : 1.1f;
            // Taraf değişimi (2026-12-12, FIP Rule 1/4; kurallar-denetim.md 2.5, P1): Skor olayı üretiyordu, Mac yok sayıyordu. Gerçek
            // padelde tek oyunlardan sonra (tie-break'te her 6 puanda) çiftler kort yarısı değiştirir; sebebi rüzgâr, güneş ve ışığın
            // iki yarıya eşit dağılmasıdır. Oyunda ikisi de yok ve kort simetrik; kamera hep oyuncu çiftinin arkasında. Fiziksel
            // takas (bütün sporcuların y işaretini, taraf 0 = y < 0 varsayımını, servis kutusu, kaydırma yönü, öğretici beslemesi ve
            // kameranın çevrilmesi) oyuncuya görünür hiçbir şey değiştirmeden geniş bir Core + görünüm riskidir: yapılmadı, geometri
            // aynı kalır. Kuralın oyuncunun yaşadığı tarafı ritüeldir: "Taraf değiştir" arası (görünüm: yazı + ses + titreşim) ve
            // TARAF_ARA kadar uzayan mola. Maç bittiyse ara yok.
            if ((o & Olay.TarafDegis) != 0 && !skor.MacBitti) { araT += TARAF_ARA; TarafDegisN++; Yay(Ev.TarafDegis, skor.OlayTaraf, 0, 0, 0, TARAF_ARA); }
            // Arcade: ödül yalnız oyuncunun kendi vuruşuyla kazandığı sayıda; kaybedilen sayı zinciri ve hazır gücü düşürür.
            Odul od = Odul.Yok;
            if (taraf == 0 && sonVuranI == 0 && kural.vuran == 0)
            {
                if (n == Neden.DisariCikti && s[0].vurus == Vurus.Remate) od = Math.Abs(top.y) > Kort.YARI_BOY - .05f ? Odul.PorTres : Odul.PorCuatro;
                else if (s[0].duvarCikisi && (n == Neden.CiftSekme || n == Neden.DisariCikti || n == Neden.GeriDondu)) od = Odul.DuvarCikisi;
            }
            sonOdul = od; if (olguN > ns) olgu[ns].odul = od;
            if (taraf != 0) { zincir = 0; gucHazir = false; seri = 0; }
            else { seri++; if (seri > enIyiSeri) enIyiSeri = seri; }
            for (int i = 0; i < 4; i++) { s[i].tx = s[i].x; s[i].ty = s[i].y; s[i].hazirT = -1; }
        }

        // ---- Vuruş ----
        // Tüm vuruşların tek çıkışı (oyuncu, ortak, rakip, servis). sapma: hedefe eklenecek hata (m, standart sapma).
        // spin: NaN = tablonun dönüşü, değilse kesik vuruşun dönüşü. dikeyK: yükseklik hatasının sapmaya oranı (YZ .8; oyuncuda
        // isabete göre daha küçük, 2026-12-10: kötü vuruş zayıf ve kısa olsun, rastgele fileye gitmesin).
        void Vur(Sporcu a, Vurus tur, float tx, float ty, float guc, float sapma, Isabet isabet, float spin = float.NaN, float dikeyK = .8f, Jest jest = Jest.Yok, float kalite = 0, float payEk = 0, float zayif = 0, bool gucVurus = false, bool fileHata = false)
        {
            bool servis = tur == Vurus.Servis;
            // Kim vurursa vursun bekleyen erken kaydırma düşer (2026-12-11): ortak topu aldıysa ya da oyuncu zaten vurduysa o kaydırma
            // bu topa aitti; sessiz düşer (ıska yazılmaz, çünkü top oyuncunun erişimine hiç girmedi).
            tamponVar = false;
            a.hedefX = tx; a.hedefY = ty; a.temasX = top.x; a.temasY = top.y; a.temasZ = top.z;
            // 2026-12-10 kural denetimi: hakemin vuruş kararı (file üstünden vuruş, çift vuruş, bekleyen let) artık uygulanır;
            // eskiden dönüş değeri yok sayılıyordu, karar çıksa canli kapanır ama top uçmaya devam ederdi (ralli asılı kalırdı).
            a.duvarCikisi = !servis && kural.duvarSonrasi;
            if (!servis) { Karar vk = kural.Vurus(a.taraf, top.y); if (vk != Karar.Yok) { KararUygula(vk); return; } }
            // Yetenek bonusları yalnız oyuncuda (2026-12-10): servis ve smaç hızı çözücüye giden hız çarpanından; çözücü hedefi korur.
            // Kesik bonusu: kavisli kesik vuruş ve doğası kesik olan bandeja/víbora/dejada/blok (servis hariç).
            bool oyuncu = a == s[0];
            if (oyuncu) { if (servis) guc *= 1 + ayar.yServis; else if (tur == Vurus.Remate) guc *= 1 + ayar.ySmac; }
            kesikBonus = oyuncu && ayar.yKesik > 0 && (!float.IsNaN(spin) || tur == Vurus.Bandeja || tur == Vurus.Vibora || tur == Vurus.Dejada || tur == Vurus.Blok);
            float hx = tx + Gauss() * sapma, hy = ty + Gauss() * sapma * 1.3f;
            // Hedef hep karşı yarıda kalsın (hata topu fileye ya da dışarı taşıyabilir; kendi sahasına nişan almaz).
            float ys = YSign(a.taraf); if (hy * ys > -.4f) hy = -.4f * ys;
            float vx, vy, vz, wx, wy, wz;
            Atis.Coz(tur, top.x, top.y, top.z, hx, hy, guc, spin, payEk, out vx, out vy, out vz, out wx, out wy, out wz, tur == Vurus.Globo ? LobAcisi(a) : float.NaN);
            vz += Gauss() * sapma * dikeyK;   // yükseklik hatası: fileye takılan ve uzun kaçan toplar buradan doğar
            // Oyuncunun kesin file hatası: dikey hız, top fileye vardığında ~0,45 m'de olacak biçimde yeniden kurulur (direnç topu
            // daha da geciktirir, yani daha alçak geçer: hata kesin kalır). Hız ve yön aynı; görüntü "fileye gömdü".
            if (fileHata) { float tf = Math.Abs(top.y) / Math.Max(1f, Math.Abs(vy)); vz = (.45f - top.z + .5f * Top.G * tf * tf) / tf; }
            top.durdu = false; top.yuvar = false; top.vx = vx; top.vy = vy; top.vz = vz; top.wx = wx; top.wy = wy; top.wz = wz;
            if (servis) kural.ServisBasla(a.taraf, skor.ServisSagdan);
            a.vurus = tur; a.sw = 1; a.hazirT = -1; a.hazir = Vurus.Yok; a.jest = jest; a.kesik = !float.IsNaN(spin);
            a.ters = !servis && (top.x - a.x) * SagX(a.taraf) < -.05f;   // top gövdenin solundaysa ters el (raket hep sağ elde)
            ralliVurus++; toplamVurus++;
            sonVuranI = Array.IndexOf(s, a); topZayif = zayif; vurusSaat = saat; iskaI = -1;
            int n0 = olguN; Yay(Ev.Vurus, sonVuranI, top.x, top.y, top.z, top.Hiz());
            if (olguN > n0) { olgu[n0].vurus = tur; olgu[n0].isabet = isabet; olgu[n0].jest = jest; olgu[n0].kalite = kalite; olgu[n0].kesik = a.kesik; olgu[n0].guc = gucVurus; }   // kuyruk doluysa başka olayın üstüne yazma
            if (a.insan) pencereVurus = true;
            // Çiftin konumu: lob ve chiquita fileye çıkış vuruşudur; servis atan da çıkar. Sert/derin vuruşta olduğu yerde kalır.
            // Chiquita ve blok yerinde bırakır: fileyi ancak rakibi geri iten vuruş (lob) ya da rakip dipteyken derin vuruş kazandırır.
            if (tur == Vurus.Globo || tur == Vurus.Servis || tur == Vurus.Volea || tur == Vurus.Bandeja || tur == Vurus.Vibora || tur == Vurus.Remate) filede[a.taraf] = true;
            else if ((tur == Vurus.Drive || tur == Vurus.Sert || tur == Vurus.Bajada) && !filede[1 - a.taraf]) filede[a.taraf] = true;
            // Rakip vururken küçük sıçrama (split step): karşı çift hazırlanır.
            for (int i = 0; i < 4; i++) if (s[i].taraf != a.taraf) s[i].split = 1;
            Tahmin();
        }

        void KesikSekme(Top t) { float f = 1 - ayar.yKesik; t.vx *= f; t.vy *= f; t.vz *= f; }

        // Topun yolunu ileri sar ve karşılayan çift için plan yap.
        void Tahmin()
        {
            top.Kopyala(gTop); kural.Kopyala(gKural); pBas = saat; pN = 0; bool kb = kesikBonus;
            for (int i = 0; i < TN; i++)
            {
                bool bitti = false;
                for (int k = 0; k < 2 && !bitti; k++)
                {
                    gTop.Adim();
                    for (int j = 0; j < gTop.temasN; j++)
                    {
                        if (gKural.TemasAl(ref gTop.temas[j]) != Karar.Yok) { bitti = true; break; }
                        if (kb && gTop.temas[j].yuzey == Yuzey.Zemin) { KesikSekme(gTop); kb = false; }
                    }
                    if (gTop.durdu) bitti = true;
                }
                if (bitti) break;
                px[i] = gTop.x; py[i] = gTop.y; pz[i] = gTop.z; pvz[i] = gTop.vz; psek[i] = (byte)gKural.sek; pduvar[i] = gKural.duvarSonrasi; pN = i + 1;
            }
            Planla();
        }

        // Tanı (core_test orta, yalnız test): son tahmin yolunun özeti; oyunda çağrılmaz (tahsisat yapar).
        public string TahminTani()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pN; i += 24) sb.Append(((i + 1) * TDT).ToString("0.00")).Append(':').Append(px[i].ToString("0.0")).Append(',').Append(py[i].ToString("0.0")).Append(',').Append(pz[i].ToString("0.0")).Append(psek[i] > 0 ? "s" + psek[i] : "").Append(pduvar[i] ? "w" : "").Append(' ');
            return sb.ToString();
        }
        void Planla()
        {
            int rt = 1 - kural.vuran; alan = -1; planYetisir = false;
            float enIyi = 1e9f, enBas = 1; int enI = -1, enA = -1; float gec = saat - pBas;
            for (int ai = 0; ai < 2; ai++)
            {
                var a = s[rt * 2 + ai];
                if (kural.servis && a != Karsilayan()) continue;
                if (ayar.ogretici && rt == 0 && ai == 1) continue;   // öğretici: oyuncunun topu ortağa kaymasın
                for (int i = 0; i < pN; i += 2)
                {
                    float t = (i + 1) * TDT - gec; if (t < .08f) continue;
                    if (Kort.TarafOf(py[i]) != rt || pz[i] < .3f || pz[i] > 2.75f) continue;
                    bool vole = psek[i] == 0; if (vole && kural.servis) continue;
                    float dg = Hyp(px[i] - a.x, py[i] - a.y), d = Math.Max(0, dg - .9f);  // gövde topa 0,9 m'ye gelsin yeter
                    // tepki payı: rakibin vuruşunu okuma süresi. Koşu süresi ivme/fren modeliyle (2026-12-12 B3; eskiden d / azami hız).
                    float bas = KosuSure(a, px[i] - a.x, py[i] - a.y, dg, d) / Math.Max(.03f, t - TEPKI);
                    if (bas > 1) continue;
                    float m;
                    if (vole)
                    {   // Vole/baş üstü: file önündeki için doğal; dipteki oyuncu topu sektirmeyi yeğler.
                        // Baş üstü (bandeja/víbora/smaç) servis çizgisinin gerisine kadar alınır: lobu sektirmek fileyi kaybettirir.
                        float yf = Math.Abs(py[i]); bool ust = pz[i] > 1.9f;
                        m = (yf < (ust ? 7.6f : 6f) ? (ust ? .3f : .35f) : 2.2f) + Math.Abs(pz[i] - (ust ? 2.4f : 1.4f)) * .35f + t * .15f;
                        if (pz[i] < .7f) m += 1.2f;                                // diz altı vole zordur
                        if (ust && pvz[i] > 0) m += 1f;                            // yükselen topa baş üstü vurulmaz
                        m += KlipTemas.AralikDisi(ust ? Vurus.Bandeja : Vurus.Volea, false, false, pz[i]) * KLIP_DISI_K;
                    }
                    else
                    {   // Sektikten sonra: bel hizası ve top alçalırken en rahat; cam sonrası da olur (duvar çıkışı).
                        m = .5f + Math.Abs(pz[i] - .95f) * .9f + (pvz[i] > 0 ? .25f : 0) + (pduvar[i] ? .15f : 0);
                        if (Math.Abs(py[i]) > 9.3f || Math.Abs(px[i]) > 4.5f) m += .8f; // cama yapışık top
                        m += KlipTemas.AralikDisi(Vurus.Drive, false, pduvar[i], pz[i]) * KLIP_DISI_K;
                        // Bajada (2026-12-20, tur-4f): arka camdan yüksek dönen top omuz üstünde, inerken vurulabilir. Eskiden yer
                        // vuruşunun ideal boyu (.95) bu topu beklemeye zorluyordu: bajada vuruşların %0'ı, sayıların %0'ı (K20 erkek:
                        // sayıların %14–17'sinde). Aday yalnız cam sonrası, arka camdan dönen (|y| > 7), inen ve bajada klibinin
                        // aralığındaki (1,6–2,5 m) toptur; o zaman yer vuruşu maliyetiyle bajada maliyetinin küçüğü alınır.
                        if (pduvar[i] && pvz[i] <= 0 && pz[i] > BAJADA_ALT && pz[i] < 2.5f && Math.Abs(py[i]) > 7f)
                            m = Math.Min(m, BAJADA_M - BAJADA_M_USTA * Ustalik(a) + Math.Abs(pz[i] - 2.05f) * .6f + KlipTemas.AralikDisi(Vurus.Bajada, false, true, pz[i]) * KLIP_DISI_K);
                    }
                    m += d * .12f + bas * .7f;                                    // uzağa ve son ana kalan koşu
                    if (m < enIyi && YoldaDurur(a, rt, i, vole)) m += GOVDE_YOL_CEZA;   // topun yolunda beklenmez (2026-12-12, aşağıda)
                    if (m < enIyi) { enIyi = m; enI = i; enA = rt * 2 + ai; enBas = bas; }
                }
            }
            if (enA < 0)
            {   // Kimse yetişemiyor: en yakın olan yine de koşar (görüntü: uzanır, kaçırır).
                int son = -1; for (int i = pN - 1; i >= 0; i--) if (Kort.TarafOf(py[i]) == rt) { son = i; break; }
                if (son < 0) { inisVar = false; planTamVar = false; planNo++; return; }   // gösterge: plan yok
                float da = Hyp(px[son] - s[rt * 2].x, py[son] - s[rt * 2].y), db = Hyp(px[son] - s[rt * 2 + 1].x, py[son] - s[rt * 2 + 1].y);
                enA = rt * 2 + (da <= db ? 0 : 1); if (kural.servis) enA = Array.IndexOf(s, Karsilayan()); if (ayar.ogretici && rt == 0) enA = 0; enI = son;
            }
            else planYetisir = true;
            alan = enA; planT = pBas + (enI + 1) * TDT; planX = px[enI]; planY = py[enI]; planZ = pz[enI]; planVole = psek[enI] == 0; planDuvar = pduvar[enI]; planBaski = planYetisir ? enBas : 1;
            var al = s[alan]; float ysn = YSign(rt);
            al.hazirT = planT; al.hazir = planZ > 1.9f ? Vurus.Bandeja : planVole ? Vurus.Volea : Vurus.Drive;
            // Duruş (2026-12-12, tur-2 B2): top ekrandaki raketin temas noktasına gelsin. Eskiden sabit yarım kol (yan 0,45 m, ileri
            // 0,25 m) idi; ekrandaki klibin raketi ise gövdenin 0,6–1,0 m yanında ve 0,6–1,2 m önünde (KlipTemas, ×1,3 figür), top
            // gövdenin dibinde vuruluyordu. Yön ve oran klipten (hazırlanan aile, el, temas yüksekliği), uzunluk DURUS_AZAMI'yla
            // sınırlı: YZ erişimi 1,2 m (Erisim r1); daha uzak duruş YZ'yi "uzanma" cezasına sokup dengeyi bozardı. Kalan fark görünümün
            // kök kaydırmasıdır (KlipTemas.KAYMA_AZAMI). El: top gövdenin hangi yanındaysa (forehand yanı yeğlenir, eski kural).
            bool ters = (planX - al.x) * SagX(rt) < 0 && Math.Abs(planX - al.x) >= .3f;
            float kz, ky, ki; KlipTemas.Nokta(al.hazir, ters, planDuvar, planZ, out kz, out ky, out ki);
            float kl = Hyp(ky, ki), kk = kl > DURUS_AZAMI ? DURUS_AZAMI / kl : 1; durusYan = ky * kk; durusIleri = ki * kk;
            al.tx = Clamp(planX - SagX(rt) * durusYan, -4.6f, 4.6f); al.ty = planY + ysn * durusIleri;
            // Top çiftin üstünden aşıp dipte alınacaksa çift geri çekilir; karşı çift fileyi alır.
            if (!planVole && Math.Abs(planY) > 6.2f) { if (filede[rt]) filede[1 - rt] = true; filede[rt] = false; }
            for (int i = 0; i < 4; i++) { if (i == alan) continue; float hx, hy; EvKonumu(s[i], out hx, out hy); s[i].tx = hx; s[i].ty = hy; }
            GostergeKur(rt, enI, al);
        }

        // Topun yolunda durma (2026-12-12, gövde kuralı turu). Gövde teması sayı kaybı olunca ölçüm (BOTMAC_HIZLI, 815 sayı): planlanan
        // alıcı, vuracağı topun ÖNCEKİ yolunun üstünde bekliyordu (başının üstünden geçip arka camdan dönecek lob, önünde sekip
        // gövdesine gelecek drive); sayıların %2,8'i gövdeyle bitiyor, %9'unda refleks vuruşu gerekiyordu. Gerçek oyuncu oynayacağı
        // topun yolundan çekilir. Aday temasın duruş noktası (aynı KlipTemas duruşu) o temastan önceki tahmin örneklerine gövde
        // yarıçapı + GOVDE_YOL_PAY kadar yakınsa aday GOVDE_YOL_CEZA kadar pahalılaşır (yasak değil: başka aday yoksa yine seçilir).
        // Yalnız en iyi adaydan ucuz olanlar denetlenir; örnek taraması 2'şer adım, tahsisat yok.
        public const float GOVDE_YOL_PAY = .2f, GOVDE_YOL_CEZA = 1.5f;
        bool YoldaDurur(Sporcu a, int rt, int i, bool vole)
        {
            Vurus h = pz[i] > 1.9f ? Vurus.Bandeja : vole ? Vurus.Volea : Vurus.Drive;
            bool ters = (px[i] - a.x) * SagX(rt) < 0 && Math.Abs(px[i] - a.x) >= .3f;
            float kz, ky, ki; KlipTemas.Nokta(h, ters, pduvar[i], pz[i], out kz, out ky, out ki);
            float kl = Hyp(ky, ki), kk = kl > DURUS_AZAMI ? DURUS_AZAMI / kl : 1;
            float sx = px[i] - SagX(rt) * ky * kk, sy = py[i] + YSign(rt) * ki * kk;
            int j0 = Math.Max(0, (int)((saat - pBas) / TDT));
            for (int j = j0; j < i; j += 2)
            {
                if (pz[j] > GOVDE_BOY + Top.R) continue;
                float r = (pz[j] > GOVDE_OMUZ ? GOVDE_BAS : GOVDE_R) + Top.R + GOVDE_YOL_PAY, ddx = px[j] - sx, ddy = py[j] - sy;
                if (ddx * ddx + ddy * ddy < r * r) return true;
            }
            return false;
        }

        // Planlayıcı (2026-12-12, B1): top ailenin klip raketinin ulaşmadığı yükseklikteyse (KlipTemas.AralikDisi, m) maliyet. Eski
        // ideal yükseklikler (yer .95, vole 1,4, baş üstü 2,4) kalır; bu terim yalnız aralık dışına iter (yer > 1,66, baş üstü > 2,34).
        const float KLIP_DISI_K = .8f;
        public const float DURUS_AZAMI = 1.05f;
        float durusYan, durusIleri;   // son planın duruş ofseti (gövde çerçevesi): temas beklemesi aynı noktayı kullanır

        // Gösterge verisi (yalnız okunur alanlar; yukarıdaki not). Tahmin dizisini bir kez tarar: alıcı yarıdaki ilk sekme ve
        // planlanan temasın çevresinde Erisim'in iki halkasıyla aynı koşullardan erişim/tam orta aralıkları. Oyun durumu değişmez.
        void GostergeKur(int rt, int enI, Sporcu al)
        {
            planNo++;
            inisVar = false; int sek0 = kural.sek;
            for (int i = 0; i < pN; i++) if (psek[i] > sek0) { if (Kort.TarafOf(py[i]) == rt) { inisVar = true; inisX = px[i]; inisY = py[i]; inisT = pBas + (i + 1) * TDT; } break; }
            float r1 = al.insan ? ERISIM_IC[(int)ayar.yardim] : 1.2f, r2 = al.insan ? ERISIM_DIS[(int)ayar.yardim] : 1.8f;
            int ti0 = -1, ti1 = -1, ei0 = -1, ei1 = -1;
            if (enI >= 0 && enI < pN)
            {
                if (ErisimOrnek(enI, rt, al, r1, r2, true)) { ti0 = ti1 = enI; while (ti0 > 0 && ErisimOrnek(ti0 - 1, rt, al, r1, r2, true)) ti0--; while (ti1 < pN - 1 && ErisimOrnek(ti1 + 1, rt, al, r1, r2, true)) ti1++; }
                if (ErisimOrnek(enI, rt, al, r1, r2, false)) { ei0 = ei1 = enI; while (ei0 > 0 && ErisimOrnek(ei0 - 1, rt, al, r1, r2, false)) ei0--; while (ei1 < pN - 1 && ErisimOrnek(ei1 + 1, rt, al, r1, r2, false)) ei1++; }
            }
            planTamVar = ti0 >= 0;
            planTamBas = planTamVar ? pBas + (ti0 + 1) * TDT : planT; planTamSon = planTamVar ? pBas + (ti1 + 1) * TDT : planT;
            planErisBas = ei0 >= 0 ? pBas + (ei0 + 1) * TDT : planTamBas; planErisSon = ei0 >= 0 ? pBas + (ei1 + 1) * TDT : planTamSon;
        }
        // Erisim'in koşulları tahmin örneğinde (sporcu durma noktasında varsayılır). tam: yalnız iç halka (uzanmasız).
        bool ErisimOrnek(int i, int rt, Sporcu a, float r1, float r2, bool tam)
        {
            if (Kort.TarafOf(py[i]) != rt || pz[i] < .15f || pz[i] > 2.9f) return false;
            if (kural.servis && psek[i] == 0) return false;
            float d = Hyp(px[i] - a.tx, py[i] - a.ty);
            return d <= r1 || (!tam && d <= r2 && pz[i] < 1.4f);
        }

        // ---- Öğretici besleme (2026-12-11, tur-1 fikir 12: uygulamalı öğretici, ilk 10 saniyede "vay") ----
        // Yalnız ayar.ogretici açıkken. Oyuncu (ox, oy) noktasına, besleyen rakip (s[2]) topun yanına konur; top (bx, by, bz)'den
        // verilen türde, oyuncunun yarısındaki (tx, ty) zemin hedefine atılır. Uydurma yol yok: atış normal vuruşun tek çıkışından
        // (Vur → Atis.Coz) sapmasız geçer, sonra gerçek fizik ve gerçek plan/pencere/gösterge. Kural sıradan ralli vuruşu sayar
        // (servis değil: vole ve baş üstü serbest). Dönen false: öğretici kapalı ya da hakem atışı reddetti (olmamalı).
        public bool Besle(float ox, float oy, float bx, float by, float bz, Vurus tur, float tx, float ty, float guc)
        {
            if (!ayar.ogretici || by <= 0 || ty >= 0) return false;
            tamponVar = false; alan = -1;
            var o = s[0]; o.x = o.tx = ox; o.y = o.ty = oy; o.vx = o.vy = 0; o.hazirT = -1; o.hazir = Vurus.Yok;
            var b = s[2]; b.x = b.tx = Clamp(bx + .35f, -4.6f, 4.6f); b.y = b.ty = by; b.vx = b.vy = 0;   // top besleyenin sağında (taraf 1'in sağı −x)
            filede[0] = Math.Abs(oy) < FILE_ONU; filede[1] = by < FILE_ONU;
            faz = Faz.Ralli; araT = 0; ralliVurus = 0;
            top.Koy(bx, by, bz);
            kural.ServisBasla(0, true); kural.servis = false;   // son vuran "oyuncunun çifti": rakibin vuruşu sıradan ralli vuruşu
            Vur(b, tur, tx, ty, guc, 0, Isabet.Iyi, float.NaN, 0);
            return faz == Faz.Ralli && kural.canli;
        }

        // ---- Yapay zekâ ----
        void YzServis(Sporcu a)
        {
            bool sag = skor.ServisSagdan; float xs = (a.taraf == 0 ? !sag : sag) ? 1f : -1f;   // hedef kutunun x işareti
            // Hedef: kutunun cam tarafı ya da T; ikinci serviste kutunun ortası ve daha yavaş.
            float tx = xs * (servisHak == 2 ? (R01() < .6f ? 3.9f : 1.0f) : 2.5f), ty = -YSign(a.taraf) * (servisHak == 2 ? 5.9f : 5.0f);
            ServisBirak(tx, ty, servisHak == 2 ? 1f : .85f, .25f + (1 - a.beceri) * .5f);   // vuruş sekmeden sonra (ServisDususAdim)
        }

        void YzVurusDene(Sporcu a, bool refleks = false)
        {
            bool uz; if (!Erisim(a, out uz)) return;
            if (refleks) { YzRefleks(a, uz); return; }
            // Planlanan ana gelindiyse ya da top erişimden çıkmak üzereyse vur.
            // "Çıkmak üzere": erişim halkasının kenarına (.1 m) gelmiş ve uzaklaşıyor (2026-12-12, B2). Eskiden sabit 1,0 m idi; duruş
            // klipten gelip 1,05 m'ye çıkınca top plandan 0,2–1,7 sn önce, gövdenin yanından geçerken (temas noktası gövdenin
            // ARKASINDA) vuruluyordu (core_test dinamik raket–top kuyruğu). Halka Erisim ile aynı: z < 1,4'te uzanma halkası.
            float d = Hyp(top.x - a.x, top.y - a.y), yaklasma = (top.x - a.x) * top.vx + (top.y - a.y) * top.vy;
            float kenar = (top.z < 1.4f ? 1.8f : 1.2f) - .1f;
            // Plan uzaktaysa (top camdan dönünce ya da inişte alınacak) geçen topa uzanılmaz: eskiden plan 1–1,7 sn sonrayken top
            // gövdenin yanından geçerken vuruluyordu (temas gövdenin arkasında, raket–top 1,5–2,5 m). Kenar kuralı yalnız plana
            // .25 sn kala ya da plan yetişmiyorken (son çare) geçerli.
            bool kenarda = yaklasma > 0 && d > kenar && (!planYetisir || planT - saat < .25f);
            if (saat < planT - .012f && !kenarda) return;
            // Zayıf top (2026-12-10 denge): oyuncunun kötü zamanlanmış ya da taktikçe kolay topu YZ'ye zaman verir; hata payı ve
            // ıska düşer, beceriyle orantılı olasılıkla hücum vuruşu seçilir (yüksek topa smaç/víbora, file önünde sert vole).
            float zy = topZayif; bool saldir = zy > 0 && R01() < zy * (.35f + a.beceri * .6f);
            Vurus tur; float tx, ty; YzSec(a, saldir, out tur, out tx, out ty);
            // Hata: beceri, gelen topun hızı ve uzanma. Zayıf oyuncu ara sıra topu ıskalar gibi kötü vurur.
            // Baskı: son anda yetişilen top bazen hiç alınamaz (raket geç kalır); alınırsa da kontrol düşer. Padelde sayıyı
            // çoğu kez bu "zorlanmış hata" getirir: ayağa vole, cama yapışan top, üstünden aşan lob.
            float zor = HizZor() + (uz ? .45f : 0) + planBaski * .8f + (kural.sek == 0 && top.z < .7f ? .5f : 0) + (kural.duvarSonrasi ? .2f : 0);
            zor = Math.Max(0, zor - zy * .5f);
            if (R01() < (Clamp((planBaski - .5f - BASKI_ESIK) * 1.5f, 0, .75f) + (1 - a.beceri) * .04f) * (1 - zy)) { iskaI = alan; alan = -1; return; }
            float sapma = .2f + (1 - a.beceri) * (.6f + zor) + zor * .2f + TurRiski(a, tur);
            if (R01() < (1 - a.beceri) * (.08f + zor * .2f)) sapma += 1.4f;
            Vur(a, tur, tx, ty, saldir ? 1.1f : 1f, sapma, Isabet.Iyi);
        }

        // Güçlü vuruşun bedeli (2026-12-13, ML ölçümü e8): eğitilen model (e7) kararlarının %66'sında sert vuruş seçti ve kural
        // YZ'sine karşı sayıların %78'ini aldı; YZ'de tür hata payını değiştirmiyordu, güç bedavaydı. Kural YZ'sine de uygulamak
        // denendi (botmac tam): her sert/smaç/víboraya .35/.15/.1 acemi kilidini kırdı (10,6 < 11), yalnız diz altı sert vuruşa .5
        // de kırdı (10,7). Kural YZ'si sert vuruşu zaten durumdan seçtiği için bedel yalnız dış beynin seçimine uygulanır; oyunun
        // ve kural YZ'sinin davranışı değişmez. Dipten (fileye > 6 m) daha yüksek: cam sert topu geri getirir.
        public static float RISK_SERT = .35f, RISK_SMAC = .15f, RISK_VIBORA = .1f;
        bool beyinSecti;
        float TurRiski(Sporcu a, Vurus t)
        {
            if (!beyinSecti) return 0;
            float r = t == Vurus.Sert ? RISK_SERT : t == Vurus.Remate ? RISK_SMAC : t == Vurus.Vibora ? RISK_VIBORA : 0;
            return r * (1.3f - a.beceri) * (Math.Abs(top.y) > FILE_ONU ? 1.3f : .8f);
        }

        // Gövdeye gelen top (2026-12-12, GovdeDenetle): erişimdeki YZ raketini topun önüne koyar (refleks vole/blok). Plan bu sporcunun
        // olmayabilir (ortağın topu, ani sert vuruş); zamanlama yok, son an. Iska (1 − beceri) · REFLEKS_ISKA: .6 beceride %20, o zaman
        // top gövdeye değer. Hata payı uzanmalı ve son anda yetişilen topunki kadar (zor + .45 + .8).
        public const float REFLEKS_ISKA = .5f;
        public int RefleksN { get; private set; }   // tanı (core_test botmac): gövdeye gelen topa refleks vuruşu
        void YzRefleks(Sporcu a, bool uz)
        {
            if (R01() < (1 - a.beceri) * REFLEKS_ISKA) return; RefleksN++;
            Vurus tur; float tx, ty; YzSec(a, false, out tur, out tx, out ty);
            float zor = HizZor() + .45f + .8f + (kural.sek == 0 && top.z < .7f ? .5f : 0);
            Vur(a, tur, tx, ty, 1f, .2f + (1 - a.beceri) * (.6f + zor) + zor * .2f + TurRiski(a, tur), Isabet.Iyi);
        }

        // Dış YZ beyni (2026-12-13, yasin "ml-agents ekleyelim"; rapor /mnt/project-files/padel/arge/ml-agents.md): YZ vuruş
        // kararını (tür + hedef) dışarıdan alır. Eğitim hattı (Egitim/, PADEL_ML) ML-Agents ajanını buraya bağlar; ileride
        // eğitilmiş model oyunda da aynı kancadan oynar. Konumlanma, zamanlama, hata payı ve vuruş çözücüsü kuraldan kalır (beyin
        // hile yapamaz). null ya da false dönerse kural YZ'si seçer: oyun ve testler eski davranışta birebir.
        public interface IBeyin { bool Sec(Mac m, int sporcu, bool saldir, out Vurus tur, out float tx, out float ty); }
        public IBeyin beyin;

        // Topun o anki yerinde hangi tür vurulabilir (2026-12-13): oyuncunun kaydırma tablosundaki bölgelerle aynı (KaydirmaPlani).
        // Baş üstü (z > 1,9): bandeja, víbora, smaç, dejada, camdan bajada. File önü (sekmemiş, fileye < 6 m): blok, vole, dejada.
        // Dip: drive, sert, chiquita, lob, camdan bajada (z > 1,5). Neden: ilk ML eğitimi (e4) dış beynin alçak topa da smaç/víbora
        // seçebildiğini buldu (kararların %81'i, kural YZ'sine karşı sayıların %86'sı, ralli 4 vuruş). Kural YZ'si zaten bu bölgelerde
        // seçiyordu; beyin geçersiz tür seçerse kural YZ'si seçer (YzSec), eğitimde ajan bu maskeyle yalnız geçerli türü görür.
        public bool BolgedeGecerli(Vurus t)
        {
            float z = top.z, yf = Math.Abs(top.y); bool vole = kural.sek == 0, cam = kural.duvarSonrasi;
            bool ust = z > BAS_USTU_Z, on = !ust && vole && yf < FILE_ONU;
            switch (t)
            {
                case Vurus.Bandeja: case Vurus.Vibora: case Vurus.Remate: return ust;
                case Vurus.Dejada: return ust || on;
                case Vurus.Volea: case Vurus.Blok: return on;
                case Vurus.Drive: case Vurus.Sert: case Vurus.Chiquita: case Vurus.Globo: return !ust && !on;
                case Vurus.Bajada: return cam && z > 1.5f;
                default: return false;
            }
        }

        // Savunmada (rakip filede) lob/chiquita payı (2026-12-20, tur-4g; önce .62/.20). Lob sonraki vuruşa 2,8 sn bırakır (ortalama
        // 1,44 sn) ve vuruşların %28'iydi: tempo 0,67–0,68 vuruş/sn, güçlü YZ sayısı 17,1 sn (K20 0,80 ve 13,5–14,8). .54/.24'te güçlü YZ
        // lobu sayıların %88 → %86'sında, bandeja %55 → %52, sayı 17,1 → 16,4 sn, tempo .68 → .71; smaç %30 → %29. .48/.27 daha da
        // yaklaştırır ama smacı %25'e düşürür. Tarama tur-4-olcum.md (static: core_test LOB_FILE/CHIQ_FILE ortam değişkeniyle tarar).
        public static float LOB_FILE = .54f, CHIQ_FILE = .24f;
        // Bajada seçimi (tur-4f, yukarıdaki planlayıcı notu): cam sonrası omuz üstü topta olasılık BAJADA_P (.3) + beceri × .3 (önce sabit .3). BAJADA_M .65: sayıların ~%15’inde bajada (K20 %14–17); tarama tur-4-olcum.md.
        public const float BAJADA_P = .3f, BAJADA_M = .65f; public const float BAJADA_ALT = 1.6f;
        // Usta YZ lobu alçak ve hızlı atar (tur 5h, tempo): beceri LOB_B0 altında tablo açısı aynen (oyuncu .6, alt basamaklar ve acemi
        // rallisi değişmez), LOB_B1 ve üstünde LOB_USTA. Alçalan lob cam çıkışını da alçalttığı için ustada bajada eşiği BAJADA_M_USTA
        // kadar kolaylaşır; yoksa bajada %17 → %5'e düşüyordu. Tarama tur-4-olcum.md (static: core_test LOB_USTA/BAJADA_USTA ile tarar).
        public static float LOB_USTA = .93f, BAJADA_M_USTA = .05f;
        public const float LOB_B0 = .6f, LOB_B1 = .8f;
        static float Ustalik(Sporcu a) { return Clamp((a.beceri - LOB_B0) / (LOB_B1 - LOB_B0), 0, 1); }
        static float LobAcisi(Sporcu a) { float n = Atis.Tanim(Vurus.Globo).aci; return n + (LOB_USTA - n) * Ustalik(a); }
        void YzSec(Sporcu a, bool saldir, out Vurus tur, out float tx, out float ty)
        {
            beyinSecti = false;
            if (beyin != null) { int i = 0; while (i < 3 && s[i] != a) i++; if (beyin.Sec(this, i, saldir, out tur, out tx, out ty) && BolgedeGecerli(tur)) { beyinSecti = true; return; } }
            int rt = 1 - a.taraf; bool rakipFilede = filede[rt]; float ys = -YSign(a.taraf);   // hedef yarının y işareti
            float yf = Math.Abs(top.y), z = top.z, r = R01(); bool vole = kural.sek == 0;
            // Hedef x: rakiplerin arası (orta) ya da köşe; biraz da kişiye (ayağına).
            float kose = (R01() < .5f ? -1 : 1) * 3.6f, orta = (R01() - .5f) * 1.2f;
            if (saldir)
            {   // Hazır top: yüksekse smaç (fileye yakın) ya da víbora, file önünde sert vole ayağa/köşeye, dipte sert geçiş.
                if (z > 1.9f && yf < 7.5f) { if (z > 2.05f && yf < 6f) { tur = Vurus.Remate; tx = orta * 2; ty = ys * 5.2f; } else { tur = Vurus.Vibora; tx = kose; ty = ys * 7.6f; } }
                else if (vole && yf < 6.5f) { tur = Vurus.Volea; tx = kose; ty = ys * (rakipFilede ? 3.4f : 7.8f); }
                else if (z > 1f) { tur = Vurus.Sert; tx = r < .5f ? orta : kose; ty = ys * 7.8f; }
                else { tur = rakipFilede ? Vurus.Chiquita : Vurus.Drive; tx = rakipFilede ? orta : kose; ty = ys * (rakipFilede ? 3f : 7.6f); }
                return;
            }
            if (z > 1.9f && yf < 7f)
            {   // Baş üstü: yüksek ve file yakınında smaç, değilse bandeja/víbora ile fileyi koru.
                if (z > 2.15f && yf < 4.2f && r < .35f + a.beceri * .3f) { tur = Vurus.Remate; tx = orta * 2; ty = ys * 5.2f; }
                else if (r < .3f) { tur = Vurus.Vibora; tx = kose; ty = ys * 7.6f; }
                else { tur = Vurus.Bandeja; tx = kose * .9f; ty = ys * 8.2f; }
            }
            else if (vole && yf < 6f)
            {
                if (r < .12f && !rakipFilede) { tur = Vurus.Dejada; tx = kose * .7f; ty = ys * 1.6f; }
                else { tur = Vurus.Volea; tx = r < .5f ? kose : orta; ty = ys * (rakipFilede ? 3.2f : 7.4f); }
            }
            else if (kural.duvarSonrasi && z > BAJADA_ALT && r < BAJADA_P + a.beceri * .3f) { tur = Vurus.Bajada; tx = orta * 2; ty = ys * 7f; }
            else if (rakipFilede)
            {   // Savunmadan çıkış: lob ile fileyi geri al, chiquita ile ayağa oynat, arada sert geçiş dene.
                // Pay (2026-12-12, tur-2 B7): chiquita alçak sekince gerçek silah oldu (diz altı vole); lob %50 → %62, chiquita
                // %32 → %20. Ölçüm (BotMac tam): eşit YZ 8,8 → 9,3 vuruş/sayı, dokunuş Yardımlı 10,7 → 11,1 (kilit ≥ 11). Padelde de
                // fileye karşı ana savunma vuruşu lobdur.
                if (r < LOB_FILE) { tur = Vurus.Globo; tx = kose * .85f; ty = ys * 8.3f; }
                else if (r < LOB_FILE + CHIQ_FILE) { tur = Vurus.Chiquita; tx = orta; ty = ys * 3.0f; }
                else { tur = Vurus.Sert; tx = r < .91f ? orta : kose; ty = ys * 7.6f; }
            }
            else
            {
                if (r < .7f) { tur = Vurus.Drive; tx = kose; ty = ys * 7.6f; }
                else if (r < .9f) { tur = Vurus.Globo; tx = kose * .85f; ty = ys * 8.3f; }
                else { tur = Vurus.Sert; tx = orta; ty = ys * 7.8f; }
            }
        }

        // ---- Oyuncu girdisi ----
        // Kaydırma → vuruş (2026-12-10, yasin TestFlight sonrası: "tek parmakla rahat kontrol; kesme, backhand, drop, slice, smash
        // vuruşları ayırt edebilmeliyiz"). Koşu otomatik, oyuncu yalnız kaydırır. Tür iki şeyden çıkar, başka hiçbir şeyden değil:
        //   1) jest sınıfı (JestOku): dokunuş · aşağı · kavis · hızlı · orta · yavaş — öncelik bu sırayla;
        //   2) bölge: baş üstü (top > 1,9 m) · file önü (sekmemiş top, fileye < 6 m) · dip (geri kalan her şey; cam sonrası dahil).
        // Eskiden aynı jest bağlama göre değişiyordu (dipte yavaş = lob ama rakip filedeyse orta hız chiquita, baş üstünde yavaş =
        // drop, file önünde aşağı = blok, dokunuş = vole): oyuncu ne çıkacağını bilemiyordu. Forehand/backhand seçim değildir,
        // topun gövdenin hangi yanına geldiği belirler (Vur → ters). Yatay bileşen topun gideceği yanı seçer.
        //            | Dokunuş        | Hızlı yukarı      | Orta yukarı | Yavaş yukarı   | Aşağı     | Kavis
        //   file önü | Blok (güvenli) | Volea sert, kısa  | Volea       | Volea derin    | Dejada    | Volea kesik
        //   dip      | güvenli dönüş¹ | Sert (camdan Bajada²) | Drive   | Globo          | Chiquita  | Drive kesik (slice)
        //   baş üstü | Bandeja        | Remate (camdan Bajada) | Bandeja | Bandeja     | Dejada    | Víbora
        //   ¹ rakip filedeyse Globo, değilse Drive; ortaya, derine, dar sapmayla. ² cam sonrası ve top > 1,5 m.
        // Eşikler Birdie'den (Match.ShotPlan): hızlı > 1,7 px/ms (smaç/drive), yavaş < 0,75 px/ms (drop/clear ayrımı).
        public const float KAYDIR_HIZLI = 1.7f, KAYDIR_YAVAS = .75f;
        // Aşağı: dikey bileşen yatayın en az 0,6'sı (yataydan ≥ 31° aşağı). Neredeyse yatay kaydırma "aşağı" sayılmaz; yan seçen
        // ileri vuruş olur (eskiden dy > 0 yetiyordu, hafif aşağı kayan yan kaydırma drop/blok çıkarıyordu).
        public const float ASAGI_ORAN = .6f;
        public const float ORTA_GUC_ALT = .92f, ORTA_GUC_UST = 1.04f;
        public const float BAS_USTU_Z = 1.9f, FILE_ONU = 6f;
        public const float POR_TRES_FILE = 3.2f, POR_TRES_Z = 2.3f, POR_TRES_HIZ = 2.3f, POR_TRES_DERIN = 1.6f;   // B4, aşağıdaki karar
        // İsabet halkaları (dist / R): tam orta yarıçapın içi; Pro'da dar (Birdie'de tam orta .4·tatli, Usta tarzlarda daralır).
        public const float TAM_ORTA = .4f, TAM_ORTA_PRO = .3f;
        // Kademe başına yön düzeltmesi: hedefin enine sınırı (yarı en 5 m), en derin hedef ve sapma çarpanı (Yardımlı, Yarı, Pro).
        // Yardımlı geniş düzeltir: uç kaydırma bile yan cama/tele yakın düşmez, derin top arka cama doğrudan gitmez.
        public static readonly float[] YON_SINIR = { 3.3f, 3.9f, 4.5f }, DERIN_SINIR = { 8.6f, 9.0f, 9.4f }, SAPMA_K = { .75f, .9f, 1f };

        // B5 (2026-12-12): hız → derinlik aralığı (yarım genişlik, m) ve kademe çarpanı (Yardımlı, Yarı, Pro); bant sınırları.
        public const float DERIN_YAY = .7f, DERIN_YAY_KISA = .4f, YAVAS_ALT = .3f, HIZLI_UST = 2.8f;
        public static readonly float[] DERIN_YAY_K = { .5f, .8f, 1f };
        // Jest bandının içinde hızın yeri (0 yavaş kenar … 1 hızlı kenar).
        public static float HizBandi(Jest j, float sp)
        {
            return j == Jest.Yavas ? Clamp((sp - YAVAS_ALT) / (KAYDIR_YAVAS - YAVAS_ALT), 0, 1)
                 : j == Jest.Hizli ? Clamp((sp - KAYDIR_HIZLI) / (HIZLI_UST - KAYDIR_HIZLI), 0, 1)
                 : Clamp((sp - KAYDIR_YAVAS) / (KAYDIR_HIZLI - KAYDIR_YAVAS), 0, 1);
        }

        public static Jest JestOku(Kaydirma sw)
        {
            if (sw.tap) return Jest.Dokunus;
            if (sw.dy > 0 && sw.dy >= Math.Abs(sw.dx) * ASAGI_ORAN) return Jest.Asagi;
            if (sw.curved) return Jest.Kavis;   // kavis hızdan önce: yay çizmek bilinçli bir harekettir, hızlı düz fiske yay sayılmaz (görünüm eşiği 46°)
            return sw.speed > KAYDIR_HIZLI ? Jest.Hizli : sw.speed < KAYDIR_YAVAS ? Jest.Yavas : Jest.Orta;
        }

        // Kaydırma tablosu tek kaynak (2026-12-13, yasin: "tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde yapabilmek ve
        // bunu tutarlı şekilde yapmak, muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"). Yukarıdaki tablo eskiden yalnız
        // KaydirmaPlani'nin switch'indeydi; oyuncuya gösterilen vuruş rehberi (Game/UI/MenuRehber) elle yazılsa tablo değişince
        // yalan söylerdi. Şimdi tür ve kesik bayrağı yalnız buradan: plan da rehber de bunu çağırır, core_test (KaydirmaTest.Tablo)
        // bu fonksiyonu gerçek vuruşla aynı beklenen tabloya karşı sınar. camYuksek: cam sonrası ve top > 1,5 m (bajada koşulu).
        public enum VurusBolge { FileOnu, Dip, BasUstu }
        public static Vurus TabloTuru(Jest j, VurusBolge b, bool camYuksek, bool rakipFilede, out bool kesik)
        {
            kesik = false; bool ust = b == VurusBolge.BasUstu, on = b == VurusBolge.FileOnu;
            switch (j)
            {
                case Jest.Dokunus: return ust ? Vurus.Bandeja : on ? Vurus.Blok : rakipFilede ? Vurus.Globo : Vurus.Drive;
                case Jest.Asagi: return ust || on ? Vurus.Dejada : Vurus.Chiquita;
                case Jest.Kavis: if (ust) return Vurus.Vibora; kesik = true; return on ? Vurus.Volea : Vurus.Drive;
                case Jest.Hizli: return ust ? (camYuksek ? Vurus.Bajada : Vurus.Remate) : on ? Vurus.Volea : (camYuksek ? Vurus.Bajada : Vurus.Sert);
                case Jest.Yavas: return ust ? Vurus.Bandeja : on ? Vurus.Volea : Vurus.Globo;
                default: return ust ? Vurus.Bandeja : on ? Vurus.Volea : Vurus.Drive;
            }
        }

        // Kaydırmadan plan (tür, hedef, güç). Canlı önizleme ve gerçek vuruş aynı fonksiyonu kullanır.
        public AtisPlani KaydirmaPlani(Kaydirma sw)
        {
            float z = top.z, yf = Math.Abs(top.y), sp = sw.speed; bool vole = kural.sek == 0, cam = kural.duvarSonrasi, rakipFilede = filede[1];
            var p = new AtisPlani { jest = JestOku(sw), guc = 1 };
            bool ust = z > BAS_USTU_Z, on = !ust && vole && yf < FILE_ONU;
            float hizliGuc = Clamp(1f + (sp - KAYDIR_HIZLI) * .2f, 1f, 1.15f);   // hızlı kaydırmanın gücü (eski .85 tabanı kalktı: hızlı = hep sert)
            float derin;
            // Tür ve kesik tek kaynaktan (TabloTuru; vuruş rehberi aynı fonksiyondan çizilir). Burada yalnız güç ve güvenli bayrağı.
            bool kes; p.tur = TabloTuru(p.jest, ust ? VurusBolge.BasUstu : on ? VurusBolge.FileOnu : VurusBolge.Dip, cam && z > 1.5f, rakipFilede, out kes); p.kesik = kes;
            switch (p.jest)
            {
                case Jest.Dokunus: p.guvenli = true; break;
                case Jest.Asagi: break;
                case Jest.Kavis: if (!ust) p.guc = on ? .95f : .9f; break;
                case Jest.Hizli: p.guc = on ? hizliGuc * 1.1f : hizliGuc; break;
                case Jest.Yavas: if (on) p.guc = .7f; break;   // derin vole: yavaş ve yay çizerek arkaya (≈12 m/s), rakibi geri iter
                default:
                    // Orta bandın içinde de kaydırma hızı topun hızını sürekli ayarlar (2026-12-10, yasin "vuruş hızına göre
                    // aksiyonlar"; Birdie clear'inin derinliği gibi): .75 px/ms → ×.92, 1,7 px/ms → ×1,04. Bant sınırında tür değişir.
                    p.guc = ORTA_GUC_ALT + (ORTA_GUC_UST - ORTA_GUC_ALT) * Clamp((sp - KAYDIR_YAVAS) / (KAYDIR_HIZLI - KAYDIR_YAVAS), 0, 1);
                    break;
            }
            // Derinlik: tablonun varsayılanı; file önü voleleri jeste göre. Sert vole de derine (8,4 m) nişan alır: çözücü fileyi geçen
            // en alçak açıyı arar, kısa hedefte sert topu yavaşlatıyordu (ölçüm: 20 m/s istenen vole 6,6 m'de 15,6 m/s çıktı). Sekip
            // arka cama giden sert vole padelde zaten geçerli ve rakibe zor top. Yavaş vole yay çizip 8,8 m'ye; kesik vole ortaya.
            derin = Atis.Tanim(p.tur).derin;
            // Por tres (2026-12-12, tur-2 B4; padelin imza anı, ölçümde 16 smaç taramasının 0'ı, 8 maçta x3 0–1): file önünde (fileye
            // < POR_TRES_FILE) yüksek topa (z > POR_TRES_Z) hızlı smaç, kaydırma hızıyla sürekli kısalan ve dikleşen hedefe gider
            // (5,2 m → POR_TRES_DERIN). Yol uydurulmaz: çözücü aynı hızla (33 m/s × güç) fileyi geçen en alçak açıyı arar, kısa hedefte
            // açı diktir; top yere dik çarpar (hıza bağlı sekme, Top.EHiz) ve sekip 4 m'lik arka duvarı aşabilir ya da camdan döner.
            // Aşıp aşmadığı fiziğe kalır: temasın fileye uzaklığı ve yüksekliği, isabet sapması (tam orta dar). Tarama (core_test dinamik
            // x3 taraması): 2,8 m'den vurulan smaç hedef ≤ 2 m ve temas fileye ≤ 2,5 m iken çıkıyor, 3 m ve ötesi camda kalıyor.
            // Ayar (dinamik [1b], 107 file önü smaç): HIZ 2,7 / DERİN 1,9 → %2,8; 2,2 / 1,4 → %27; seçilen 2,3 / 1,6 → %20,6 (5'te bir).
            // YZ bu yolu kullanmaz (hedefi sabit 5,2 m): x3 oyuncunun öğrenilen ödülüdür, YZ'de nadir.
            if (p.tur == Vurus.Remate && yf < POR_TRES_FILE && z > POR_TRES_Z && p.jest == Jest.Hizli)
            {
                float u = Clamp((sp - KAYDIR_HIZLI) / (POR_TRES_HIZ - KAYDIR_HIZLI), 0, 1);
                derin += (POR_TRES_DERIN - derin) * u; p.dik = u > 0;
            }
            if (p.tur == Vurus.Volea) derin = p.jest == Jest.Hizli ? 8.4f : p.jest == Jest.Yavas ? 8.8f : p.jest == Jest.Kavis ? 6.9f : 7.4f;
            else if (p.kesik) derin = 7.2f;
            // Hız → derinlik (2026-12-12, tur-2 B5; ölçümde aynı jest bandındaki her hız aynı yere düşüyordu, yalnız güç ±%6 oynuyordu):
            // jest bandı türü seçer, bandın içindeki hız aynı türün derinliğini sürekli ayarlar: yavaş kenar kısa, hızlı kenar derin
            // (ve hızlı uçta güç zaten artar). Bant ortası tablonun derinliği, böylece ortalama vuruş ve denge yerinde kalır. Aralık
            // türe göre (DERIN_YAY: kısa vuruşta ±0,4 m, uzunda ±0,7 m) ve kademeye göre (DERIN_YAY_K: Yardımlı dar, hızı ayarlayamayan
            // acemi yine güvenli derinlikte); üst uç zaten DERIN_SINIR'la kırpılır. Dokunuş/kavis (hız ölçüsü değil), kesik ve
            // por tres (kendi hız eğrisi) dışarıda.
            if (!p.guvenli && !p.kesik && !p.dik && p.jest != Jest.Kavis && p.jest != Jest.Dokunus)
            {
                float u = HizBandi(p.jest, sp);
                bool kisaTur = Atis.Tanim(p.tur).derin < 4f;
                float yay = (kisaTur ? DERIN_YAY_KISA : DERIN_YAY) * DERIN_YAY_K[(int)ayar.yardim];
                derin = Math.Max(derin + (u - .5f) * 2 * yay, 1.2f);
            }
            // Uzaktan drop/blok (2026-12-10 ölçüm: cam sonrası 8 m'den baş üstü drop 7,5 m/s ile fileyi hiç geçmiyordu, %0): tablo hızı
            // file önü içindir; fileden 3,5 m'nin ötesinde her metre için %12 hız eklenir. Top yine kısa ve kesik düşer.
            if ((p.tur == Vurus.Dejada || p.tur == Vurus.Blok) && yf > 3.5f) p.guc *= 1 + (yf - 3.5f) * .12f;
            p.ty = derin;
            if (p.guvenli) p.tx = Clamp(top.x * .4f, -1.4f, 1.4f);   // güvenli: ortaya (iki rakibin arası, çizgiden uzak)
            else
            {   // Yön = parmağın yönü: top vuruş noktasından o doğrultuda gider (Birdie 2026-11-22 "yön tutarlılığı").
                float r = Clamp(sw.dx / Math.Max(50, Math.Abs(sw.dy)), -1.3f, 1.3f);
                p.tx = top.x + r * (p.ty - top.y) * .75f;
            }
            return p;
        }
        public Vurus KaydirmaTuru(Kaydirma sw) { return KaydirmaPlani(sw).tur; }

        // İsabet (Birdie SwipeShot): dokunuşun topun ekrandaki merkezine uzaklığı / R. Pencere ağır çekimdeyken top akar; topa
        // denk getirmek zamanlamadır. Sürekli kalite (0..1) görünüm için; kademe sınırları Isabet ile aynı.
        public Isabet IsabetOku(Kaydirma sw, bool uzanma, out float kalite)
        {
            if (sw.tap) { kalite = .5f; return Isabet.Iyi; }   // dokunuş hep "iyi": güvenli vuruşun bedeli tam ortayı kaçırmak
            float cq = sw.R > 0 ? sw.dist / sw.R : 0, ic = ayar.yardim == Yardim.Pro ? TAM_ORTA_PRO : TAM_ORTA;
            Isabet q = cq < ic ? Isabet.TamOrta : cq <= 1 || ayar.yardim == Yardim.Yardimli ? Isabet.Iyi : Isabet.Kotu;
            kalite = cq < ic ? 1 - .25f * cq / ic : cq <= 1 ? .75f - .35f * (cq - ic) / (1 - ic) : .4f * Clamp(2 - cq, 0, 1);
            if (q == Isabet.Iyi) kalite = Clamp(kalite, .4f, .74f);   // Yardımlı'da halka dışı da "iyi" bandında
            if (uzanma && q == Isabet.TamOrta) { q = Isabet.Iyi; kalite = .74f; }
            return q;
        }

        // İsabetin etkisi (2026-12-10; yasin "tam orta daha hızlı ve isabetli, kötü daha zayıf; haksız ıska olmasın"):
        //   TamOrta: güç ×1,08, derin vuruş +0,3 m (sınır içinde)
        //   Iyi:     güç ×1
        //   Kotu:    güç ×0,82 (kısa vuruşta değil); derin vuruş 1,4 m kısa düşer (rakibe hazır top), kısa vuruş (drop/blok/
        //            chiquita) 1 m uzun "kalkar"; fileyi 0,5 m fazla payla geçer (yüksek, yavaş top). Yükseklik hatası küçük (dikeyK .35): kötü
        //            vuruşun cezası zayıf top, rastgele file değil.
        // Eskiden Kotu sapma 1,1 + yükseklik hatası .8·sapma idi: aynı kaydırma bazen içeri, bazen fileye gidiyordu.
        // Denge (2026-12-10, BotMac: rastgele kaydıran bot .5 YZ'yi %96–100, yalnız dokunan bot %100 yeniyordu): oyuncunun sapması
        // sabitti (Iyi .35·.75 = .26 m) ve topun zorluğundan bağımsızdı; .85 becerili YZ'nin sapması bile ≈ .5 m. Her kaydırma
        // ustanın vuruşuydu, hiç zorlanmış hata yoktu. Şimdi sapma YZ ile aynı "zor" ölçüsünden büyür (gelen hız, uzanma, son
        // anda yetişme, diz altı vole, cam sonrası) ve kademe tabanları YZ beceri ölçeğine oturur: TamOrta ≈ .9, Iyi ≈ .5,
        // Kotu ≈ .2 becerili YZ. Iyi zamanlama sıradan oyuncunun vuruşudur; ustalık tam ortadan gelir.
        public const float TO_GUC = 1.08f, KOTU_GUC = .82f, KOTU_KISA = 1.4f, KOTU_UZUN = 1f, UZANMA_SAPMA = .35f, KOTU_PAY = .5f;
        public static readonly float[] SAPMA_TABAN = { .14f, .45f, .7f }, SAPMA_ZOR = { .3f, .75f, 1f };   // TamOrta, Iyi, Kotu
        // Uyumsuz jest (2026-12-10): duruma uymayan vuruş isteği zamanlamayı bozar gibi sayılır (kalite − uyumsuzluk·KALITE_UYUM).
        // Diz altındaki topa sert vuruş, file altındaki topa sert vole, dipten ya da alçak topa smaç: gerçek padelde hata kaynağı.
        public const float KALITE_UYUM = .5f;
        // Kaçırma (2026-12-10 denge): sapma tek başına hata üretmiyordu (yön/derinlik sınırları payı yutuyor; YZ'de de büyük
        // sapmalı topların çoğu içeri düşüyor, YZ sayıyı asıl ıskayla veriyor). Oyuncunun hatası görünür ve kesindir: olasılık
        // kademe, zorluk ve geç topla büyür; olursa top fileye (HATA_FILE) ya da sekmeden yan cama/tele gider. Uzun hata
        // denenmedi: hızı sabit vuruş arka camın ötesine nişanda en uzun atışa düşüp çoğu kez içeri sekiyordu (ölçüm %60 sızıntı).
        // Tam orta yalnız geç topta (ustalık güvenlidir), iyi az, kötü belirgin. Kademe çarpanı yok: Yardımlı'nın bağışı "kötü yok",
        // geniş erişim, dar sapma ve dokunuşun yarım hatasıdır (Yardımlı'ya ×.6 denendi: rastgele kaydırma %80 kazandı; dokunan
        // acemi ×1'de de uzun ralli oynuyor, ölçüm 13,7 vuruş/sayı).
        public static readonly float[] HATA_TABAN = { 0, .025f, .12f }, HATA_ZOR = { 0, .03f, .1f };
        public const float HATA_FILE = .55f;
        // Son anda yetişilen top (2026-12-10 ölçüm): YZ böyle topları %40'a varan oranda ıskalıyor (raket geç kalır), sayıların
        // üçte biri buradan bitiyordu; oyuncu hiç ıskalamadığı için rakibin kazanan vuruşu yok gibiydi. Oyuncu yine ıskalamaz
        // (yasin: "haksız ıska olmasın"), ama geç topu kurtarmak zamanlama ister: kaçırma olasılığına YZ'nin ıska payı ×
        // (1 − zamanlama kalitesi) × GEC_HATA eklenir. Tam orta geç topu çoğunlukla kurtarır, rastgele kaydırma çoğunlukla kaybeder.
        public const float GEC_HATA = 1.5f;
        // Güç vuruşu (zincir dolunca): biraz hızlı, dar sapma, çizgiye ve derine yakın.
        public const float GUC_HIZ = 1.1f, GUC_SAPMA = .6f, GUC_YON = .5f, GUC_DERIN = .3f;

        // Jestin duruma uyumsuzluğu (0 uygun … 1 tamamen ters). Taktik zayıflık değil (o topZayif), teknik uygunsuzluk.
        float Uyumsuzluk(in AtisPlani p, bool uz, bool guvenli)
        {
            float z = top.z, yf = Math.Abs(top.y), u = 0;
            if (!guvenli) switch (p.tur)
            {
                case Vurus.Sert: u = z < .6f ? .6f : z < .8f ? .3f : 0; if (uz) u += .3f; break;
                case Vurus.Remate: if (z < 2.2f) u += .4f; if (yf > FILE_ONU) u += .5f; break;
                case Vurus.Volea: if (p.jest == Jest.Hizli && z < .9f) u = .5f; break;
            }
            // Son anda yetişilen top (planBaski > .5): YZ bunu bazen hiç alamaz; oyuncu ıskalamaz ama vuruş zorlanır.
            u += Clamp((OyuncuBaski() - .4f - BASKI_ESIK) * 1.5f, 0, .9f);
            return Clamp(u, 0, 1);
        }

        // Gelen topun hızının zorluğu. File önünde vole (sekmemiş, fileye < 6 m) hızın yarısını sayar (2026-12-10): voleci topun
        // hızını kullanır; dipten file önündekine sert düz vuruş padelde düşük yüzdelidir, eskiden en etkili seçimdi.
        float HizZor() { return top.Hiz() * (kural.sek == 0 && Math.Abs(top.y) < FILE_ONU ? .01f : .02f); }

        // Oyuncunun baskısı: plan onunsa planBaski; ortağın planladığı topu kapıyorsa bilinmez, orta değer; plan yoksa 0.
        float OyuncuBaski() { return alan == 0 ? planBaski : alan > 0 ? .4f : 0; }

        // Kaydırma vuruşunun zorluğu: YzVurusDene'deki "zor" ile aynı terimler.
        float OyuncuZor(bool uz)
        {
            return HizZor() + (uz ? .45f : 0) + OyuncuBaski() * .8f + (kural.sek == 0 && top.z < .7f ? .5f : 0) + (kural.duvarSonrasi ? .2f : 0);
        }

        // ---- Erken kaydırma tamponu (2026-12-11, yasin: "swipe hareketlerimin birebir anında gecikme olmadan oyuncunun
        // yapabilmesi ... arcade hava") ----
        // Eskiden top erişimde değilken gelen kaydırma ıskaydı. Görünüm artık kaydırmayı parmak kalkınca değil, eşiği geçtiği
        // anda (~40–60 ms) gönderir; bu, vuruşu parmak hareketinin başına çeker, yani kaydırmalar ortalama daha erken gelir.
        // Birdie U3 (2026-10-31, GameRoot erkenSw): pencere açılmadan yapılan belirgin kaydırma saklanır, pencere ERKEN_MS içinde
        // açılırsa vuruş olur; Kolay 120 ms, Usta 80 ms (yasin cihazda bu hisle "tam içime sinen" dedi). Padelde aynı değerler,
        // Yarı yardımlı arada. Süre GERÇEK zamandır (Guncelle'nin dt'si, pencere çarpanından önce): tolerans insanın tepki
        // dağılımına verilir, top ne kadar yavaşlarsa yavaşlasın aynı kalır.
        // Kurallar:
        //  - Top erişimdeyse kaydırma aynı çağrıda vurur (aynı Tik; değişmedi).
        //  - Değilse ve top oyuncuya geliyorsa saklanır; topun erişime girdiği İLK 240 Hz örnekte (Adim) vurulur. Görünüm bu sürede
        //    vuruş klibinin hazırlığını hemen oynatır (TamponVar/TamponKalan), gövde topa yetişir.
        //  - Erken vuruş en çok Iyi'dir (tam orta yok; Birdie'de de "good"): tampon zamanlamayı bağışlar, ödüllendirmez (İ4:
        //    zamanlama yetenekten önemli). Gösterge "Erken" yazar (sonKaydirmaBolge −1), oyuncu yine öğrenir.
        //  - Top tampon süresi içinde erişime giremeyecekse (tahmin dizisi, YakindaErisilir) kaydırma hemen ıskadır: erken ise
        //    "Erken", top uzaklaşıyorsa "Geç" bekletmeden yazılır. Tamponda süre dolarsa da "Erken" ıskadır (TamponDus).
        //  - Topa başkası (ortak) vurursa sessiz düşer; sayı biterse ıska yazılır.
        // Bot maçlarının oyuncu botu yalnız erişimdeyken kaydırır: tampon BotMac denge bantlarını değiştirmez (core_test ölçer).
        public static readonly float[] TAMPON_SN = { .12f, .10f, .08f };   // Yardımlı, Yarı, Pro (gerçek sn)
        public float TamponSure { get { return TAMPON_SN[(int)ayar.yardim]; } }
        bool tamponVar; Kaydirma tamponSw; float tamponYas; AtisPlani tamponPlan;
        // Temas beklemesi (2026-12-12, yasin TF 8: "Top fiziğinde bir sorun var"): kaydırma top ERİŞİM halkasına (1,2–2,2 m)
        // girdiği ilk anda vuruyordu; tampon ve anında komitle birlikte top rakete 1,5–2 m kala havada yön değiştiriyordu.
        // Artık kaydırma anında kabul edilir (görünüm vuruşu hemen başlatır) ama top, raketin gerçekten yetiştiği uzaklığa
        // (TEMAS_R; uzanmada TEMAS_R_UZ) gelince ya da en yakın noktasını geçip uzaklaşmaya başlayınca yola çıkar.
        // tamponErken: kaydırma top erişime girmeden geldi (en çok Iyi); tamponTemas: erişimde, temas bekleniyor.
        // 2026-12-12 (tur-2 B1 c): "raketin yetiştiği uzaklık" gövdeye 1,0 m (uzanmada 1,3 m) idi; duruş klipten gelince (yan + ileri
        // ~1 m) top gövdenin yanından geçerken, ekrandaki raketin 1 m gerisinde çıkıyordu. Artık ölçü RAKET NOKTASI: gövde + klibin
        // temas ofseti (KlipTemas, duruşla aynı DURUS_AZAMI sınırı; el topun bulunduğu yandan). Top bu noktaya TEMAS_RAKET kadar
        // yaklaşınca ya da en yakın noktasını geçince çıkar; böylece planlanan temas anı (planT, hazırlık klibinin temas karesi)
        // ile topun raketten çıktığı an aynı olur.
        public const float TEMAS_RAKET = .25f, TEMAS_BEKLE_ENCOK = .6f;
        bool tamponTemas, tamponErken;
        public bool TemasBekliyor { get { return tamponVar && tamponTemas; } }
        // Raket noktası (üç boyutlu): yükseklik de klipten (harmanlı ailede topun yüksekliğine kırpılmış, tek klipli baş üstünde
        // 2,2–2,3 m). Yükseklik sayılmazsa yüksekten inen lobda kaydırma "bandeja" iken top rakete yatayda ancak bel hizasında
        // varıyor, vuruş drive'a dönüyordu (core_test tampon, tohum 5301).
        void RaketNoktasi(Sporcu a, Vurus tur, out float rx, out float ry, out float rz)
        {
            float sag = SagX(a.taraf); bool ters = (top.x - a.x) * sag < -.05f;
            float ky, ki; KlipTemas.Nokta(tur, ters, kural.duvarSonrasi, top.z, out rz, out ky, out ki);
            float kl = Hyp(ky, ki), k = kl > DURUS_AZAMI ? DURUS_AZAMI / kl : 1;
            rx = a.x + sag * ky * k; ry = a.y + sag * ki * k;
        }
        bool TemasYakin(Sporcu a, bool uz, Vurus tur)
        {
            // Son şans: top vurulabilir yükseklikten çıkmak üzere (sekmiş top yere iniyor ya da tavanı aşıyor) → beklemeden vur,
            // yoksa temas beklerken ikinci sekme sayıyı kaybettirirdi (core_test tampon, tohum 5309).
            if ((top.vz < 0 && top.z < .32f && kural.sek >= 1) || (top.vz > 0 && top.z > 2.75f)) return true;
            // Son şans 2 (2026-12-13, core_test tampon tohum 5104, file önü duruşu değişince ortaya çıktı): sekip camdan dönen top
            // kendiliğinden fileye doğru gidiyor ve file önündeki oyuncunun raket noktasına varmadan fileyi geçecekse beklenmez.
            // Eskiden beklenirken top karşı yarıya geçiyor, kaydırma düşüyor ve sayı gidiyordu.
            float ys = YSign(a.taraf); if (top.y * ys < .35f && top.vy * ys < 0) return true;
            float rx, ry, rz; RaketNoktasi(a, tur, out rx, out ry, out rz);
            float dx = top.x - rx, dy = top.y - ry, dz = top.z - rz;
            if (dx * dx + dy * dy + dz * dz <= TEMAS_RAKET * TEMAS_RAKET) return true;
            return dx * (top.vx - a.vx) + dy * (top.vy - a.vy) + dz * top.vz >= 0;   // yaklaşmıyor: en yakın nokta burası
        }
        public bool TamponVar { get { return tamponVar; } }
        public float TamponYas { get { return tamponYas; } }
        public AtisPlani TamponPlani { get { return tamponPlan; } }   // görünüm: hazırlık klibi ve gövde yönü (temas anında tür yeniden hesaplanır)
        // Temasa kalan tahmini oyun saniyesi (görünümün hazırlık klibi için): plan oyuncununsa erişimin başına, değilse 0.
        public float TamponKalan
        {
            get
            {
                if (!tamponVar) return 0;
                if (tamponTemas)
                {   // temas beklemesi: topun raket noktasına (TemasYakin ile aynı) varış süresi: TEMAS_RAKET halkasına giriş ya da en yakın
                    // nokta, hangisi önceyse (görünüm temas karesini buna göre geri sayar; 2026-12-12 B1 c)
                    var a = s[0]; float rx, ry, rz; RaketNoktasi(a, tamponPlan.tur, out rx, out ry, out rz);
                    float px_ = top.x - rx, py_ = top.y - ry, pz_ = top.z - rz, vx_ = top.vx - a.vx, vy_ = top.vy - a.vy, vz_ = top.vz, vv = vx_ * vx_ + vy_ * vy_ + vz_ * vz_;
                    if (vv < .25f) return .01f;
                    float b = px_ * vx_ + py_ * vy_ + pz_ * vz_, tc = -b / vv; if (tc <= 0) return .01f;
                    float c = px_ * px_ + py_ * py_ + pz_ * pz_ - TEMAS_RAKET * TEMAS_RAKET, disk = b * b - vv * c;
                    float tr = disk >= 0 ? (-b - (float)Math.Sqrt(disk)) / vv : tc;
                    return Clamp(tr > 0 && tr < tc ? tr : tc, .01f, .5f);
                }
                return alan == 0 && planYetisir ? Math.Max(0, planErisBas - saat) : 0;
            }
        }
        public int TamponAlinan, TamponVuran, TamponDusen;   // tanı (ekran turu, core_test): tampona giren, oradan vuran, süresi dolan

        bool PlanliKaydirma { get { return alan == 0 && planYetisir && faz == Faz.Ralli; } }
        // Gösterge (yalnız okunur): kaydırmanın plana göre zamanı, vursa da vurmasa da. Oyun durumu değişmez. Tamponlu kaydırmada
        // kaydırma sonuçlandığı anda (vuruş ya da süre dolması) yazılır ki "Erken" yazısı ancak gerçekten ıskaysa çıksın.
        void KaydirmaKaydi()
        {
            bool planli = PlanliKaydirma;
            sonKaydirmaNo++; sonKaydirmaVurdu = false; sonKaydirmaFark = planli ? saat - planT : float.NaN;
            sonKaydirmaBolge = !planli ? 0 : saat < planErisBas ? -2 : saat < planTamBas ? -1 : saat <= planTamSon ? 0 : saat <= planErisSon ? 1 : 2;
        }
        bool TampondaBekler()
        {
            if (ayar.insanBot || faz != Faz.Ralli || !kural.canli || kural.vuran == 0 || top.disarda) return false;
            if (kural.servis && Karsilayan() != s[0]) return false;
            return YakindaErisilir(TamponSure * Math.Max(.05f, pencereK));
        }
        // Top önümüzdeki "sure" oyun saniyesinde oyuncunun erişimine girecek mi (tahmin dizisinden, Erisim'in koşullarıyla; .1 m
        // pay). Oyuncunun o andaki yeri: durma noktasına (tx, ty) koşuyor varsayılır (2026-12-12 B3: Yuru'nun ivmesiyle, KosuYol;
        // eskiden azami hızla, cömert). Pencere çarpanı şimdiki değerinde alınır (ağır çekim derinleşirse gerçek oyun süresi daha kısa). Kesin karar yine
        // Adim'deki Erisim ve tamponun süresidir; bu yalnız "hiç şansı yok" kaydırmayı beklemeden ıska yazar: erken ise "Erken",
        // top erişilebilir kısmını geçtiyse "Geç". İlk sürüm planErisBas'a bakıyordu: top planlanan temastan önce de erişimden
        // geçebiliyor (lobun inişi, sekmeden önce uzanma halkası), o zaman tampon haksız yere reddediyordu (core_test tampon, 12
        // topun 7'si); yaklaşma ölçütü de yetmedi (inen top yatayda uzaklaşırken alçalıp uzanma halkasına giriyor).
        bool YakindaErisilir(float sure)
        {
            if (pN == 0) return true;
            var a = s[0]; int y = (int)ayar.yardim; float r1 = ERISIM_IC[y] + .1f, r2 = ERISIM_DIS[y] + .1f;
            float ex = a.tx - a.x, ey = a.ty - a.y, el = Hyp(ex, ey), v0 = el > 1e-3f ? (a.vx * ex + a.vy * ey) / el : 0;
            int i0 = Math.Max(0, (int)((saat - pBas) / TDT) - 1), i1 = Math.Min(pN - 1, i0 + (int)(sure / TDT) + 2);
            for (int i = i0; i <= i1; i++)
            {
                float t = pBas + (i + 1) * TDT - saat; if (t < -TDT) continue;
                if (Kort.TarafOf(py[i]) != 0 || pz[i] < .15f || pz[i] > 2.9f) continue;
                if (kural.servis && psek[i] == 0) continue;
                float yol = el > 1e-3f ? Math.Min(el, KosuYol(v0, YonHiz(a, ex, ey), t)) / el : 0;   // 2026-12-12 B3: ivmeli koşu
                float d = Hyp(px[i] - (a.x + ex * yol), py[i] - (a.y + ey * yol));
                if (d <= r1 || (d <= r2 && pz[i] < 1.4f)) return true;
            }
            return false;
        }
        void TamponDus()
        {
            tamponVar = false; TamponDusen++;
            if (tamponTemas) return;   // kayıt erişime girerken yazıldı; temas beklerken düşen kaydırma olduğu gibi kalır
            KaydirmaKaydi(); if (PlanliKaydirma && sonKaydirmaBolge > -2 && saat < planErisSon) sonKaydirmaBolge = -2;   // erişime giremeden bitti: "Erken"
        }

        public bool Kaydir(Kaydirma sw)
        {
            var a = s[0]; bool uz;
            if (Erisim(a, out uz))
            {
                var kp = KaydirmaPlani(sw);
                if (ayar.insanBot || TemasYakin(a, uz, kp.tur)) { tamponVar = false; KaydirmaKaydi(); return KaydirVur(sw, uz, false); }
                KaydirmaKaydi(); tamponVar = true; tamponTemas = true; tamponErken = false; tamponSw = sw; tamponYas = 0; tamponPlan = kp; return false;
            }
            if (TampondaBekler()) { tamponVar = true; tamponTemas = false; tamponErken = true; tamponSw = sw; tamponYas = 0; tamponPlan = KaydirmaPlani(sw); TamponAlinan++; return false; }
            tamponVar = false; KaydirmaKaydi(); return false;
        }

        // Kaydırmanın vuruşa dönüşü (Kaydir'dan anında, Adim'den tampon). erken: tampondan, en çok Iyi.
        bool KaydirVur(Kaydirma sw, bool uz, bool erken)
        {
            var a = s[0];
            var p = KaydirmaPlani(sw); float kalite; Isabet q = IsabetOku(sw, uz, out kalite);
            if (erken && q == Isabet.TamOrta) { q = Isabet.Iyi; kalite = .74f; }
            if (erken && PlanliKaydirma && saat < planTamBas) sonKaydirmaBolge = -1;   // gösterge: "Erken" (vurdu); tam orta aralığından sonra vurduysa kendi bölgesi
            float zaman = kalite;
            int y = (int)ayar.yardim; bool kisa = Atis.Tanim(p.tur).derin < 4f;
            // Uyumsuz jest kaliteyi düşürür; Yardımlı'da "kötü yok" kuralı sürer (acemi cezalandırılmaz, Iyi bandında kalır).
            float uyum = Uyumsuzluk(p, uz, p.guvenli);
            if (uyum > 0)
            {
                kalite = Math.Max(0, kalite - uyum * KALITE_UYUM);
                if (ayar.yardim == Yardim.Yardimli) kalite = Math.Max(kalite, .4f);
                q = kalite >= .75f ? Isabet.TamOrta : kalite >= .4f ? Isabet.Iyi : Isabet.Kotu;
            }
            float zor = OyuncuZor(uz);
            float guc = p.guc, ty = p.ty, dikey, payEk = 0, zayif;
            int k = q == Isabet.TamOrta ? 0 : q == Isabet.Iyi ? 1 : 2;
            float sapma = SAPMA_TABAN[k] + zor * SAPMA_ZOR[k];
            if (q == Isabet.TamOrta) { guc *= TO_GUC; dikey = .3f; if (!kisa && !p.dik) ty += .3f; zayif = 0; }
            else if (q == Isabet.Iyi) { dikey = .5f; zayif = .1f + .4f * Clamp((.74f - kalite) / .34f, 0, 1); }   // halkanın kenarı daha zayıf
            else { if (!kisa) guc *= KOTU_GUC; dikey = .35f; ty += kisa || p.dik ? KOTU_UZUN : -KOTU_KISA; payEk = KOTU_PAY; zayif = 1; }   // dik smaç kötüyse uzun "kalkar" (kısa hedef daha da kısalmaz)
            // Taktik zayıflık: dipteki rakibe kısa top (chiquita/drop/blok) ona öne gelip hücum etme zamanı verir.
            if (!filede[1] && (p.tur == Vurus.Chiquita || p.tur == Vurus.Dejada || p.tur == Vurus.Blok)) zayif += .4f;
            // Dipten file önündeki çifte sert düz vuruş: voleciye hız verir (padelde lob ya da chiquita oynanır).
            if (filede[1] && p.tur == Vurus.Sert && Math.Abs(top.y) > FILE_ONU) zayif += .3f;
            if (p.guvenli) { sapma *= .7f; zayif += .15f; }
            if (uz) sapma += UZANMA_SAPMA;
            if (kural.duvarSonrasi) sapma *= 1 - ayar.yCam;   // Cam oyunu yeteneği (2026-12-10): camdan dönen topta nişan sapması azalır
            float gec = alan == 0 ? Clamp((planBaski - .5f - BASKI_ESIK) * 1.5f, 0, .75f) : 0;
            // Iyi bandı süreklidir: halkanın kenarına yaklaştıkça hata kötünün yarısına doğru artar (Yardımlı'da halka dışı da bu
            // kenardır). Dokunuş güvenli vuruştur, kenar sayılmaz.
            float kenar = q == Isabet.Iyi && !p.guvenli ? .5f * Clamp((.74f - kalite) / .34f, 0, 1) : 0;
            if (q == Isabet.Iyi && !p.guvenli && sw.R > 0 && sw.dist > sw.R) kenar = 1;   // Yardımlı'da halka dışı: "kötü" yazılmaz, hatası kötününki
            float hp = (HATA_TABAN[k] + (HATA_TABAN[2] - HATA_TABAN[k]) * kenar + zor * (HATA_ZOR[k] + (HATA_ZOR[2] - HATA_ZOR[k]) * kenar) + gec * (1 - zaman) * GEC_HATA) * (p.guvenli ? .5f : 1) * (gucHazir ? .5f : 1);
            bool hata = R01() < hp;
            sapma *= SAPMA_K[y];
            float yon = YON_SINIR[y], derin = DERIN_SINIR[y];
            bool gv = gucHazir;
            // Güç vuruşu çizgiye yaklaşır ama Pro sınırını (4,5 m / 9,5 m) aşmaz: yan cama doğrudan giden güç vuruşu ödül değil ceza olurdu.
            if (gv) { guc *= GUC_HIZ; sapma *= GUC_SAPMA; yon = Math.Min(yon + GUC_YON, YON_SINIR[2]); if (!kisa) { ty += GUC_DERIN; derin = Math.Min(derin + GUC_DERIN, 9.5f); } zayif = Math.Max(0, zayif - .5f); }
            ty = Math.Min(ty, derin);
            float tx = Clamp(p.tx, -yon, yon);
            float spin = p.kesik ? (p.tur == Vurus.Volea ? Atis.KESIK_SPIN_VOLE : Atis.KESIK_SPIN_YER) : float.NaN;
            bool fileHata = hata && R01() < HATA_FILE;
            if (hata && !fileHata) { tx = (tx >= 0 ? 1 : -1) * (Kort.YARI_EN + 2f); ty = Math.Min(ty, 6f); }   // yan cama/tele doğrudan
            // Zincir: güç vuruşu zinciri tüketir ve sayılmaz; tam orta kaydırma bir halka ekler, gerisi sıfırlar.
            if (gv) { gucHazir = false; zincir = 0; }
            else if (q == Isabet.TamOrta && !sw.tap) { zincir++; if (zincir >= ZINCIR_GUC) gucHazir = true; }
            else zincir = 0;
            sonKaydirmaVurdu = true; sonKaydirmaIsabet = q;
            Vur(a, p.tur, tx, ty, guc, sapma, q, spin, dikey, p.jest, kalite, payEk, Clamp(zayif, 0, 1), gv, fileHata);
            return true;
        }

        // Servis: kaydırmanın yönü kutunun içinde hedefi, hızı servisin hızını verir. Yalnız oyuncu servis sırasındayken.
        public bool KaydirServis(float dx, float dy, float speed)
        {
            var a = s[0]; if (faz != Faz.ServisBekle || araT > 0 || servisci != 0 || ayar.insanBot || servisDusus) return false;
            bool sag = skor.ServisSagdan; float xs = !sag ? 1f : -1f;
            float r = Clamp(dx / Math.Max(50, Math.Abs(dy)), -1f, 1f);
            float tx = Clamp(xs * 2.5f + r * 2.2f, xs > 0 ? .3f : -4.6f, xs > 0 ? 4.6f : -.3f);
            float ty = Clamp(4.6f + speed * .7f, 3.5f, 6.5f);
            // 2026-12-12: kaydırma topu bırakır; vuruş sekmeden sonra bel altında (ServisBirak). true = servis kabul edildi.
            ServisBirak(tx, ty, Clamp(.8f + speed * .15f, .8f, 1.15f), ayar.yardim == Yardim.Yardimli ? .2f : ayar.yardim == Yardim.YariYardimli ? .28f : .35f);
            return true;
        }
    }
}
