// Padel kortu: ölçüler, duvar düzeni ve servis kutuları (FIP Oyun Kuralları; kaynaklar docs/vurus-ve-animasyon.md).
// Eksenler Birdie ile aynı ki görünüm/kadraj kodu taşınabilsin: x enine, y boyuna (file y = 0), z yukarı; metre.
// Taraf 0 (oyuncunun çifti) y < 0'da durur ve +y'ye bakar; taraf 1 y > 0'da.
// Saf C#: UnityEngine yok (tool/core_test ile Unity'siz ölçülür).
using System;

namespace PadelSmash.Core
{
    public enum Yuzey { Yok, Zemin, Cam, Tel, File, Bant, Disari }

    public static class Kort
    {
        public const float YARI_EN = 5f, YARI_BOY = 10f;          // 10 × 20 m
        public const float SERVIS_CIZGI = 6.95f;                  // fileden servis çizgisine
        public const float FILE_ORTA = 0.88f, FILE_DIREK = 0.92f; // file yüksekliği: ortada / direklerde
        // Arka duvar: 3 m cam + 1 m tel. Yan duvar basamaklı: köşeden ilk 2 m'de 3 m cam + 1 m tel, sonraki 2 m'de
        // 2 m cam + 1 m tel, fileye kadar kalan 6 m'de 3 m tel. "x3 / x4" smaçlarının çıktığı yükseklikler bunlar.
        public const float ARKA_CAM = 3f, ARKA_UST = 4f;
        public const float YAN_BASAMAK1 = 8f, YAN_BASAMAK2 = 6f;  // |y| eşikleri

        public static float FileYuk(float x) { float a = Math.Abs(x) / YARI_EN; if (a > 1) a = 1; return FILE_ORTA + (FILE_DIREK - FILE_ORTA) * a; }

        // Yan duvarın o boydaki cam ve toplam (cam + tel) yüksekliği.
        public static void YanDuvar(float y, out float cam, out float ust)
        {
            float a = Math.Abs(y);
            if (a >= YAN_BASAMAK1) { cam = 3f; ust = 4f; }
            else if (a >= YAN_BASAMAK2) { cam = 2f; ust = 3f; }
            else { cam = 0f; ust = 3f; }
        }

        public static int TarafOf(float y) { return y < 0 ? 0 : 1; }

        // Servis kutusu: servisi atan taraf ve "sağdan mı" bilgisine göre çapraz kutu. Çizgiler içeridir (pay = top yarıçapı):
        // FIP Rule 7'ye göre çizgiye düşen servis iyi, kutu dışına (servis çizgisinin gerisi, öbür kutu) düşen hata. Hedef kutunun
        // dış kenarı yan duvardır; topun merkezi duvara R'den yakın olamayacağı için yan sınır fiilen her zaman içeridedir.
        // 2026-12-10 denetimi: ölçüler (10 × 20 m, servis çizgisi fileden 6,95 m, file 0,88 / 0,92 m, arka 3 m cam + 1 m tel,
        // yan duvarın 2 m + 2 m basamağı) FIP kort yönetmeliğiyle uyumlu; değişiklik gerekmedi.
        // Taraf 0 +y'ye baktığı için sağı +x; taraf 1'in sağı −x. Sağdan atılan servis rakibin (ona göre) sağ kutusuna, yani çapraza gider.
        public static bool ServisKutusunda(int servisTaraf, bool sagdan, float x, float y, float pay)
        {
            bool xArti = servisTaraf == 0 ? !sagdan : sagdan;   // hedef kutunun x işareti
            if (xArti ? x < -pay : x > pay) return false;
            if (Math.Abs(x) > YARI_EN + pay) return false;
            float yy = servisTaraf == 0 ? y : -y;               // hedef yarı sahada fileden uzaklık
            return yy >= -pay && yy <= SERVIS_CIZGI + pay;
        }
    }
}
