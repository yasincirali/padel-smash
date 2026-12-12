// Padel (çiftler) ve tenis (tekler) skor motoru. Saf C#: UnityEngine yok, deterministik, puan yolunda tahsis yok.
// Tek girdi "bu puanı kim kazandı"dır. İlk/ikinci servis hatası maçın işi; burada izlenmez.
// Kurallar SkorAyar ile gelir; tenis de bu dosyayı aynen kullanır (yalnız namespace satırı değişir).
// Kaynak (2026-12-10 denetimi): FIP Rules of Padel, "Review of application 01.01.2026". PDF bu ortamdan açılamadı (padelfip.com
// ağ izninde değil); madde numaraları PDF'in arama dizinindeki içindekiler tablosundan ve ikincil özetlerden alındı:
// Rule 1 puanlama (avantaj / Star Point / altın puan; 6 oyun 2 fark; 6-6'da 7 puanlık tie-break; 3. set yerine 10'luk
// süper tie-break seçeneği), Rule 4 taraf ve servis seçimi, Rule 6 servis ve karşılama sırası. API yalnız eklenerek büyür.
using System;

namespace PadelSmash.Core
{
    // Bir SayiVer çağrısı birden çok bayrak dönebilir (ör. Oyun | Set | Mac).
    // Bir sonraki puanın nokta bayrakları (OyunSayisi...) kime ait olduğunu Skor.*NoktaMaske söyler.
    [Flags]
    public enum Olay
    {
        Yok = 0,
        Sayi = 1,
        Oyun = 2,
        Set = 4,
        Mac = 8,
        TarafDegis = 16,
        ServisDegis = 32,
        TieBreakBasladi = 64,
        AltinPuan = 128,        // Sonraki puan altın puan (40-40, ilk gelen oyunu alır). Yalnız altinPuan açıkken.
        OyunSayisi = 256,       // Sonraki puan oyunu bitirir (tie-break'te tie-break'i)
        SetSayisi = 512,        // Sonraki puan seti bitirir
        MacSayisi = 1024,       // Sonraki puan maçı bitirir
        YildizPuan = 2048,      // Sonraki puan Star Point (üçüncü 40-40; AltinPuan bayrağı da birlikte gelir). Yalnız yildizPuan açıkken.
    }

    // Maç kuralları. Skor.Sifirla'ya verilir; maç ortasında değiştirilmez.
    public sealed class SkorAyar
    {
        public bool altinPuan = false;             // 40-40'ta avantaj yok; sonraki puan oyunu bitirir (FIP Rule 1, seçenek)
        // FIP Rule 1 (2026): Star Point. İlk iki 40-40 avantajla oynanır; avantaj iki kez geri alınıp üçüncü kez 40-40 olunca
        // sonraki tek puan oyunu bitirir. 2026'da CUPRA FIP Tour ve Premier Padel bunu kullanır (altın puanın yerine).
        // altinPuan da açıksa altın puan kazanır (her 40-40 karar puanı). Varsayılan kapalı: klasik avantaj.
        public bool yildizPuan = false;
        public int setOyun = 6;                    // Setin oyun hedefi
        public int kazanilacakSet = 2;             // 1..3 (dizi boyutu MaksSet bunu karşılar)
        public int tieBreak = 7;                   // setOyun-setOyun'da; 0 = tie-break yok, set avantajla sürer
        public bool sonSetSuperTieBreak = false;   // belirleyici set oyun değil süper tie-break olur
        public int superTieBreak = 10;             // süper tie-break hedefi
        public bool ciftler = true;                // false = tekler (taraf başına tek oyuncu)
    }

    public sealed class Skor
    {
        // Kazanılacak set en fazla 3 => en fazla 5 set. Sabit dizi: puan yolunda tahsis yok.
        public const int MaksSet = 5;

        private SkorAyar ayar = new SkorAyar();
        private int ilkServis;
        private readonly int[] puan = new int[2];          // oyun içi ham puan
        private readonly int[] oyun = new int[2];          // mevcut setteki oyun
        private readonly int[] tb = new int[2];            // tie-break puanı (süper dahil)
        private readonly int[] setKazanilan = new int[2];
        private readonly int[,] setSkoru = new int[2, MaksSet];
        private int tamamlananSet, servisIdx, tbP0, kazanan = -1, olayTaraf = -1;
        private int oyunMaske, setMaske, macMaske;
        private bool tieBreakMi, superMi, bitti;

        // Servis pozisyonu sayısı. Çiftlerde 4 (S0a, S1a, S0b, S1b), tekler 2.
        private int Pozisyon => ayar.ciftler ? 4 : 2;
        private int TbHedef => superMi ? ayar.superTieBreak : ayar.tieBreak;

        // Maçı baştan kurar. ilk: ilk servisi atan taraf; ilk oyunu o taraf ve ilk oyuncu servis eder.
        public void Sifirla(SkorAyar a, int ilk)
        {
            if (ilk != 0 && ilk != 1) throw new ArgumentOutOfRangeException("ilk");
            if (a.setOyun < 1 || a.kazanilacakSet < 1 || a.kazanilacakSet > 3 || a.tieBreak < 0 || a.superTieBreak < 1)
                throw new ArgumentOutOfRangeException("a");
            ayar = a;
            ilkServis = ilk;
            Array.Clear(puan, 0, 2);
            Array.Clear(oyun, 0, 2);
            Array.Clear(tb, 0, 2);
            Array.Clear(setKazanilan, 0, 2);
            Array.Clear(setSkoru, 0, setSkoru.Length);
            tamamlananSet = 0; servisIdx = 0; tbP0 = 0; kazanan = -1; olayTaraf = -1;
            tieBreakMi = false; superMi = false; bitti = false;
            oyunMaske = 0; setMaske = 0; macMaske = 0;
            // Karar: tek set maç belirleyici setse (kazanilacakSet==1) süper tie-break maçın tamamıdır; doğrudan orada başlar.
            if (a.sonSetSuperTieBreak && a.kazanilacakSet == 1) SuperBaslat();
        }

        // Tek girdi: taraf (0/1) puanı kazandı. Maç bittiyse yok sayılır (Olay.Yok, durum değişmez).
        public Olay SayiVer(int taraf)
        {
            if (bitti || (taraf != 0 && taraf != 1)) return Olay.Yok;
            int once = ServisPozisyonu();
            Olay o = Olay.Sayi;
            olayTaraf = -1;
            if (tieBreakMi)
            {
                tb[taraf]++;
                if (TbKazanir(tb[taraf], tb[1 - taraf], TbHedef)) o |= TbBitir(taraf);
                // Karar: tie-break'te taraflar her 6 puanda bir değişir (FIP Rule 1, tie-break). Biten tie-break'te bu değil
                // oyun-sonu kuralı geçerli. Süper tie-break de aynı kuralla oynanır.
                else if ((tb[0] + tb[1]) % 6 == 0) o |= Olay.TarafDegis;
            }
            else
            {
                puan[taraf]++;
                if (OyunKazanir(puan[taraf], puan[1 - taraf])) o |= OyunBitir(taraf);
            }
            if (bitti) { oyunMaske = 0; setMaske = 0; macMaske = 0; return o; }
            NoktaMaskeleri();
            // Karar: altın puan, 40-40 olduğunda "bir sonraki puan oyunu bitirir" bayrağıdır. Star Point'te aynı bayrak üçüncü
            // 40-40'ta (ham 5-5) gelir, yanında YildizPuan; HUD ikisini ayırt edebilsin, eski okuyucu yalnız AltinPuan'ı görür.
            if (KararPuani) { o |= Olay.AltinPuan; if (!ayar.altinPuan) o |= Olay.YildizPuan; }
            if (oyunMaske != 0) o |= Olay.OyunSayisi;
            if (setMaske != 0) o |= Olay.SetSayisi;
            if (macMaske != 0) o |= Olay.MacSayisi;
            if (ServisPozisyonu() != once) o |= Olay.ServisDegis;
            return o;
        }

        // Oyun kuralı (FIP Rule 1). Avantajlı oyunda (4-3 ve 2 fark) kazanılır; altın puanda ilk gelen (p>=4, q=3) kazanır.
        // Star Point: deuce ham 3-3, 4-4, 5-5'tir; 5-5'ten sonraki puan (6-5) oyunu bitirir, yani q >= 5 iken bir fark yeter.
        private bool OyunKazanir(int p, int q) { return p >= 4 && (q < 3 || ayar.altinPuan || p - q >= 2 || (ayar.yildizPuan && q >= 5 && p > q)); }
        private static bool TbKazanir(int p, int q, int hedef) { return p >= hedef && p - q >= 2; }

        private Olay OyunBitir(int t)
        {
            Olay o = Olay.Oyun;
            olayTaraf = t;
            puan[0] = 0; puan[1] = 0;
            oyun[t]++;
            servisIdx = (servisIdx + 1) % Pozisyon;
            // Karar: toplam oyun tek olunca taraflar değişir (FIP: her setin 1., 3. ve sonraki tek oyunlarının sonunda).
            // Set sonu oyunu da bu kuralla sayılır; çift toplamla biten setten sonra değişim yeni setin 1. oyunundan sonra gelir.
            if ((oyun[0] + oyun[1]) % 2 == 1) o |= Olay.TarafDegis;
            if (oyun[t] >= ayar.setOyun && oyun[t] - oyun[1 - t] >= 2) return o | SetBitir(t, oyun[t], oyun[1 - t]);
            if (oyun[0] == ayar.setOyun && oyun[1] == ayar.setOyun && ayar.tieBreak > 0) o |= TieBreakBaslat();
            return o;
        }

        // Tie-break bitti: set skoru tie-break setlerinde setOyun+1 - setOyun (7-6) yazılır; süperde nokta sayısı yazılır.
        private Olay TbBitir(int t)
        {
            bool sup = superMi;
            tieBreakMi = false; superMi = false;
            olayTaraf = t;
            // Karar: tie-break'i ilk karşılayan (karşı taraf) sonraki setin ilk servisçisidir: P0'ın bir sonraki pozisyonu.
            servisIdx = (tbP0 + 1) % Pozisyon;
            if (sup) return SetBitir(t, tb[t], tb[1 - t]);
            // Karar: tie-break bir oyun sayılır; toplam tek olduğu için taraflar tie-break sonunda da değişir.
            return Olay.Oyun | Olay.TarafDegis | SetBitir(t, ayar.setOyun + 1, ayar.setOyun);
        }

        private Olay SetBitir(int t, int skorT, int skorK)
        {
            setSkoru[t, tamamlananSet] = skorT;
            setSkoru[1 - t, tamamlananSet] = skorK;
            tamamlananSet++;
            setKazanilan[t]++;
            oyun[0] = 0; oyun[1] = 0; puan[0] = 0; puan[1] = 0;
            olayTaraf = t;
            if (setKazanilan[t] >= ayar.kazanilacakSet)
            {
                bitti = true; kazanan = t;
                return Olay.Set | Olay.Mac;
            }
            Olay o = Olay.Set;
            // Karar: iki taraf da (k-1) set aldıysa belirleyici set; süper tie-break ayarlıysa set doğrudan süper tie-break olur.
            if (ayar.sonSetSuperTieBreak && setKazanilan[0] == ayar.kazanilacakSet - 1 && setKazanilan[1] == ayar.kazanilacakSet - 1)
                o |= SuperBaslat();
            return o;
        }

        private Olay TieBreakBaslat()
        {
            tieBreakMi = true; tb[0] = 0; tb[1] = 0;
            // Karar: tie-break ilk servisi, bir sonraki oyunu servis edecek pozisyondadır (oyun sırası zaten ilerlemiştir).
            tbP0 = servisIdx;
            return Olay.TieBreakBasladi;
        }

        private Olay SuperBaslat()
        {
            superMi = true;
            return TieBreakBaslat();
        }

        // Pozisyon i: taraf (ilk+i)%2, oyuncu i/2. Çiftlerde S0a, S1a, S0b, S1b; tekler i=taraf, oyuncu 0.
        // Tie-break: ilk servisçi 1 puan atar, sonra her 2 puanda pozisyon bir ilerler (1-2-2-2...). Sıra oyunlardaki dönüşle
        // aynıdır (FIP Rule 6: A1, B1, A2, B2; set ya da tie-break içinde değişmez, yeni sette çift kendi içinde değiştirebilir).
        private int ServisPozisyonu()
        {
            if (!tieBreakMi) return servisIdx;
            return (tbP0 + (tb[0] + tb[1] + 1) / 2) % Pozisyon;
        }

        // Bir sonraki puan için nokta bayrakları. Maske bit t = taraf t.
        private void NoktaMaskeleri()
        {
            oyunMaske = 0; setMaske = 0; macMaske = 0;
            for (int t = 0; t < 2; t++)
            {
                int bit = 1 << t;
                bool oyunNok, setNok;
                if (tieBreakMi)
                {
                    oyunNok = TbKazanir(tb[t] + 1, tb[1 - t], TbHedef);
                    setNok = oyunNok;   // tie-break'in kendisi seti bitirir
                }
                else
                {
                    oyunNok = OyunKazanir(puan[t] + 1, puan[1 - t]);
                    setNok = oyunNok && oyun[t] + 1 >= ayar.setOyun && oyun[t] + 1 - oyun[1 - t] >= 2;
                }
                if (oyunNok) oyunMaske |= bit;
                if (setNok)
                {
                    setMaske |= bit;
                    if (setKazanilan[t] + 1 >= ayar.kazanilacakSet) macMaske |= bit;
                }
            }
        }

        // ---- HUD okuma API'si (hepsi tahsissiz) ----

        // Ham oyun içi puan (0,1,2,3,4...). Tie-break'te TieBreakPuan kullanılır.
        public int PuanHam(int t) => puan[t];
        public int TieBreakPuan(int t) => tb[t];

        // Ekran göstergesi: 0 = "0", 1 = "15", 2 = "30", 3 = "40", 4 = "Av". Yalnız oyun içinde.
        public int EkranIndeksi(int t)
        {
            int p = puan[t], q = puan[1 - t];
            if (p >= 3 && q >= 3) return p > q ? 4 : 3;
            return Math.Min(p, 3);
        }

        public int SetOyunu(int t) => oyun[t];
        public int SetKazanilan(int t) => setKazanilan[t];
        public int SetSkoru(int t, int i) => setSkoru[t, i];
        public int TamamlananSet => tamamlananSet;
        public bool TieBreakMi => tieBreakMi;
        public bool SuperTieBreakMi => superMi;
        public bool MacBitti => bitti;
        public int MacKazanan => kazanan;          // -1 maç bitmeden
        public int OlayTaraf => olayTaraf;         // Oyun/Set/Mac kazananı; -1 yoksa

        // Maske bit t = taraf t bir sonraki puanla oyunu/seti/maçı bitirir.
        public int OyunNoktaMaske => oyunMaske;
        public int SetNoktaMaske => setMaske;
        public int MacNoktaMaske => macMaske;

        // Servisçi: taraf ve oyuncu (0/1). Tekler oyuncu hep 0.
        public int ServisciTaraf => (ilkServis + ServisPozisyonu()) % 2;
        public int ServisciOyuncu => ServisPozisyonu() / 2;

        // Sağ kutu (deuce) servisi. Oyunda her puanda değişir, oyun başında sağdan. Tie-break'te puan tekliğine bağlı.
        // Karar puanında (altın / Star Point) FIP karşılayan çifte kutu seçtirir (karşılama yerlerini değiştirmeden);
        // seçim yapılmazsa bu değer (çift toplam = sağ) geçerli. Seçimi oyunun yapması KararPuani'na bakarak Mac'ın işi.
        public bool ServisSagdan => tieBreakMi ? (tb[0] + tb[1]) % 2 == 0 : (puan[0] + puan[1]) % 2 == 0;

        // Sonraki puan oyunu tek başına bitirir mi (altın puan 40-40, Star Point üçüncü 40-40). Tie-break'te false.
        public bool KararPuani => !tieBreakMi && !bitti && puan[0] == puan[1] && puan[0] >= 3 && (ayar.altinPuan || (ayar.yildizPuan && puan[0] >= 5));
        // Bu oyunda kaçıncı 40-40 (0 = henüz değil). Star Point HUD'u "1. / 2. avantaj" gösterebilsin diye.
        public int DeuceSayisi => tieBreakMi || puan[0] < 3 || puan[1] < 3 ? 0 : Math.Min(puan[0], puan[1]) - 2;   // 3-3 → 1, 4-3 → 1, 4-4 → 2, 5-5 → 3
    }
}
