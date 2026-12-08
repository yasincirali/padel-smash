// Ralli hakemi: topun temaslarını ve vuruşları sırayla alır, sayıyı / servis hatasını / let'i söyler (FIP kuralları).
// Skor.cs yalnız "sayıyı kim aldı" bilir; iki servis hakkı Mac'ta tutulur. Burası durum makinesidir, tahsisat yok.
// Padelin çekirdek kuralı: top önce rakip ZEMİNE sekmeli; sektikten sonra cam ve tel oyundadır. Kendi camına vurup
// karşıya geçirmek serbest, kendi teline değdirmek değil. Sektikten sonra duvarların üstünden çıkan top (x3 / x4) vuranın sayısıdır.
using System;

namespace PadelSmash.Core
{
    public enum Karar { Yok, Sayi, ServisHata, Let }
    public enum Neden { Yok, CiftSekme, File, Aut, DuvarDogrudan, KendiTeli, KendiZemini, DisariCikti, GeriDondu, CiftVurus, ServisVole, ServisKutu, ServisTel, ServisFile }

    public class Kural
    {
        public int vuran = -1;            // son vuran taraf
        public bool servis;               // son vuruş servis mi
        public bool servisSagdan;
        public int sek;                   // son vuruştan beri karşı zeminde sekme sayısı
        public bool fileDegdi;            // bu vuruşta top file/banda değdi (servis let'i için)
        public bool gecti;                // top fileyi karşıya geçti (kendi camı yalnız geçmeden önce olur)
        public bool duvarSonrasi;         // karşıda sektikten sonra cam/tel gördü (istatistik ve vuruş adı: "duvar çıkışı")
        public int kazanan = -1; public Neden neden;
        public bool canli;

        public void ServisBasla(int taraf, bool sagdan) { vuran = taraf; servis = true; servisSagdan = sagdan; Sifir(); canli = true; }

        public void Kopyala(Kural h) { h.vuran = vuran; h.servis = servis; h.servisSagdan = servisSagdan; h.sek = sek; h.fileDegdi = fileDegdi; h.gecti = gecti; h.duvarSonrasi = duvarSonrasi; h.kazanan = kazanan; h.neden = neden; h.canli = canli; }

        void Sifir() { sek = 0; fileDegdi = false; gecti = false; duvarSonrasi = false; kazanan = -1; neden = Neden.Yok; }

        // Raket teması. vole = top bu tarafta henüz sekmedi.
        public Karar Vurus(int taraf)
        {
            if (!canli) return Karar.Yok;
            if (taraf == vuran) return Bitir(1 - taraf, Neden.CiftVurus);              // aynı çift üst üste vuramaz
            if (servis && sek == 0) return Bitir(vuran, Neden.ServisVole);             // servis karşılanmadan önce sekmeli
            vuran = taraf; servis = false; Sifir();
            return Karar.Yok;
        }

        public Karar TemasAl(ref Temas t)
        {
            if (!canli) return Karar.Yok;
            int yan = Kort.TarafOf(t.y); bool kendi = yan == vuran;
            switch (t.yuzey)
            {
                case Yuzey.Bant: fileDegdi = true; return Karar.Yok;
                case Yuzey.File: fileDegdi = true; return Karar.Yok;                    // sonucu düşeceği zemin belirler
                case Yuzey.Zemin:
                    if (kendi)
                    {
                        if (sek >= 1) return Bitir(vuran, Neden.GeriDondu);            // karşıda sekip vurulmadan geri döndü
                        return servis ? Hata(fileDegdi ? Neden.ServisFile : Neden.KendiZemini) : Bitir(1 - vuran, fileDegdi ? Neden.File : Neden.KendiZemini);
                    }
                    gecti = true; sek++;
                    if (sek == 1)
                    {
                        if (servis && !Kort.ServisKutusunda(vuran, servisSagdan, t.x, t.y, Top.R)) return Hata(Neden.ServisKutu);
                        if (servis && fileDegdi) return LetVer();                        // fileye değip kutuya düşen servis tekrarlanır
                        return Karar.Yok;
                    }
                    return Bitir(vuran, Neden.CiftSekme);
                case Yuzey.Cam:
                    if (kendi) { if (gecti || sek > 0) return Karar.Yok; return servis ? Hata(Neden.DuvarDogrudan) : Karar.Yok; }   // kendi camından geçirmek serbest (serviste değil)
                    gecti = true;
                    if (sek == 0) return servis ? Hata(Neden.DuvarDogrudan) : Bitir(1 - vuran, Neden.DuvarDogrudan);
                    duvarSonrasi = true; return Karar.Yok;
                case Yuzey.Tel:
                    if (kendi) { if (sek > 0) return Karar.Yok; return servis ? Hata(Neden.KendiTeli) : Bitir(1 - vuran, Neden.KendiTeli); }
                    gecti = true;
                    if (sek == 0) return servis ? Hata(Neden.DuvarDogrudan) : Bitir(1 - vuran, Neden.DuvarDogrudan);
                    if (servis) return Hata(Neden.ServisTel);                           // servis sekip tele değerse hata
                    duvarSonrasi = true; return Karar.Yok;
                case Yuzey.Disari:
                    if (sek == 0) return servis ? Hata(Neden.Aut) : Bitir(1 - vuran, Neden.Aut);
                    return Bitir(vuran, Neden.DisariCikti);                             // x3 / x4: sekip kort dışına çıktı
            }
            return Karar.Yok;
        }

        Karar LetVer() { canli = false; neden = Neden.Yok; return Karar.Let; }

        Karar Bitir(int k, Neden n) { canli = false; kazanan = k; neden = n; return Karar.Sayi; }
        Karar Hata(Neden n) { canli = false; neden = n; return Karar.ServisHata; }
    }
}
