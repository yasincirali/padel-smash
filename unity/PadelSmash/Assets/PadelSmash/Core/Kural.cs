// Ralli hakemi: topun temaslarını ve vuruşları sırayla alır, sayıyı / servis hatasını / let'i söyler (FIP kuralları).
// Skor.cs yalnız "sayıyı kim aldı" bilir; iki servis hakkı Mac'ta tutulur. Burası durum makinesidir, tahsisat yok.
// Padelin çekirdek kuralı: top önce rakip ZEMİNE sekmeli; sektikten sonra cam ve tel oyundadır. Kendi camına vurup
// karşıya geçirmek serbest, kendi teline değdirmek değil. Sektikten sonra duvarların üstünden çıkan top (x3 / x4) vuranın sayısıdır.
// Kaynak (2026-12-10 denetimi): FIP Rules of Padel, 01.01.2026. Madde başlıkları PDF'in içindekiler tablosundan doğrulandı
// (Rule 7 servis hatası, Rule 8 servisin karşılanması, Rule 9 tekrar / "let" ve file servisi, Rule 13 sayı kaybı,
// Rule 14 geçerli dönüş, Rule 16 izinli kort dışı oyun); metinler ikincil özetlerden, PDF ağ izni olmadığı için okunamadı.
// 2026-12-12 (yasin "kuralları da okuyup buna göre davranmanı istiyorum"; kurallar-denetim.md 2.1): topun oyuncuya değmesi artık
// modelli (OyuncuTemas, Mac gövde silindirini denetler). Modellenmeyenler: oyuncunun fileye/rakip sahaya değmesi, raket düşürme,
// ayak hatası, kort dışından geri vuruş (Rule 16: oyun kapalı kortta sayılır, sekip dışarı çıkan top vuranın).
using System;

namespace PadelSmash.Core
{
    public enum Karar { Yok, Sayi, ServisHata, Let }
    // Sıra yalnız sona eklenir: değer float olarak olay kuyruğuna ve kayda gider.
    public enum Neden { Yok, CiftSekme, File, Aut, DuvarDogrudan, KendiTeli, KendiZemini, DisariCikti, GeriDondu, CiftVurus, ServisVole, ServisKutu, ServisTel, ServisFile, FileUstu, TopOyuncuya }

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
        // FIP Rule 9: fileye değip doğru kutuya düşen servis, ikinci sekmeden önce tele değmezse tekrarlanır; tele değerse hata.
        // Bu yüzden let kararı ilk sekmede verilemez, beklenir (letBekle). letErtele kapalıyken eski davranış: let ilk sekmede
        // verilir (file + kutu + tel hatası let sayılır).
        // 2026-12-12 (denetim madde 5): varsayılan true. Eskiden false idi ve yalnız Mac açıyordu; Mac dışı kullanım (test, araç,
        // ileride tenis ortak paketi) file + kutu + tel servisini yanlışlıkla let sayıyordu. Eski davranış yalnız açıkça false ile.
        public bool letErtele = true;
        public bool letBekle;

        public void ServisBasla(int taraf, bool sagdan) { vuran = taraf; servis = true; servisSagdan = sagdan; Sifir(); canli = true; }

        public void Kopyala(Kural h) { h.vuran = vuran; h.servis = servis; h.servisSagdan = servisSagdan; h.sek = sek; h.fileDegdi = fileDegdi; h.gecti = gecti; h.duvarSonrasi = duvarSonrasi; h.kazanan = kazanan; h.neden = neden; h.canli = canli; h.letErtele = letErtele; h.letBekle = letBekle; }

        void Sifir() { letBekle = false; sek = 0; fileDegdi = false; gecti = false; duvarSonrasi = false; kazanan = -1; neden = Neden.Yok; }

        // Raket teması. vole = top bu tarafta henüz sekmedi.
        public Karar Vurus(int taraf)
        {
            if (!canli) return Karar.Yok;
            if (taraf == vuran) return Bitir(1 - taraf, Neden.CiftVurus);              // Rule 13: aynı çift üst üste / iki kez vuramaz
            if (servis && sek == 0)
            {   // Rule 8: servis sekmeden karşılanamaz; sekmeden karşılayana değen servis servisçinin sayısı (Rule 13).
                // Rule 9: fileye değmiş servis karşılayana sekmeden değerse tekrar.
                if (fileDegdi) return LetVer();
                return Bitir(vuran, Neden.ServisVole);
            }
            if (letBekle) return LetVer();                                            // Rule 9: file servisi kutuda sekti, telsiz karşılandı
            vuran = taraf; servis = false; Sifir();
            return Karar.Yok;
        }

        // Konumlu raket teması: y = topun vuruş anındaki boyu. Rule 13: top fileyi geçmeden (rakip yarıda) vurulamaz. İstisna:
        // kendi zemininde sekip dönüşle/rüzgârla geri dönen top fileye değmeden file üstünden oynanabilir (sek >= 1).
        public Karar Vurus(int taraf, float y)
        {
            if (canli && taraf != vuran && Kort.TarafOf(y) != taraf && sek == 0) return Bitir(vuran, Neden.FileUstu);
            return Vurus(taraf);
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
                        if (sek >= 1) return letBekle ? LetVer() : Bitir(vuran, Neden.GeriDondu);   // karşıda sekip vurulmadan geri döndü (Rule 14)
                        return servis ? Hata(fileDegdi ? Neden.ServisFile : Neden.KendiZemini) : Bitir(1 - vuran, fileDegdi ? Neden.File : Neden.KendiZemini);
                    }
                    gecti = true; sek++;
                    if (sek == 1)
                    {
                        if (servis && !Kort.ServisKutusunda(vuran, servisSagdan, t.x, t.y, Top.R)) return Hata(Neden.ServisKutu);
                        if (servis && fileDegdi)
                        {   // Rule 9: fileye değip kutuya düşen servis tekrarlanır, ama ikinci sekmeden önce tele değmezse.
                            if (!letErtele) return LetVer();
                            letBekle = true; return Karar.Yok;
                        }
                        return Karar.Yok;
                    }
                    return letBekle ? LetVer() : Bitir(vuran, Neden.CiftSekme);
                case Yuzey.Cam:
                    if (kendi) { if (gecti || sek > 0) return Karar.Yok; return servis ? Hata(Neden.DuvarDogrudan) : Karar.Yok; }   // kendi camından geçirmek serbest (serviste değil)
                    gecti = true;
                    if (sek == 0) return servis ? Hata(Neden.DuvarDogrudan) : Bitir(1 - vuran, Neden.DuvarDogrudan);   // Rule 13: sekmeden rakip cam
                    duvarSonrasi = true; return Karar.Yok;                              // Rule 7/14: sektikten sonra cam oyunda (serviste de)
                case Yuzey.Tel:
                    if (kendi) { if (sek > 0) return Karar.Yok; return servis ? Hata(Neden.KendiTeli) : Bitir(1 - vuran, Neden.KendiTeli); }   // Rule 14: kendi teli kayıp
                    gecti = true;
                    if (sek == 0) return servis ? Hata(Neden.DuvarDogrudan) : Bitir(1 - vuran, Neden.DuvarDogrudan);
                    if (servis) return Hata(Neden.ServisTel);                           // Rule 7: servis sekip tele değerse hata (file servisinde de, Rule 9)
                    duvarSonrasi = true; return Karar.Yok;
                case Yuzey.Disari:
                    if (sek == 0) return servis ? Hata(Neden.Aut) : Bitir(1 - vuran, Neden.Aut);    // Rule 13: sekmeden kort dışı
                    if (letBekle) return LetVer();
                    return Bitir(vuran, Neden.DisariCikti);                             // x3 / x4: sekip kort dışına çıktı (Rule 16 modellenmez: dönüş yok)
            }
            return Karar.Yok;
        }

        // Top bir oyuncunun gövdesine/giysisine değdi (raket değil; 2026-12-12, FIP Rule 13 "Point Lost", S5; Rule 7 / 9 servis).
        // oyuncuTaraf: değen oyuncunun tarafı. Raket önceliği Mac'tadır: aynı adımda vuruş olabiliyorsa bu çağrılmaz.
        //  - Ralli: değen oyuncunun çifti kaybeder. Rakibin topu bize değdi → biz; kendi vuruşumuz kendimize/ortağa değdi → biz
        //    (iki durum da "1 − değenin tarafı" kazanır). Sekmeden önce de sonra da.
        //  - Servis: servisçinin ortağına (servisçi tarafı) değen servis servis hatasıdır (Rule 7), sayı değil. Karşılayan çifte
        //    değen servis servisçinin sayısıdır (Rule 8/13), ama fileye değmiş servis sekmeden ya da kutuda sekip let beklerken
        //    karşı çifte değerse tekrar (Rule 9: "net + oyuncuya değme" tenisteki gibi let).
        public Karar OyuncuTemas(int oyuncuTaraf)
        {
            if (!canli || (oyuncuTaraf != 0 && oyuncuTaraf != 1)) return Karar.Yok;
            if (servis)
            {
                if (oyuncuTaraf == vuran) return Hata(Neden.TopOyuncuya);
                if (fileDegdi && (sek == 0 || letBekle)) return LetVer();
                return Bitir(vuran, Neden.TopOyuncuya);
            }
            return Bitir(1 - oyuncuTaraf, Neden.TopOyuncuya);
        }

        Karar LetVer() { canli = false; neden = Neden.Yok; return Karar.Let; }

        Karar Bitir(int k, Neden n) { canli = false; kazanan = k; neden = n; return Karar.Sayi; }
        Karar Hata(Neden n) { canli = false; neden = n; return Karar.ServisHata; }
    }
}
