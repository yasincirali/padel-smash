// Tüm Core testlerini koşar. Her test dosyası `public static int Kos()` verir (dönen = hata sayısı) ve buraya bir satır ekler.
// Kullanım: dotnet run --project tool/core_test            (hepsi)
//           dotnet run --project tool/core_test -- skor    (adı içeren testler)
using System;
using System.Collections.Generic;

namespace PadelSmash.Test
{
    public static class Program
    {
        public static int Main(string[] a)
        {
            var t = new List<KeyValuePair<string, Func<int>>>();
            Kayit.Ekle(t);
            var evx = Environment.GetEnvironmentVariable("EV_X_FILE"); if (evx != null) PadelSmash.Core.Mac.EV_X_FILE = float.Parse(evx, System.Globalization.CultureInfo.InvariantCulture);   // tarama
            var lu = Environment.GetEnvironmentVariable("LOB_USTA"); if (lu != null) PadelSmash.Core.Mac.LOB_USTA = float.Parse(lu, System.Globalization.CultureInfo.InvariantCulture);   // tarama (tur 5h)
            var bu = Environment.GetEnvironmentVariable("BAJADA_USTA"); if (bu != null) PadelSmash.Core.Mac.BAJADA_M_USTA = float.Parse(bu, System.Globalization.CultureInfo.InvariantCulture);
            var lf = Environment.GetEnvironmentVariable("LOB_FILE"); if (lf != null) PadelSmash.Core.Mac.LOB_FILE = float.Parse(lf, System.Globalization.CultureInfo.InvariantCulture);   // tarama
            var cf = Environment.GetEnvironmentVariable("CHIQ_FILE"); if (cf != null) PadelSmash.Core.Mac.CHIQ_FILE = float.Parse(cf, System.Globalization.CultureInfo.InvariantCulture);
            int hata = 0, kosan = 0;
            foreach (var k in t)
            {
                if (a.Length > 0 && k.Key.IndexOf(a[0], StringComparison.OrdinalIgnoreCase) < 0) continue;
                int h = k.Value(); kosan++; hata += h;
                Console.WriteLine((h == 0 ? "TAMAM " : "HATA  ") + k.Key + (h == 0 ? "" : " (" + h + ")"));
            }
            Console.WriteLine("toplam " + kosan + " test, " + hata + " hata");
            return hata == 0 ? 0 : 1;
        }
    }

    public static class T
    {
        // Ortak iddia yardımcısı: başarısızlıkta satır basar, 1 döner (hata sayacına eklenir).
        public static int Dogru(bool kosul, string ne) { if (kosul) return 0; Console.WriteLine("  ✗ " + ne); return 1; }
        public static int Yakin(double a, double b, double tol, string ne) { return Dogru(Math.Abs(a - b) <= tol, ne + " (beklenen " + b + ", gelen " + a + ")"); }
    }
}
