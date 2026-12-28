// Rakip çiftlerle geçmiş, kolaylık ve yenilgi nedeni (tur 5d; Core/Rakipler.cs, Gunluk.cs MacOzet).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class RakipTest
    {
        public static int Kos()
        {
            int h = 0; var r = new RakipGecmis();
            r.Isle(3, false); r.Isle(3, false); r.Isle(3, true); r.Isle(4, false); r.Isle(4, false); r.Isle(4, false);
            var r2 = RakipGecmis.Yukle(r.Kaydet());
            h += T.Dogru(r2.Kaydet() == r.Kaydet() && r2.Galibiyet(3) == 1 && r2.Yenilgi(3) == 2 && r2.UstUste(3) == 0 && r2.UstUste(4) == 3, "geçmiş gidiş dönüş");
            foreach (var b in new[] { null, "", "R1|", "R1|a,b,c", "R1|1,2", "R2|1,1,1", "R1|-1,0,0", "R1|1,1,9999999999" })
            { bool f = false; RakipGecmis x = null; try { x = RakipGecmis.Yukle(b); } catch (Exception) { f = true; } h += T.Dogru(!f && x.Galibiyet(0) == 0, "bozuk geçmiş: " + b); }
            h += T.Dogru(RakipGecmis.Kolaylik(0) == 0 && RakipGecmis.Kolaylik(1) == 0 && RakipGecmis.Kolaylik(2) > 0 && RakipGecmis.Kolaylik(9) <= RakipGecmis.KOLAY_COK + 1e-6f, "kolaylık ikinci yenilgiden sonra, tavanlı");
            h += T.Dogru(RakipGecmis.Beceri(.3f, 9) >= .2f - 1e-6f && RakipGecmis.Beceri(.9f, 0) == .9f, "beceri tabanı");

            // Kolaylığın etkisi: aynı çift, rakip becerisi .5 ve kolaylıklı. Galibiyet payı belirgin artmalı ama garanti olmamalı.
            float[] pay = new float[3]; int[] kayipTop = new int[6]; int teshis = 0, mac = 0;
            System.Threading.Tasks.Parallel.For(0, 3, k =>
            {
                int g = 0; const int N = 60; var ozet = new MacOzet();
                for (int i = 0; i < N; i++)
                {
                    var m = new Mac(new MacAyar { tohum = 9100u + (uint)i, insanBot = true, insanBeceri = .45f, ortakBeceri = .5f, rakipBeceri = RakipGecmis.Beceri(.5f, k == 0 ? 0 : k + 1) }); ozet.Sifirla();
                    for (int t = 0; t < 60 * 60 * 40 && m.faz != Faz.Bitti; t++) { m.Guncelle(1f / 60); ozet.Isle(m); m.OlaylariBosalt(); }
                    if (m.skor.MacBitti && m.skor.MacKazanan == 0) g++;
                    else if (k == 0) lock (kayipTop) { int n; mac++; var t = ozet.EnCokKayip(out n); if (t != Kayip.Yok) teshis++; for (int j = 1; j < 6; j++) kayipTop[j] += ozet.KayipSay((Kayip)j); h += T.Dogru(n == 0 || n >= MacOzet.KAYIP_ESIK, "teşhis eşiği"); }
                }
                pay[k] = g / (float)N;
            });
            Console.WriteLine("  kolaylık: galibiyet %" + (pay[0] * 100).ToString("0") + " → 2 yenilgi sonrası %" + (pay[1] * 100).ToString("0") + " → 3 yenilgi sonrası %" + (pay[2] * 100).ToString("0"));
            Console.WriteLine("  yenilgi nedeni: " + teshis + "/" + mac + " maçta bir neden belirgin · file " + kayipTop[1] + " dışarı " + kayipTop[2] + " servis " + kayipTop[3] + " baş üstü " + kayipTop[4] + " boşluk " + kayipTop[5]);
            h += T.Dogru(pay[1] > pay[0] && pay[2] >= pay[1] - .05f && pay[2] < .97f, "kolaylık etkili ve ölçülü");
            h += T.Dogru(teshis > mac / 2, "yenilgilerin çoğunda neden bulunur");
            return h;
        }
    }
}
