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
            // 2026-12-12 (kural denetimi madde 5): file servisi kararı varsayılanda ertelenir (Mac dışı kullanım da Rule 9'a uyar).
            h += T.Dogru(new Kural().letErtele, "letErtele varsayılanı true değil");
            k.letErtele = false;   // aşağıdaki eski satırlar ertelenmemiş let yolunu ölçer (ertelenmiş yol en altta)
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

            // 2026-12-10 FIP denetimi: her satır bir madde (Rule numarası yanında).
            // Rule 7: çizgiye düşen servis iyi (orta çizgi ve servis çizgisi kutuya dahil), çizginin gerisi hata.
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, .02f, 4) == Karar.Yok && k.canli, "orta çizgiye düşen servis iyi");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, -2, Kort.SERVIS_CIZGI + .02f) == Karar.Yok, "servis çizgisine düşen servis iyi");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Zemin, -2, Kort.SERVIS_CIZGI + .06f) == Karar.ServisHata && k.neden == Neden.ServisKutu, "servis çizgisinin gerisi hata değil");
            // Rule 7: kutuya sekip yan cama, sonra tele değen servis hata; sekip arka cama değen servis oyunda.
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -4, 5); h += T.Dogru(Te(Yuzey.Cam, -5, 8.5f) == Karar.Yok && Te(Yuzey.Tel, -5, 7) == Karar.ServisHata && k.neden == Neden.ServisTel, "servis cam + tel hata değil");
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -2, 6); h += T.Dogru(Te(Yuzey.Cam, -2, 10) == Karar.Yok && k.duvarSonrasi && k.canli, "servis arka cam oyunda değil");
            // Rule 7 / 13: servis sekmeden önce kendi camına, rakip camına, rakip teline ya da dışarı giderse hata.
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Cam, 2, -10) == Karar.ServisHata, "servis kendi camına hata değil");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Cam, -5, 4) == Karar.ServisHata && k.neden == Neden.DuvarDogrudan, "servis doğrudan yan cama hata değil");
            k.ServisBasla(0, true); h += T.Dogru(Te(Yuzey.Tel, -5, 3) == Karar.ServisHata, "servis doğrudan tele hata değil");
            // Sekip duvarın üstünden çıkan servis servisçinin sayısı (kort dışı dönüş modellenmez, Rule 16).
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -3, 6); h += T.Dogru(Te(Yuzey.Disari, -3, 10.2f) == Karar.Sayi && k.kazanan == 0, "sekip dışarı çıkan servis");
            // Rule 8 / 13: servis karşılayana sekmeden değerse servisçinin sayısı; Rule 9: fileye değmişse tekrar.
            k.ServisBasla(1, true); h += T.Dogru(k.Vurus(0) == Karar.Sayi && k.kazanan == 1, "taraf 1 servisi vole karşılandı");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); h += T.Dogru(k.Vurus(1) == Karar.Let, "file servisi sekmeden karşılayana değdi: let değil");
            // Rule 14: kendi camından geçirmek serbest; kendi camından sonra kendi zemini ya da doğrudan rakip camı kayıp.
            Ralli(0); h += T.Dogru(Te(Yuzey.Cam, 0, -10) == Karar.Yok && Te(Yuzey.Zemin, 0, 5) == Karar.Yok && k.canli, "kendi camından karşıya geçen top oyunda değil");
            Ralli(0); Te(Yuzey.Cam, 0, -10); h += T.Dogru(Te(Yuzey.Zemin, 0, -5) == Karar.Sayi && k.kazanan == 1 && k.neden == Neden.KendiZemini, "kendi camı + kendi zemini kayıp değil");
            Ralli(0); Te(Yuzey.Cam, 0, -10); h += T.Dogru(Te(Yuzey.Cam, 1, 10) == Karar.Sayi && k.kazanan == 1, "kendi camı + doğrudan rakip camı aut değil");
            Ralli(0); Te(Yuzey.Cam, -5, -9); h += T.Dogru(Te(Yuzey.Tel, -5, -5) == Karar.Sayi && k.neden == Neden.KendiTeli, "kendi camı + kendi teli kayıp değil");
            // Rule 14: sektikten sonra cam/tel sınırsız; ikinci sekmeden önce vurulursa ralli sürer.
            Ralli(0); Te(Yuzey.Zemin, 3, 8); h += T.Dogru(Te(Yuzey.Cam, 5, 9) == Karar.Yok && Te(Yuzey.Cam, 3, 10) == Karar.Yok && Te(Yuzey.Tel, 5, 7) == Karar.Yok && k.Vurus(1) == Karar.Yok && k.canli, "sekme + cam + cam + tel + vuruş");
            // Rule 13: top fileyi geçmeden (vuranın yarısında) vurulamaz; kendi zemininde sekip geri dönen top file üstünden oynanır.
            Ralli(0); h += T.Dogru(k.Vurus(1, -.3f) == Karar.Sayi && k.kazanan == 0 && k.neden == Neden.FileUstu, "fileyi geçmeden vurulan top");
            Ralli(0); h += T.Dogru(k.Vurus(1, .5f) == Karar.Yok && k.canli && k.vuran == 1, "kendi yarısında konumlu vole");
            Ralli(0); Te(Yuzey.Zemin, 0, .8f); h += T.Dogru(k.Vurus(1, -.2f) == Karar.Yok && k.canli, "sekip geri dönen top file üstünden oynanır");

            // Rule 9 (ertelenmiş let): file servisi kutuya düşer, ikinci sekmeden önce tele değerse hata, değmezse tekrar.
            k.letErtele = true;
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); h += T.Dogru(Te(Yuzey.Zemin, -3, 5) == Karar.Yok && k.letBekle && k.canli, "file servisi ilk sekmede karar verildi");
            h += T.Dogru(Te(Yuzey.Tel, -5, 6) == Karar.ServisHata && k.neden == Neden.ServisTel, "file + kutu + tel hata değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); Te(Yuzey.Zemin, -3, 5); h += T.Dogru(Te(Yuzey.Cam, -3, 10) == Karar.Yok && Te(Yuzey.Zemin, -3, 8) == Karar.Let, "file + kutu + cam + ikinci sekme let değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); Te(Yuzey.Zemin, -3, 5); h += T.Dogru(k.Vurus(1) == Karar.Let && !k.canli, "file servisi karşılandı: let değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); Te(Yuzey.Zemin, -3, 6); h += T.Dogru(Te(Yuzey.Disari, -3, 10.2f) == Karar.Let, "file servisi sekip dışarı: let değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); Te(Yuzey.Zemin, -3, 5);
            var kk = new Kural(); k.Kopyala(kk); h += T.Dogru(kk.letBekle && kk.letErtele, "Kopyala let bekleyişini taşımadı");
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -3, 5); h += T.Dogru(!k.letBekle && k.Vurus(1) == Karar.Yok && k.canli, "fileye değmeyen servis bekletildi");
            // 2026-12-12 topun oyuncuya değmesi (FIP Rule 13; Rule 7 / 9 servis). OyuncuTemas(değenin tarafı).
            k.letErtele = true;
            Ralli(1); h += T.Dogru(k.OyuncuTemas(0) == Karar.Sayi && k.kazanan == 1 && k.neden == Neden.TopOyuncuya, "rakip topu bize değdi: sayı rakibin değil");
            Ralli(0); h += T.Dogru(k.OyuncuTemas(0) == Karar.Sayi && k.kazanan == 1 && k.neden == Neden.TopOyuncuya, "kendi topumuz ortağa değdi: sayı rakibin değil");
            Ralli(0); Te(Yuzey.Zemin, 1, 5); h += T.Dogru(k.OyuncuTemas(1) == Karar.Sayi && k.kazanan == 0, "sekip rakibe değen top vuranın sayısı değil");
            k.ServisBasla(0, true); h += T.Dogru(k.OyuncuTemas(0) == Karar.ServisHata && k.neden == Neden.TopOyuncuya, "servisçinin ortağına değen servis hata değil");
            k.ServisBasla(0, true); h += T.Dogru(k.OyuncuTemas(1) == Karar.Sayi && k.kazanan == 0, "karşılayana sekmeden değen servis servisçinin değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); h += T.Dogru(k.OyuncuTemas(1) == Karar.Let, "file servisi karşılayana değdi: let değil");
            k.ServisBasla(0, true); Te(Yuzey.Bant, 0, 0); Te(Yuzey.Zemin, -3, 5); h += T.Dogru(k.OyuncuTemas(1) == Karar.Let, "file servisi kutuda sekip oyuncuya değdi: let değil");
            k.ServisBasla(0, true); Te(Yuzey.Zemin, -3, 5); h += T.Dogru(k.OyuncuTemas(1) == Karar.Sayi && k.kazanan == 0, "kutuda sekip karşı çifte değen servis");
            h += T.Dogru(k.OyuncuTemas(0) == Karar.Yok, "sayı bittikten sonra gövde teması işlendi");
            return h;
        }
    }
}
