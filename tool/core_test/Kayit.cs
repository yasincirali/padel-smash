using System;
using System.Collections.Generic;

namespace PadelSmash.Test
{
    // Test listesi. Yeni test dosyası buraya TEK satır ekler (çakışma olmasın diye ayrı dosya).
    public static class Kayit
    {
        public static void Ekle(List<KeyValuePair<string, Func<int>>> t)
        {
            t.Add(new KeyValuePair<string, Func<int>>("skor", SkorTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("fizik", FizikTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("kural", KuralTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("kaydirma", KaydirmaTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("botmac", BotMac.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("ilerleme", IlerlemeTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("gosterge", GostergeTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("tampon", TamponTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("ogretici", OgreticiTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("dinamik", DinamikTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("kuralmac", KuralMacTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("gunluk", GunlukTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("beyin", BeyinTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("orta", OrtaTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("gercek", GercekTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("arcade", ArcadeTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("temas", TemasTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("film", FilmTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("rakip", RakipTest.Kos));
            t.Add(new KeyValuePair<string, Func<int>>("tekrar", TekrarTest.Kos));
        }
    }
}
