// Maç filmi (tur 5b, 2026-12-28; yasin: "tennis ve birdie den ... rekabet hissi menu giş dinematikkeri incele"). Tenisin maç sonu
// çekimi (SonCekim) ve Birdie'nin zafer kamerası (ZaferKurgu) yalnız ilke olarak alındı; padelin konusu TEK oyuncu değil ÇİFTTİR:
//   Kazan : son top geniş planda biter (ağırlaşarak) → KESME → çift birbirine yürür, raketlerini tokuşturur (padelin selamı), kollar
//           havada zıplar → kesme yok, kamera aynı çekimden kart pozuna kayar.
//   Kaybet: son top → KESME → rakip çift sevinir (kısa) → KESME → bizim çift başı önde → kart.
//   Giris : (tur 5c) rakip çift file önünde raketlerini tokuşturur, adları yazılır → KESME → kamera bizim çiftin arkasından yükselip
//           oyun kadrajına KESMESİZ oturur, servis hazır. GirisKisa (aynı çiftle yeniden): yalnız yükseliş.
// Kurallar: yakına kayarak değil kesmeyle geçilir; yaklaşma kesmeden sonra yavaştır. Kamera hep file tarafındadır (çiftler fileye
// bakar, arkada kendi camları), file düzlemine 1 m'den yaklaşmaz. Dokununca kart gelir. Hareketi azalt: kesmeler kalır, yaklaşma ve
// zıplama yok. Sporcu yerleri yalnız sunumdur (maç bitmiştir). Saf matematik: core_test "film" kadrajı dört ekran oranında sınar.
// Koordinat: Unity dünyası (x sağ, y yukarı, z ileri; bizim yarı z < 0). Açılar derece.
using System;

namespace PadelSmash.Core
{
    public enum FilmTur { Yok, Kazan, Kaybet, Giris, GirisKisa }
    public enum FilmPlan { Genel, Cift, Rakip, Teselli, Tanit, Inis }

    public struct FilmSporcu
    {
        public float x, z, yon;          // yer; gövdenin fileye bakan yönden dönüşü (+ kendi sağına)
        public float kollar, tokus, bas; // 0..1: iki kol havada · raket eşin raketine · baş önde
        public float zipla;              // m
    }
    public struct FilmKamera { public float px, py, pz, bx, by, bz, fov; }

    public static class MacFilm
    {
        public const float KES = .7f, AGIR = .4f;                 // son topun geniş planı (gerçek sn) ve o sıradaki oyun hızı
        public const float KAZAN_SN = KES + 3.1f, RAKIP_SN = 1.35f, KAYBET_SN = KES + RAKIP_SN + 1.45f;
        public const float TANIT_SN = 1.9f, INIS_SN = 1.25f, TANIT_TOKUS = .75f;
        public const float TOKUS_AN = .85f, TOKUS_Y = 1.27f, TOKUS_ON = .62f; // raketlerin değdiği an (sn), yükseklik ve çiftin önü (m): göğüs hizasında, yüzleri örtmez
        public const float TOKUS_ARA = 1.2f, TOKUS_AYRIK = .13f; // o an çiftin arası; raket merkezinin buluşma noktasından payı (iç içe geçmesinler)
        const float YON_SOL = 20, YON_SAG = -50;                  // tokuşta eşine dönüş. r76'da raketler yüzlerin, r80'de kollar eşin yüzünün önünden geçiyordu
        public const float ARA_ACIK = 1.8f, ARA = 1.2f;           // çiftin arası: başta, buluşunca (m)
        const float FILE_PAY = 1f, BOY = 3.1f, D2R = (float)(Math.PI / 180);

        public static float Sure(FilmTur t) { return t == FilmTur.Kazan ? KAZAN_SN : t == FilmTur.Kaybet ? KAYBET_SN : t == FilmTur.Giris ? TANIT_SN + INIS_SN : t == FilmTur.GirisKisa ? INIS_SN : 0; }
        public static bool GirisMi(FilmTur t) { return t == FilmTur.Giris || t == FilmTur.GirisKisa; }
        public static FilmPlan Plan(FilmTur t, float s)
        {
            if (GirisMi(t)) return t == FilmTur.Giris && s < TANIT_SN ? FilmPlan.Tanit : FilmPlan.Inis;
            if (t == FilmTur.Yok || s < KES) return FilmPlan.Genel;
            if (t == FilmTur.Kazan) return FilmPlan.Cift;
            return s < KES + RAKIP_SN ? FilmPlan.Rakip : FilmPlan.Teselli;
        }
        // Planın taraf işareti: +1 bizim yarı (z < 0, fileye +z bakar), −1 rakip yarı.
        public static int Yari(FilmPlan p) { return p == FilmPlan.Rakip || p == FilmPlan.Tanit ? -1 : 1; }

        static float Yumus(float u) { u = u < 0 ? 0 : u > 1 ? 1 : u; return u * u * (3 - 2 * u); }
        static float Ara2(float a, float b, float u) { return a + (b - a) * u; }
        static float Bant(float t, float gir0, float gir1, float cik0, float cik1) { return Yumus((t - gir0) / (gir1 - gir0)) * (1 - Yumus((t - cik0) / (cik1 - cik0))); }
        static float Zip(float t, float bas, float sure, float yuk) { float u = (t - bas) / sure; return u <= 0 || u >= 1 ? 0 : 4 * yuk * u * (1 - u); }

        // Çiftin sahnesinin ortası: bittikleri yerin yakını, ama kamera ile file arasında ve arka camda yer kalacak kadar içeride.
        // x0,z0 / x1,z1: iki sporcunun maçın bittiği yeri (dünya).
        public static void Orta(float x0, float z0, float x1, float z1, int yari, out float cx, out float cz)
        {
            cx = Math.Max(-1.6f, Math.Min(1.6f, (x0 + x1) / 2));
            float d = Math.Max(6.9f, Math.Min(8f, -(z0 + z1) / 2 * yari)); cz = -d * yari;
        }

        // Çiftin duruşu. t: planın başından (gerçek sn). sagdaki: gövdesinin sağ eli (raketi) eşine bakan sporcu (kendi yönünde solda
        // duran); öteki raketini uzatabilmek için eşine daha çok döner.
        public static FilmSporcu Sporcu(FilmPlan p, float t, bool solda, float cx, float cz, bool azalt)
        {
            int f = Yari(p); var o = new FilmSporcu(); float yan = solda ? -1 : 1, ara = ARA;   // yan: kendi yönünde sol −, sağ +
            switch (p)
            {
                case FilmPlan.Cift:
                    ara = azalt ? TOKUS_ARA : Ara2(ARA_ACIK, TOKUS_ARA, Yumus(t / .75f)); ara = Ara2(ara, ARA, Yumus((t - 1.15f) / .4f));
                    o.tokus = Bant(t, .45f, TOKUS_AN, 1.05f, 1.4f);
                    o.yon = Ara2(0, solda ? YON_SOL : YON_SAG, Bant(t, .2f, .7f, 1.15f, 1.55f)) + Ara2(0, solda ? 12 : -12, Yumus((t - 1.15f) / .4f));
                    o.kollar = Yumus((t - (solda ? 1.3f : 1.4f)) / .3f) * (1 - Yumus((t - 2.75f) / .35f));
                    if (!azalt) o.zipla = Zip(t, solda ? 1.55f : 1.65f, .46f, .26f) + Zip(t, solda ? 2.1f : 2.2f, .42f, .2f);
                    break;
                case FilmPlan.Rakip:
                    o.yon = solda ? 14 : -14; o.kollar = Yumus((t + .1f) / .3f);
                    if (!azalt) o.zipla = Zip(t, solda ? .22f : .34f, .46f, .24f) + Zip(t, solda ? .78f : .9f, .42f, .18f);
                    break;
                case FilmPlan.Tanit:
                    ara = Ara2(TOKUS_ARA, 1.25f, Yumus((t - 1f) / .4f)); o.tokus = Bant(t, .3f, TANIT_TOKUS, .95f, 1.3f);
                    o.yon = (solda ? YON_SOL : YON_SAG) * Bant(t, .1f, .6f, 1f, 1.4f) + (solda ? 12 : -12) * Yumus((t - 1f) / .4f); break;
                case FilmPlan.Teselli:
                    ara = 1.35f; o.yon = solda ? 10 : -34; o.bas = 1; break;
            }
            o.x = cx + yan * f * ara / 2; o.z = cz; return o;
        }
        // Sporcunun raketinin tokuşta geldiği yer (dünya): çiftin ortası, göğüs hizası, önleri; iki raketin çerçevesi değer.
        public static void Tokus(FilmPlan p, bool solda, float cx, float cz, out float x, out float y, out float z)
        { int f = Yari(p); x = cx + f * (solda ? -TOKUS_AYRIK : TOKUS_AYRIK); y = TOKUS_Y; z = cz + TOKUS_ON * f; }

        // Kamera: çiftin önünde, göğüs yüksekliğinde. oran: ekran en/boy. Dar ekranda en, geniş ekranda (tablet) boy belirler.
        public static FilmKamera Kamera(FilmPlan p, float t, float cx, float cz, float oran, bool azalt)
        {
            int f = Yari(p); float en0, en1, az0, az1, yuk, boy = BOY, sure;
            switch (p)
            {
                case FilmPlan.Tanit: en0 = 2.75f; en1 = 2.45f; az0 = 15; az1 = 3; yuk = 1.15f; sure = TANIT_SN; break;
                case FilmPlan.Rakip: en0 = 2.75f; en1 = 2.6f; az0 = 10; az1 = 5; yuk = 1.15f; sure = RAKIP_SN; break;
                case FilmPlan.Teselli: en0 = 2.75f; en1 = 2.55f; az0 = -12; az1 = -7; yuk = 1.75f; sure = 1.45f; boy = 2.4f; break;
                default: en0 = 2.9f; en1 = 2.6f; az0 = -16; az1 = 7; yuk = 1.05f; sure = 3.1f; break;
            }
            float u = azalt ? 1 : Yumus(t / sure), az = Ara2(az0, az1, azalt ? .5f : u) * D2R, en = Ara2(en0, en1, u);
            float d = Math.Min(5.6f, (Math.Abs(cz) - FILE_PAY) / (float)Math.Cos(az));
            float gor = Math.Max(en / oran, boy * 1.18f), alt = Math.Min(.2f, .09f + Math.Max(0, gor - boy * 1.18f) * .05f);   // alt: ayakların altında kalan pay
            var k = new FilmKamera(); k.px = cx + d * (float)Math.Sin(az); k.pz = cz + f * d * (float)Math.Cos(az); k.py = yuk;
            // Ufuk düz kalsın diye bakış neredeyse yatay; ayaklar kadrajın altından `alt` payında dursun diye bakış yüksekliği çözülür.
            k.bx = cx; k.bz = cz; k.by = gor * (.5f - alt); k.fov = 2 * (float)Math.Atan(gor / 2 / Math.Sqrt(d * d + (k.by - yuk) * (k.by - yuk))) / D2R;
            return k;
        }

        // Yükseliş (Inis): u 0..1 zaman oranı; yük ve geri: kameranın başlangıç → oyun kadrajı yolundaki payları. Önce yükselir, sonra
        // geri çekilir ki arka camın içinden geçmesin (cam ve tel 4 m); iki uçta hız sıfır, oyun kamerası sıçramadan devralır.
        public const float INIS_X = 0f, INIS_Y = 2.35f, INIS_Z = -9.35f, INIS_BY = 1.1f, INIS_BZ = 5f, INIS_FOV = 52f;
        public static void Inis(float u, out float yuk, out float geri, out float bak)
        {
            u = u < 0 ? 0 : u > 1 ? 1 : u; float s = u * u * u * (u * (u * 6 - 15) + 10); yuk = 1 - (1 - s) * (1 - s); geri = s * (float)Math.Sqrt(s); bak = s;
        }

        // Dünya noktasının ekrandaki yeri (0..1, sol-alt 0); kameranın arkasındaysa false.
        public static bool Izdus(FilmKamera k, float oran, float x, float y, float z, out float ex, out float ey)
        {
            double ix = k.bx - k.px, iy = k.by - k.py, iz = k.bz - k.pz, L = Math.Sqrt(ix * ix + iy * iy + iz * iz); ix /= L; iy /= L; iz /= L;
            double rx = iz, rz = -ix, rl = Math.Sqrt(rx * rx + rz * rz); rx /= rl; rz /= rl;               // sağ = yukarı × ileri
            double ux = iy * rz, uy = iz * rx - ix * rz, uz = -iy * rx;                                      // yukarı = ileri × sağ
            double dx = x - k.px, dy = y - k.py, dz = z - k.pz, w = dx * ix + dy * iy + dz * iz, th = Math.Tan(k.fov / 2 * D2R);
            ex = (float)(.5 + .5 * (dx * rx + dz * rz) / (w * th * oran)); ey = (float)(.5 + .5 * (dx * ux + dy * uy + dz * uz) / (w * th));
            return w > .3;
        }
    }
}
