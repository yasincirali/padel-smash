// Skor motorunun testleri (Core/Skor.cs). Beklenen değerler kuralın kendisinden elle türetildi, kod kopyalanmadı.
// Her alt test hata sayısı döner; Kos() toplamı verir. Fuzz sabit tohumlu LCG ile tekrarlanabilir.
using System;
using PadelSmash.Core;

namespace PadelSmash.Test
{
    public static class SkorTest
    {
        public static int Kos()
        {
            return SevgiOyunu() + Deuce() + AltinNokta() + SetAltiDort() + TieBreakYediBes()
                + TieBreakDokuzYedi() + ServisSirasi() + SuperTieBreak() + KisaFormat()
                + NoktaBayraklari() + YildizPuan() + TarafDegisSetArasi() + SuperTieBreakSira() + Fuzz();
        }

        private static Olay Puanla(Skor s, params int[] taraflar)
        {
            Olay o = Olay.Yok;
            for (int i = 0; i < taraflar.Length; i++) o |= s.SayiVer(taraflar[i]);
            return o;
        }

        private static Olay Oyun(Skor s, int t) { return Puanla(s, t, t, t, t); }
        private static bool Var(Olay o, Olay f) { return (o & f) == f; }

        // Oyunları sırayla oynar; hep taraf 0 kazanır hariç verilen sıra.
        private static void Oyunla(Skor s, params int[] kazananlar)
        {
            for (int i = 0; i < kazananlar.Length; i++) Oyun(s, kazananlar[i]);
        }

        private static int SevgiOyunu()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            int h = T.Dogru(s.SayiVer(0) == Olay.Sayi, "ilk puan yalnız Sayi bayrağı");
            Puanla(s, 0, 0);
            h += T.Dogru(s.EkranIndeksi(0) == 3, "3. puanda 40 göstergesi");
            Olay f = s.SayiVer(0);
            h += T.Dogru(Var(f, Olay.Oyun | Olay.TarafDegis | Olay.ServisDegis), "oyun sonu bayrakları (1 oyun = tek toplam)");
            h += T.Dogru(s.SetOyunu(0) == 1 && s.PuanHam(0) == 0 && s.PuanHam(1) == 0, "oyun sayımı ve puan sıfırlama");
            h += T.Dogru(s.OlayTaraf == 0, "oyunu kazanan taraf");
            h += T.Dogru(s.ServisciTaraf == 1 && s.ServisciOyuncu == 0, "ikinci oyunda servis karşı tarafa geçti");
            h += T.Dogru(s.ServisSagdan, "yeni oyun sağ kutudan servisle başlar");
            return h;
        }

        private static int Deuce()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);   // altinPuan kapalı: avantaj var
            Puanla(s, 0, 0, 0, 1, 1, 1);    // 40-40
            int h = T.Dogru(s.EkranIndeksi(0) == 3 && s.EkranIndeksi(1) == 3, "deuce 40-40");
            h += T.Dogru(s.OyunNoktaMaske == 0, "deuce'da kimsenin oyun noktası yok");
            Olay f = s.SayiVer(0);
            h += T.Dogru(!Var(f, Olay.AltinPuan) && !Var(f, Olay.Oyun), "avantajlı oyunda altın puan yok, oyun bitmez");
            h += T.Dogru(s.EkranIndeksi(0) == 4 && s.EkranIndeksi(1) == 3, "avantaj göstergesi (Av / 40)");
            h += T.Dogru(s.OyunNoktaMaske == 1, "avantajlı taraf bir sonraki puanla oyunu alır");
            s.SayiVer(1);
            h += T.Dogru(s.EkranIndeksi(0) == 3 && s.EkranIndeksi(1) == 3 && s.OyunNoktaMaske == 0, "avantaj geri alındı: deuce");
            s.SayiVer(1);
            h += T.Dogru(s.EkranIndeksi(1) == 4 && s.OyunNoktaMaske == 2, "karşı taraf avantaj aldı");
            f = s.SayiVer(1);
            h += T.Dogru(Var(f, Olay.Oyun) && s.OlayTaraf == 1 && s.SetOyunu(1) == 1, "iki fark ile oyun");
            return h;
        }

        private static int AltinNokta()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar { altinPuan = true }, 0);
            Puanla(s, 0, 0, 0, 1, 1);       // 40-30
            Olay f = s.SayiVer(1);          // 40-40 => altın puan
            int h = T.Dogru(Var(f, Olay.AltinPuan), "40-40'ta altın puan bayrağı");
            h += T.Dogru(s.OyunNoktaMaske == 3, "altın puanda iki taraf da oyunu alabilir");
            f = s.SayiVer(0);
            h += T.Dogru(Var(f, Olay.Oyun) && !Var(f, Olay.AltinPuan) && s.OlayTaraf == 0 && s.SetOyunu(0) == 1, "altın puan ilk gelen oyunu alır, avantaj yok");
            return h;
        }

        // 6-4 set; 9. oyun (toplam tek) taraf değişimi, 10. oyun (6-4) set bitişi ve taraf değişimi yok.
        private static int SetAltiDort()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            int[] sira = { 0, 1, 0, 1, 0, 1, 0, 1, 0, 0 };
            Olay dokuz = Olay.Yok, son = Olay.Yok;
            for (int g = 0; g < sira.Length; g++)
            {
                Olay f = Oyun(s, sira[g]);
                if (g == 8) dokuz = f;
                if (g == 9) son = f;
            }
            int h = T.Dogru(Var(dokuz, Olay.TarafDegis) && !Var(dokuz, Olay.Set), "9. oyun: taraf değişir, set bitmez");
            h += T.Dogru(Var(son, Olay.Set | Olay.Oyun) && !Var(son, Olay.TarafDegis), "6-4 set, toplam 10 oyun: taraf değişmez");
            h += T.Dogru(s.SetKazanilan(0) == 1 && s.TamamlananSet == 1 && s.SetOyunu(0) == 0 && s.SetOyunu(1) == 0, "set sayımı sıfırlandı");
            h += T.Dogru(s.SetSkoru(0, 0) == 6 && s.SetSkoru(1, 0) == 4, "set skoru 6-4");
            h += T.Dogru(!s.MacBitti && !s.TieBreakMi, "maç sürüyor, tie-break yok");
            return h;
        }

        // 6-6 => tie-break. Servis 1-2-2: P0 1 puan, sonra iki puanlık pozisyonlar. 6. puanda taraf değişir. 7-5 => set 7-6.
        private static int TieBreakYediBes()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            Olay on11 = Olay.Yok, on12 = Olay.Yok;
            for (int g = 0; g < 12; g++)
            {
                Olay f = Oyun(s, g % 2);
                if (g == 10) on11 = f;   // 11. oyun: toplam 11, taraf değişir
                if (g == 11) on12 = f;   // 12. oyun: 6-6, tie-break başlar
            }
            int h = T.Dogru(Var(on11, Olay.TarafDegis), "11. oyun sonunda taraf değişir");
            h += T.Dogru(Var(on12, Olay.TieBreakBasladi) && s.TieBreakMi, "6-6'da tie-break başlar");
            h += T.Dogru(s.ServisciTaraf == 0 && s.ServisciOyuncu == 0, "tie-break ilk servisi 0a");
            int[] sira = { 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 0 };
            Olay alti = Olay.Yok, son = Olay.Yok;
            for (int n = 0; n < sira.Length; n++)
            {
                int pos = ((n + 1) / 2) % 4;   // 0, 1,1, 2,2, 3,3, 0,0 ...
                h += T.Dogru(s.ServisciTaraf == pos % 2 && s.ServisciOyuncu == pos / 2, "tie-break servis, puan " + n);
                h += T.Dogru(s.ServisSagdan == (n % 2 == 0), "tie-break servis kutusu puan tekliğine göre, puan " + n);
                Olay f = s.SayiVer(sira[n]);
                if (n == 5) alti = f;
                if (n == 11) son = f;
                if (n == 9) h += T.Dogru(!Var(f, Olay.Set), "5-5'te tie-break bitmez");
            }
            h += T.Dogru(Var(alti, Olay.TarafDegis), "tie-break 6. puanda taraf değişir");
            h += T.Dogru(Var(son, Olay.Set | Olay.Oyun | Olay.TarafDegis), "7-5 tie-break: set biter, toplam 13 oyun tek");
            h += T.Dogru(s.SetSkoru(0, 0) == 7 && s.SetSkoru(1, 0) == 6, "tie-break seti 7-6 yazılır");
            h += T.Dogru(!s.TieBreakMi && s.OlayTaraf == 0, "tie-break bitti, kazanan 0");
            h += T.Dogru(s.ServisciTaraf == 1 && s.ServisciOyuncu == 0, "sonraki setin ilk servisi tie-break'i karşılayan tarafta (P0+1)");
            return h;
        }

        // Uzatılmış tie-break: 7-7 sonrası 9-7. Set skoru değişmez (7-6). Tie-break 6-6 puanda taraf değişimi.
        private static int TieBreakDokuzYedi()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            Oyunla(s, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1);  // 6-6
            Olay f6 = Olay.Yok, f12 = Olay.Yok;
            for (int i = 0; i < 14; i++)
            {
                Olay f = s.SayiVer(i % 2);   // 7-7
                if (i == 5) f6 = f;
                if (i == 11) f12 = f;
            }
            int h = T.Dogru(Var(f6, Olay.TarafDegis) && Var(f12, Olay.TarafDegis), "tie-break 6. ve 12. puanda taraf değişir");
            h += T.Dogru(!s.MacBitti && s.TieBreakPuan(0) == 7 && s.TieBreakPuan(1) == 7, "7-7 tie-break sürer");
            Olay f8 = s.SayiVer(0);
            h += T.Dogru(!Var(f8, Olay.Set), "8-7 henüz bitmez (2 fark yok)");
            Olay f9 = s.SayiVer(0);
            h += T.Dogru(Var(f9, Olay.Set) && s.SetSkoru(0, 0) == 7 && s.SetSkoru(1, 0) == 6, "9-7 tie-break; set 7-6");
            h += T.Dogru(s.ServisciTaraf == 1 && s.ServisciOyuncu == 0, "tie-break sonrası sıradaki set servisi");
            return h;
        }

        // Çiftlerde servis sırası S0a, S1a, S0b, S1b; her oyunda pozisyon bir ilerler. Tekler: taraf alternasyonu.
        private static int ServisSirasi()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            int h = 0;
            for (int k = 0; k < 5; k++)
            {
                int pos = k % 4;
                h += T.Dogru(s.ServisciTaraf == pos % 2 && s.ServisciOyuncu == pos / 2, "çift servis sırası, oyun " + k);
                Olay f = Oyun(s, 0);
                h += T.Dogru(Var(f, Olay.ServisDegis), "oyun sonu servis değişti, oyun " + k);
            }
            var ilk1 = new Skor();
            ilk1.Sifirla(new SkorAyar(), 1);
            h += T.Dogru(ilk1.ServisciTaraf == 1 && ilk1.ServisciOyuncu == 0, "ilkServis=1: ilk servis taraf 1");
            var tekler = new Skor();
            tekler.Sifirla(new SkorAyar { ciftler = false }, 0);
            h += T.Dogru(tekler.ServisciTaraf == 0 && tekler.ServisciOyuncu == 0, "tekler ilk servis taraf 0");
            Oyun(tekler, 0);
            h += T.Dogru(tekler.ServisciTaraf == 1 && tekler.ServisciOyuncu == 0, "tekler her oyunda taraf değişir");
            Oyun(tekler, 0);
            h += T.Dogru(tekler.ServisciTaraf == 0, "tekler iki oyunda başa döner");
            return h;
        }

        // Süper tie-break belirleyici set: 6-0 + 0-6 sonrası hemen süper tie-break; 10-8 ile maç biter.
        private static int SuperTieBreak()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar { sonSetSuperTieBreak = true }, 0);
            Oyunla(s, 0, 0, 0, 0, 0, 0);
            int h = T.Dogru(s.SetKazanilan(0) == 1, "ilk set 6-0");
            Olay f6 = Olay.Yok;
            for (int g = 0; g < 6; g++) f6 = Oyun(s, 1);
            h += T.Dogru(Var(f6, Olay.Set | Olay.TieBreakBasladi) && s.SuperTieBreakMi && s.TieBreakMi, "belirleyici set süper tie-break");
            h += T.Dogru(s.SetOyunu(0) == 0 && s.SetOyunu(1) == 0, "süper tie-break'te oyun sayılmaz");
            for (int i = 0; i < 16; i++) Puanla(s, i % 2);   // 8-8
            h += T.Dogru(!s.MacBitti, "8-8 süper tie-break sürer");
            s.SayiVer(0);
            Olay son = s.SayiVer(0);
            h += T.Dogru(Var(son, Olay.Set | Olay.Mac) && s.MacBitti && s.MacKazanan == 0, "10-8 ile maç biter");
            h += T.Dogru(s.SetSkoru(0, 2) == 10 && s.SetSkoru(1, 2) == 8, "süper set skoru nokta sayısı 10-8");
            return h;
        }

        // Kısa format: tek set 4 oyun, 4-4 tie-break (7 puan). Set skoru 5-4. Maç bittikten sonra puan yok sayılır.
        private static int KisaFormat()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar { setOyun = 4, kazanilacakSet = 1 }, 0);
            Olay f8 = Olay.Yok;
            for (int g = 0; g < 8; g++) f8 = Oyun(s, g % 2);
            int h = T.Dogru(Var(f8, Olay.TieBreakBasladi) && s.TieBreakMi, "4-4'te tie-break");
            int[] sira = { 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 0 };
            Olay son = Olay.Yok;
            for (int i = 0; i < sira.Length; i++) son = s.SayiVer(sira[i]);
            h += T.Dogru(Var(son, Olay.Set | Olay.Mac) && s.MacBitti && s.MacKazanan == 0, "kısa format: tek set maçı bitirir");
            h += T.Dogru(s.SetSkoru(0, 0) == 5 && s.SetSkoru(1, 0) == 4, "kısa set skoru 5-4 (tie-break)");
            Olay yok = s.SayiVer(1);
            h += T.Dogru(yok == Olay.Yok && s.MacBitti && s.TamamlananSet == 1 && s.SetKazanilan(0) == 1 && s.SetKazanilan(1) == 0, "maç bitince puan yok sayılır");
            return h;
        }

        // Nokta bayrakları: oyun, set, maç. Maskeler hangi tarafın bir sonraki puanla bitireceğini söyler.
        private static int NoktaBayraklari()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            Oyunla(s, 0, 0, 0, 0, 0);    // 5-0 oyun
            Olay f = Puanla(s, 0, 0, 0);  // 40-0: oyun noktası değil, set noktası
            int h = T.Dogru(Var(f, Olay.OyunSayisi | Olay.SetSayisi) && s.SetNoktaMaske == 1 && s.OyunNoktaMaske == 1, "5-0 setinde 40-0 set noktası");
            h += T.Dogru(s.MacNoktaMaske == 0 && !Var(f, Olay.MacSayisi), "ilk set: maç noktası yok");

            var m = new Skor();
            m.Sifirla(new SkorAyar(), 0);
            Oyunla(m, 0, 0, 0, 0, 0, 0);   // birinci set 0
            Oyunla(m, 0, 0, 0, 0, 0);      // ikinci set 5-0
            Olay g = Puanla(m, 0, 0, 0);
            h += T.Dogru(Var(g, Olay.MacSayisi | Olay.SetSayisi) && m.MacNoktaMaske == 1, "maç noktası: 1-0 set, 5-0 oyun, 40-0");

            var t = new Skor();
            t.Sifirla(new SkorAyar(), 0);
            Olay e = Puanla(t, 0, 1, 0, 1);         // 30-30: henüz oyun noktası yok
            h += T.Dogru(!Var(e, Olay.OyunSayisi) && t.OyunNoktaMaske == 0, "30-30'da oyun noktası yok");
            return h;
        }

        // Rastgele maç (sabit tohum): her maç biter, set skorları format için geçerli, kazanan doğru.
        // FIP Rule 1 (2026) Star Point: iki avantaj hakkı, üçüncü 40-40'ta tek karar puanı.
        private static int YildizPuan()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar { yildizPuan = true }, 0);
            Olay f = Puanla(s, 0, 0, 0, 1, 1, 1);   // 40-40 (1. deuce)
            int h = T.Dogru(!Var(f, Olay.AltinPuan) && !s.KararPuani && s.DeuceSayisi == 1, "Star Point: ilk 40-40 karar puanı değil");
            f = Puanla(s, 0, 1);                    // avantaj geri alındı: 2. deuce
            h += T.Dogru(!Var(f, Olay.AltinPuan | Olay.Oyun) && !s.KararPuani && s.DeuceSayisi == 2 && s.EkranIndeksi(0) == 3, "Star Point: ikinci 40-40 hâlâ avantajlı");
            f = s.SayiVer(1);
            h += T.Dogru(!Var(f, Olay.Oyun) && s.EkranIndeksi(1) == 4 && s.OyunNoktaMaske == 2, "Star Point: ikinci avantaj");
            f = s.SayiVer(0);                       // 3. deuce
            h += T.Dogru(Var(f, Olay.AltinPuan | Olay.YildizPuan) && s.KararPuani && s.DeuceSayisi == 3, "Star Point bayrağı üçüncü 40-40'ta");
            h += T.Dogru(s.OyunNoktaMaske == 3 && s.ServisSagdan, "Star Point'te iki taraf da oyun noktasında, varsayılan sağ kutu");
            f = s.SayiVer(1);
            h += T.Dogru(Var(f, Olay.Oyun) && s.OlayTaraf == 1 && s.SetOyunu(1) == 1, "Star Point tek puanla oyunu bitirir");
            var a = new Skor();
            a.Sifirla(new SkorAyar { yildizPuan = true }, 0);
            f = Puanla(a, 0, 0, 0, 1, 1, 1, 0, 0);
            h += T.Dogru(Var(f, Olay.Oyun) && a.OlayTaraf == 0, "Star Point: ilk avantaj kazanılırsa oyun biter");
            var b = new Skor();
            b.Sifirla(new SkorAyar { yildizPuan = true, altinPuan = true }, 0);
            f = Puanla(b, 0, 0, 0, 1, 1, 1);
            h += T.Dogru(Var(f, Olay.AltinPuan) && !Var(f, Olay.YildizPuan) && b.KararPuani, "altın puan Star Point'e baskın");
            var c = new Skor();
            c.Sifirla(new SkorAyar(), 0);
            Puanla(c, 0, 0, 0, 1, 1, 1, 0, 1, 0, 1);
            h += T.Dogru(!c.KararPuani && c.DeuceSayisi == 3, "avantajlı oyunda karar puanı yok");
            return h;
        }

        // Taraf değişimi set aralarında: 6-3 (toplam 9) sonunda ve yeni setin 1. oyunundan sonra; 6-4 (toplam 10) sonunda yok,
        // yeni setin 1. oyunundan sonra var. Servis dönüşü setler arasında kesilmez.
        private static int TarafDegisSetArasi()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar(), 0);
            Olay son = Olay.Yok;
            int[] sira = { 0, 1, 0, 1, 0, 1, 0, 0, 0 };
            for (int g = 0; g < sira.Length; g++) son = Oyun(s, sira[g]);
            int h = T.Dogru(Var(son, Olay.Set | Olay.TarafDegis), "6-3 set sonunda taraf değişir");
            h += T.Dogru(s.ServisciTaraf == 1 && s.ServisciOyuncu == 0, "servis dönüşü sete taşınır (9 oyun → pozisyon 1)");
            h += T.Dogru(Var(Oyun(s, 0), Olay.TarafDegis), "yeni setin 1. oyunu sonunda taraf değişir");
            var t = new Skor();
            t.Sifirla(new SkorAyar(), 0);
            int[] sira2 = { 0, 1, 0, 1, 0, 1, 0, 1, 0, 0 };
            for (int g = 0; g < sira2.Length; g++) son = Oyun(t, sira2[g]);
            h += T.Dogru(!Var(son, Olay.TarafDegis), "6-4 set sonunda değişim yok");
            h += T.Dogru(Var(Oyun(t, 1), Olay.TarafDegis) && !Var(Oyun(t, 1), Olay.TarafDegis), "6-4 sonrası 1. oyunda değişir, 2. oyunda değişmez");
            return h;
        }

        // Süper tie-break: servis 1-2-2 dönüşü ve her 6 puanda taraf değişimi.
        private static int SuperTieBreakSira()
        {
            var s = new Skor();
            s.Sifirla(new SkorAyar { kazanilacakSet = 1, sonSetSuperTieBreak = true }, 0);
            int h = T.Dogru(s.SuperTieBreakMi && s.ServisciTaraf == 0 && s.ServisciOyuncu == 0 && s.ServisSagdan, "tek setlik süper tie-break 0a sağdan başlar");
            for (int n = 0; n < 12; n++)
            {
                int pos = ((n + 1) / 2) % 4;
                h += T.Dogru(s.ServisciTaraf == pos % 2 && s.ServisciOyuncu == pos / 2, "süper tie-break servis sırası, puan " + n);
                Olay f = s.SayiVer(n % 2);
                h += T.Dogru(Var(f, Olay.TarafDegis) == ((n + 1) % 6 == 0), "süper tie-break taraf değişimi, puan " + n);
            }
            return h;
        }

        private static uint durum;
        private static int Rnd(int n) { durum = durum * 1664525u + 1013904223u; return (int)((durum >> 8) % (uint)n); }

        private static int Fuzz()
        {
            int h = 0;
            durum = 12345u;
            for (int m = 0; m < 2000; m++)
            {
                var a = new SkorAyar();
                a.ciftler = Rnd(2) == 0;
                a.altinPuan = Rnd(2) == 0;
                a.setOyun = Rnd(2) == 0 ? 4 : 6;
                a.kazanilacakSet = 1 + Rnd(3);
                a.tieBreak = Rnd(3) == 0 ? 0 : (Rnd(2) == 0 ? 5 : 7);
                a.sonSetSuperTieBreak = Rnd(2) == 0;
                a.superTieBreak = Rnd(2) == 0 ? 7 : 10;
                a.yildizPuan = Rnd(2) == 0;
                var s = new Skor();
                s.Sifirla(a, Rnd(2));
                int n = 0;
                while (!s.MacBitti && n < 20000) { s.SayiVer(Rnd(2)); n++; }
                h += T.Dogru(s.MacBitti, "maç bitmedi (maç " + m + ")");
                if (!s.MacBitti) continue;

                int k = a.kazanilacakSet, sets = s.TamamlananSet, kz = s.MacKazanan;
                h += T.Dogru(kz == 0 || kz == 1, "kazanan yok (maç " + m + ")");
                h += T.Dogru(sets >= k && sets <= 2 * k - 1, "set sayısı aralık dışı (maç " + m + ")");
                h += T.Dogru(s.SetKazanilan(kz) == k && s.SetKazanilan(1 - kz) < k, "set sayımı (maç " + m + ")");
                for (int i = 0; i < sets; i++)
                {
                    int w0 = s.SetSkoru(0, i), w1 = s.SetSkoru(1, i);
                    int w = w0 > w1 ? w0 : w1, l = w0 > w1 ? w1 : w0;
                    bool sup = a.sonSetSuperTieBreak && sets == 2 * k - 1 && i == sets - 1;
                    h += T.Dogru(SetGecerli(a, sup, w, l), "imkansız set skoru " + w0 + "-" + w1 + " (maç " + m + ")");
                }
                h += T.Dogru(s.SayiVer(0) == Olay.Yok && s.SayiVer(1) == Olay.Yok, "maç sonrası puan işlendi (maç " + m + ")");
            }
            return h;
        }

        // Kabul edilen set skorları: normal (setOyun, 2 fark), tie-break (setOyun+1 - setOyun), süper (nokta, 2 fark).
        private static bool SetGecerli(SkorAyar a, bool sup, int w, int l)
        {
            if (sup) return w - l >= 2 && w >= a.superTieBreak && (w - l == 2 || w == a.superTieBreak);
            int t = a.setOyun;
            if (a.tieBreak > 0 && w == t + 1 && l == t) return true;   // tie-break seti: fark 1, ama tie-break kazanıldı
            if (w - l < 2) return false;
            if (a.tieBreak == 0) return w >= t && (w - l == 2 || w == t);
            return (w == t && l <= t - 2) || (w == t + 1 && l == t - 1);
        }
    }
}
