// Temas anı (tur 5a, 2026-12-28; yasin: "tennis ve birdie den mekanik vuruş hissi ... incele, kendinde yapılabilecekleri çıkar").
// Tenisin ölçtüğü sorun padelde de vardı: ses, titreşim ve halka parmağın karesinde geliyor, raket o karede topa ışınlanıyor (poz
// tek karede atlıyor) ve top aynı karede gidiyordu; göz raketin topa değdiğini göremiyordu. Sıra artık gerçek sıradır:
//   parmak → raket topa girer (0–50 ms, raketin o anki uzaklığına göre) → temas: ses + titreşim + halka birlikte → raket topu
//   tutar (sınıfa göre 0–95 ms) → top TAM hızla çıkar.
// Yalnız SUNUM: Core maçı hiç beklemez, top fizikte parmağın karesinde vurulmuştur. Çizilen top giriş boyunca temas noktasında
// durur, çıkışta aradaki farkı kısa sürede kapatır (Pay). Tutuş His'in eski vuruş duraklamasıdır (benzetim durur, fizik değişmez).
// Üç sınıf: Zayif (kısık, boğuk, tutuş yok) · Temiz · Mukemmel (tutuş, çan, altın halka, kalın iz). Oyuncu kaliteyi yazıyı
// okumadan duyar ve görür. Motor bağımsız ve tahsisatsız; core_test "temas" sınar.
using System;

namespace PadelSmash.Core
{
    public enum VurusSinif { Zayif, Temiz, Mukemmel }

    public static class VurusHis
    {
        // Raketin temas noktasına uzaklığı (m, büyütülmüş figür) bu kadarsa giriş yok; UZAK'ta giriş en uzun hâlinde.
        public const float YAKIN = .3f, UZAK = 1.1f, GIRIS_AZ = .017f, GIRIS_COK = .05f;
        // Ses, görünen temastan bu kadar önce çalmaya başlar: telefonun ses yolu bir kareden fazla gecikir (tenis ölçümü).
        public const float SES_ON = .017f;
        // Tutuş (ms): tablonun (VurusImza.durakMs) üstüne sınıfın tabanı. 60 fps'te 20 ms = bir kare.
        public const int TEMIZ_MS = 20, MUKEMMEL_MS = 45, MUKEMMEL_SMAC_MS = 95;
        // Çizilen top gecikmesini, gecikmenin bu kadar katı sürede kapatır (yani çıkışta en çok 1 + ITIS kat hızlı görünür).
        public const float ITIS = .35f, AK_EN_AZ = .05f;

        public static VurusSinif Sinif(Isabet q) { return q == Isabet.TamOrta ? VurusSinif.Mukemmel : q == Isabet.Kotu ? VurusSinif.Zayif : VurusSinif.Temiz; }

        public static float Giris(float uzaklik)
        {
            if (!(uzaklik > YAKIN)) return 0;
            float u = Math.Min(1, (uzaklik - YAKIN) / (UZAK - YAKIN));
            return GIRIS_AZ + (GIRIS_COK - GIRIS_AZ) * u;
        }

        public static int TutusMs(VurusSinif s, int tabloMs)
        {
            switch (s)
            {
                case VurusSinif.Zayif: return 0;
                case VurusSinif.Mukemmel: return tabloMs >= 60 ? MUKEMMEL_SMAC_MS : Math.Max(MUKEMMEL_MS, tabloMs);
                default: return Math.Max(TEMIZ_MS, tabloMs);
            }
        }

        // Gövdenin temasta topa ek dönüşü (derece, + sağa): klibin raket noktası (yan, ileri) topun gövdeye göre yönüne (topYan,
        // topIleri) çevrilir. Geç vuruşta top gövdenin yanında ya da arkasındadır; kök kaydırması .45 m ile sınırlı olduğu için raket
        // topun 1–1,8 m önünde kalıyordu (r74 temas_ayrinti "Globo ileri 1.84"). Top gövdeye çok yakınsa yön anlamsızdır: söner.
        // Top öbür yandaysa (fark > ARKA) bu dönüşün işi değildir (el seçimi Core'da).
        public const float DON_AZAMI = 45f, DON_ARKA = 150f;
        public static float TemasDonus(float yan, float ileri, float topYan, float topIleri)
        {
            float d = (float)Math.Sqrt(topYan * topYan + topIleri * topIleri);
            float w = Math.Min(1, Math.Max(0, (d - .35f) / .35f)); if (w <= 0) return 0;
            double a = (Math.Atan2(topYan, topIleri) - Math.Atan2(yan, ileri)) * 180 / Math.PI;
            while (a > 180) a -= 360; while (a < -180) a += 360;
            if (Math.Abs(a) > DON_ARKA) return 0;
            return (float)Math.Max(-DON_AZAMI, Math.Min(DON_AZAMI, a)) * w;
        }
    }

    // Tek temasın saati. GameRoot kurar (Basla) ve karede bir kez ilerletir; top, sporcu ve his aynı saatten okur: üçü ayrı ayrı
    // sayarsa ses ile raket yine ayrılır.
    public sealed class TemasAni
    {
        public int Kim = -1;                 // vuran sporcu (−1: temas yok)
        public float GirisSn;                // raketin girişi (gerçek sn)
        public float X, Y, Z;                // temas noktası (Core)
        public bool Vardi;                   // raket topta: temas görünür
        public bool SesKare, TemasKare;      // bu kare çalınacak / gösterilecek (her biri temas başına bir kez doğru olur)
        public float Geri;                   // temas göründüğünde benzetimin önde olduğu süre (oyun sn)
        public float Pay = 1;                // çizilen topun yeri: 0 temas noktası, 1 fizik topu
        float t, bas, ak, tk; bool sesVerildi;

        // saatVurus: Core'un vuruş anı (oyun saati)
        public void Basla(int kim, float giris, float x, float y, float z, float saatVurus)
        {
            Kim = kim; GirisSn = Math.Max(0, giris); X = x; Y = y; Z = z; bas = saatVurus; t = 0; tk = 0; ak = 0; Geri = 0; Pay = 0;
            Vardi = SesKare = TemasKare = sesVerildi = false;
        }
        public void Bitir() { Kim = -1; Pay = 1; SesKare = TemasKare = false; }

        // Girişin oranı 0..1 (1: raket topta).
        public float Oran { get { return Kim < 0 || Vardi || GirisSn <= 0 ? 1 : Math.Min(1, t / GirisSn); } }
        // Takip klibinin benzetimden geride kalan payı (oyun sn): temastan sonra poz tam temas karesinden akar.
        public float KlipGeri { get { return Kim >= 0 && Vardi ? Geri : 0; } }

        // Karede bir kez, benzetim ve olaylardan SONRA. dt gerçek, sdt oyun sn; ilk: temasın kurulduğu kare (t = 0 çizilir).
        public void Ilerle(float dt, float sdt, float saat, bool ilk)
        {
            SesKare = TemasKare = false; if (Kim < 0) return;
            float gecen = Math.Max(0, saat - bas);
            if (!Vardi)
            {
                if (!ilk) t += dt;
                float yarim = .5f * dt;   // en yakın kare: 50 ms girişi 3 karede biter, 4'e taşmaz
                if (!sesVerildi && t >= GirisSn - VurusHis.SES_ON - yarim) { sesVerildi = true; SesKare = true; }
                if (t >= GirisSn - yarim)
                {
                    Vardi = true; TemasKare = true; Geri = gecen; tk = 0; ak = Math.Max(VurusHis.AK_EN_AZ, Geri / VurusHis.ITIS);
                }
                Pay = 0; return;
            }
            tk += sdt;
            float geride = Geri * Math.Max(0, 1 - tk / ak);
            Pay = gecen <= 1e-5f ? 0 : Math.Max(0, Math.Min(1, (gecen - geride) / gecen));
            if (tk >= ak) Pay = 1;
        }
    }
}
