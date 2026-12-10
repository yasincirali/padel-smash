// CI ekran turu (Birdie EkranTuru kalıbı, 2026-12-08): yalnız `-bsekran <klasör>` argümanıyla açılır, mağaza yapısında
// hiç çalışmaz. Bulutta Unity Editor ve cihaz yok; bu tur oyunu Linux oyuncusunda (xvfb, yazılım GL) koşturur, bot maçından
// kareler çeker ve rapor.txt'ye ölçüm yazar. Game katmanının gerçek Unity'de çalıştığının tek kanıtı budur.
// Kareler: ilk kare, servis, ralli boyunca aralıklı kareler, ilk cam teması, ilk sayı yazısı, tablet ve küçük telefon oranı.
// Ölçüm: kare süresi (yazılım GL olduğu için yalnız göreli), kare başı bellek tahsisatı, günlüğe düşen hata sayısı.
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class EkranTuru : MonoBehaviour
    {
        public GameRoot root; string dir; readonly StringBuilder rap = new StringBuilder(); int hata;

        public static string Dizin()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-bsekran") return a[i + 1];
            return null;
        }

        void OnEnable() { Application.logMessageReceived += Gunluk; }
        void OnDisable() { Application.logMessageReceived -= Gunluk; }
        void Gunluk(string msg, string iz, LogType tip)
        {
            if (tip != LogType.Exception && tip != LogType.Error && tip != LogType.Assert) return;
            hata++; if (hata <= 10) rap.AppendLine("HATA " + tip + ": " + msg + " | " + (iz ?? "").Replace('\n', ' '));
        }

        IEnumerator Start()
        {
            dir = Dizin(); Directory.CreateDirectory(dir);
            rap.AppendLine("EkranTuru padel " + Application.unityVersion + " " + Screen.width + "x" + Screen.height + " " + SystemInfo.graphicsDeviceName);
            Debug.Log("EkranTuru başladı: " + dir);
            // Açılış: iki lamba yanmışken bir kare, sonra bitmesini bekle (15 sn'de bitmezse rapora düşer).
            float ab = Time.unscaledTime; bool ac = false;
            while (root.AcilisAcik && Time.unscaledTime - ab < 15) { if (!ac && root.AcilisLamba >= 2) { ac = true; yield return Cek("0a_acilis"); } yield return null; }
            rap.AppendLine("acilis sure_sn " + (Time.unscaledTime - ab).ToString("0.0") + (root.AcilisAcik ? " BITMEDI" : "") + (ac ? "" : " kare_yok"));
            // Sabit tohumlu bot maçı: dört sporcuyu da yapay zekâ oynatır, kareler koşudan koşuya karşılaştırılabilir.
            root.YeniMac(new MacAyar { tohum = 20261208, insanBot = true });
            for (int i = 0; i < 10; i++) yield return null;
            for (int i = 0; i < 4; i++) rap.AppendLine("sporcu " + i + " " + root.SporcuTani(i));
            yield return Cek("00_ilk_kare");
            var mac = root.Mac; bool camCekildi = false, sayiCekildi = false, servisCekildi = false; int ralliNo = 0; float sonKare = -10, bas = Time.unscaledTime;
            int kare = 0; float dtTop = 0, dtMax = 0; long bellek0 = System.GC.GetTotalMemory(false), tahsis = 0; int cop0 = System.GC.CollectionCount(0);
            // 40 sn gerçek zaman: ralli kareleri 3 sn arayla; olay kareleri ilk görüldükleri anda.
            while (Time.unscaledTime - bas < 40)
            {
                bool cam = false, sayi = false, vurus = false;
                // Olay kuyruğu GameRoot.Update'te boşaltılır; bu yüzden durum alanlarından okunur.
                if (mac.faz == Faz.Ralli && mac.kural.duvarSonrasi) cam = true;
                if (mac.faz == Faz.Ara) sayi = true;
                if (mac.faz == Faz.Ralli && mac.ralliVurus == 1) vurus = true;
                if (vurus && !servisCekildi) { servisCekildi = true; yield return Cek("01_servis"); }
                else if (cam && !camCekildi) { camCekildi = true; yield return Cek("02_cam_sonrasi"); }
                else if (sayi && !sayiCekildi) { sayiCekildi = true; yield return Cek("03_sayi"); }
                else if (mac.faz == Faz.Ralli && Time.unscaledTime - sonKare > 3 && ralliNo < 8) { sonKare = Time.unscaledTime; yield return Cek("ralli_" + (ralliNo++).ToString("00")); }
                else yield return null;
                float dt = Time.unscaledDeltaTime; kare++; dtTop += dt; if (dt > dtMax && kare > 5) dtMax = dt;
                long b = System.GC.GetTotalMemory(false); if (b > bellek0) tahsis += b - bellek0; bellek0 = b;
            }
            rap.AppendLine("perf kare " + kare + " ort_ms " + (dtTop / Mathf.Max(1, kare) * 1000).ToString("0.0") + " en_uzun_ms " + (dtMax * 1000).ToString("0.0")
                + " tahsis_bayt_kare " + (tahsis / Mathf.Max(1, kare)) + " cop_toplama " + (System.GC.CollectionCount(0) - cop0) + " (kare çekimi dahil; yazılım GL, yalnız göreli)");
            for (int i = 0; i < 4; i++) rap.AppendLine("ayak " + i + " " + root.AyakTani(i));
            rap.AppendLine("kamera " + root.KameraTani());
            rap.AppendLine("mac sayi " + mac.sayiNo + " vurus " + mac.toplamVurus + " skor_oyun " + mac.skor.SetOyunu(0) + "-" + mac.skor.SetOyunu(1));
            // Kamera eğimi adayları ve kort temaları (2026-12-10): ralli ortasından aynı tohumla kareler; seçim yasin'in.
            float[] egim = { 54f, 46f, 38f };
            for (int e = 0; e < egim.Length; e++) { root.EgimKur(egim[e]); yield return RalliKare("20_egim_" + egim[e].ToString("0")); }
            root.EgimKur(54f);
            for (int t = 0; t < Tema.Sayi; t++) { root.TemaKur(t); yield return RalliKare("30_tema_" + t); rap.AppendLine("tema " + t + " " + Tema.Ad(t)); }
            root.TemaKur(0);
            // Başka oranlar: tablet (3:4) ve küçük telefon (9:16). Kadraj ekran oranına göre yeniden çözülür.
            yield return Boyut(768, 1024, "10_tablet");
            yield return Boyut(320, 568, "11_kucuk_telefon");
            rap.AppendLine("hata_sayisi " + hata);
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());
            Debug.Log("EkranTuru bitti, hata " + hata);
            Application.Quit(0);
        }

        // Aynı tohumlu bot maçında ilk ralli vuruşlarından sonraki an: adaylar aynı sahneyle kıyaslanır.
        IEnumerator RalliKare(string ad)
        {
            root.YeniMac(new MacAyar { tohum = 20261208, insanBot = true });
            float b = Time.unscaledTime;
            while (Time.unscaledTime - b < 12 && !(root.Mac.faz == Faz.Ralli && root.Mac.ralliVurus >= 3)) yield return null;
            for (int i = 0; i < 6; i++) yield return null;
            yield return Cek(ad);
        }

        IEnumerator Boyut(int w, int h, string ad)
        {
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            for (int i = 0; i < 8; i++) yield return null;
            rap.AppendLine(ad + " " + Screen.width + "x" + Screen.height);
            yield return Cek(ad);
        }

        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame();
            var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
            rap.AppendLine("kare " + ad);
        }
    }
}
