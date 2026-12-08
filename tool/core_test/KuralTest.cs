// Hakem senaryoları: her biri elle yazılmış temas dizisi (fizikten bağımsız, kural tek başına ölçülür).
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class KuralTest
    {
        static Kural k = new Kural();
        static Karar Te(Yuzey y, float x, float yy) { var t = new Temas { yuzey = y, x = x, y = yy, z = .1f }; return k.TemasAl(ref t); }
        // Taraf 0 sağdan servis atar; geçerli servis kutusu x < 0, 0 < y ≤ 6,95.
        static void Ralli(int vuran) { k.ServisBasla(1 - vuran, true); Te(Yuzey.Zemin, vuran == 0 ? 2 : -2, vuran == 0 ? -3 : 3); k.Vurus(vuran); }

        public static int Kos()
        {
            int h = 0;
            Ralli(0); h += T.Dogru(Te(Yuzey.Zemin, 1, 5) == Karar.Yok && Te(Yuzey.Zemin, 1, 8) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.CiftSekme, "çift sekme vuranın sayısı değil");
            Ralli(0); h += T.Dogru(Te(Yuzey.Cam, 1, 10) == Karar.Sayi && k.kazanan == 1 && k.neden == Neden.DuvarDogrudan, "doğrudan cam aut değil");
            Ralli(0); h += T.Dogru(Te(Yuzey.Tel, 5, 3) == Karar.Sayi && k.kazanan == 1, "doğrudan tel aut değil");
            Ralli(0); Te(Yuzey.Zemin, 1, 7); h += T.Dogru(Te(Yuzey.Cam, 1, 10) == Karar.Yok && k.duvarSonrasi && k.canli, "sekip cama değen top oyunda değil");
            h += T.Dogru(k.Vurus(1) == Karar.Yok, "duvar çıkışı vuruşu geçersiz sayıldı");
            h += T.Dogru(Te(Yuzey.Cam, 1, 10) == Karar.Yok, "kendi camından geçirmek serbest olmalı");
            h += T.Dogru(Te(Yuzey.Zemin, 0, -4) == Karar.Yok && Te(Yuzey.Tel, -5, -3) == Karar.Yok && Te(Yuzey.Zemin, 0, -2) == Karar.Sayi && k.kazanan == 1, "sekme + tel + sekme sayı değil");
            Ralli(1); h += T.Dogru(Te(Yuzey.Tel, 5, 4) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.KendiTeli, "kendi teli serbest sayıldı");
            Ralli(0); h += T.Dogru(Te(Yuzey.File, 0, -.1f) == Karar.Yok && Te(Yuzey.Zemin, 0, -.5f) == Karar.Sayi && k.kazanan == 1 && k.neden == Neden.File, "fileye takılan top");
            Ralli(0); h += T.Dogru(Te(Yuzey.Bant, 0, 0) == Karar.Yok && Te(Yuzey.Zemin, 0, 1) == Karar.Yok && k.canli, "ralide bant topu oyunda değil");
            Ralli(0); Te(Yuzey.Zemin, 0, 3); h += T.Dogru(Te(Yuzey.Disari, 0, 10.2f) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.DisariCikti, "x4 vuranın sayısı değil");
            Ralli(0); h += T.Dogru(Te(Yuzey.Disari, 0, 10.2f) == Karar.Sayi && k.kazanan == 1, "sekmeden dışarı çıkan aut değil");
            Ralli(0); Te(Yuzey.Zemin, 0, 1); h += T.Dogru(Te(Yuzey.Zemin, 0, -1) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.GeriDondu, "geri dönen top");
            Ralli(0); h += T.Dogru(k.Vurus(0) == Karar.Sayi && k.kazanan == 1, "aynı çift üst üste vurdu");
            Ralli(0); h += T.Dogru(k.Vurus(1) == Karar.Yok && k.canli, "ralide vole serbest olmalı");

            // Servis (taraf 0, sağdan → hedef kutu x < 0, y 0..6,95)
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, -2, 4) == Karar.Yok && k.canli, "geçerli servis");
            h += T.Dogru(Te(Yuzey.Cam, -5, 9) == Karar.Yok, "servis sekip cama değebilir");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, 2, 4) == Karar.ServisHata && k.neden == Neden.ServisKutu, "yanlış kutu hata değil");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, -2, 7.5f) == Karar.ServisHata, "uzun servis hata değil");
            k.ServisBasla(0, false); h += T.Dogru(Te(Yuzey.Zemin, 2, 4) == Karar.Yok, "soldan servis sağ kutu (x > 0)");
            k.ServisBasla(1, true); h += T.Dogru(Te(Yuzey.Zemin, 2, -4) == Karar.Yok, "taraf 1 sağdan → x > 0, y < 0");
            k.ServisBasla(1, true); h += T.Dogru(Te(Yuzey.Zemin, -2, -4) == Karar.ServisHata, "taraf 1 yanlış kutu");
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -4, 5); h += T.Dogru(Te(Yuzey.Tel, -5, 5.5f) == Karar.ServisHata && k.neden == Neden.ServisTel, "servis sekip tele değdi");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); h += T.Dogru(Te(Yuzey.Zemin, -2, 3) == Karar.Let, "file servisi let değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); h += T.Dogru(Te(Yuzey.Zemin, 2, 3) == Karar.ServisHata, "file + yanlış kutu hata");
            k.ServisBasla(0, true); Te(Yuzey.File, 0, -.1f); h += T.Dogru(Te(Yuzey.Zemin, 0, -.5f) == Karar.ServisHata, "fileye takılan servis");
            k.ServisBasla(0, true); h += T.Dogru(k.Vurus(1) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.ServisVole, "servis vole karşılandı");
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -2, 4); h += T.Dogru(Te(Yuzey.Zemin, -2, 7) == Karar.Sayi && k.kazanan == 0, "as");
            h += T.Dogru(Te(Yuzey.Zemin, 0, 0) == Karar.Yok && k.Vurus(1) == Karar.Yok, "sayı bittikten sonra olay işlendi");
            return h;
        }
    }
}
