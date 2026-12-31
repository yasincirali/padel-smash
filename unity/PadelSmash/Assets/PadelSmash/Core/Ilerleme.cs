// İlerleme çekirdeği (2026-12-10): oyuncu seviyesi, yetenek ağacı, görünüm kataloğu, kariyer merdiveni ve kayıt.
// yasin: "özelleştirme ekranı gelmeli, karakterimizin görünüşünü geliştirebilmeliyiz; kazandıkça yetenek setini geliştirmeliyiz";
// "ileride çevrim içi: arkadaşla aynı takım ya da 4 arkadaş; ya da tek başına kariyer; tek karakteri yönetiyorsun".
// Menü yönünü yasin seçti; buradaki SAYILARIN hepsi tasarım sayfasından ve "tahmin, yasin onaylamadı" (bedeller, bonuslar,
// puan/jeton/xp ödülleri, fiyatlar, kariyer basamakları). Değiştirmek tek dosya + IlerlemeTest satırıdır.
// Kurallar: yetenek puanı satılmaz (yalnız maçtan gelir); yetenek tavanında bile zamanlama yetenekten önemlidir (BotMac satırı
// IlerlemeTest'te ölçer). Saat yok: gün numarasını çağıran verir. UnityEngine yok; kayıt düz metin, sürümlü, asla fırlatmaz.
using System;
using System.Text;

namespace PadelSmash.Core
{
    public enum Yetenek { Servis, Smac, Kesik, Cam, Ayak }
    public enum Slot { Sac, Kiyafet, Raket, Aksesuar, Sort, Ayakkabi }   // 2026-12-13: Sort, Ayakkabi sona (kayıt sırası)

    // Katalog öğesi. id = Katalog(slot) dizisindeki sıra (kayıt bunu tutar: sona ekle, sırayı değiştirme).
    // renk: "#rrggbb" ya da null (saç rengi görünümde; "yok" aksesuarı). anahtar: görünümün anahtarı (saç mesh adı, aksesuar türü).
    public struct Esya { public Slot slot; public int id; public string ad; public int fiyat; public int kilitSeviye; public string renk; public string anahtar; }

    public struct MacOdul { public bool kazandi; public int xp, jeton, yetenekPuan, seviyeJeton, yeniSeviye, gorevBitti; public bool gununIlki, bekleyenIlk, seviyeAtladi, basamakAtladi; public int galibiyetSerisi; public bool rekorRalli, rekorTamOrta, rekorSeri, rekorGalibiyet;
        public int ozVurus, ozKazanan, ozTamOrta, ozRalli, ozSeri, ozBandeja, ozVibora, ozSmac;
        public Kayip kayip; public int kayipN, rakipNo, rakipG, rakipK; public bool rakipVar, kolaylik; }   // maç özeti (GameRoot doldurur)

    public sealed class Ilerleme
    {
        public const int YETENEK_N = 5, SLOT_N = 6, SLOT_ESKI = 4, SEVIYE_MAX = 5;

        // kort: oyuncunun oynadığı kort teması (0..4); kariyerde basamak atlayınca o basamağın kortuna geçer.
        public int seviye = 1, xp, jeton, yetenekPuan, mac, galibiyet, kort, basamak;
        readonly int[] yet = { 1, 1, 1, 1, 1 };
        readonly int[] sahip = { 1, 1, 1, 1, 1, 1 };     // slot başına sahip olunan öğelerin bit maskesi; öğe 0 hep sahip
        readonly int[] giyili = new int[SLOT_N];
        int basIlerleme;                           // geçerli basamaktaki galibiyet
        int sonGalibiyetGun = int.MinValue;        // günün ilk galibiyeti için
        int galStok;                               // o günden sonra hâlâ bekleyen galibiyet ödülü (0..BIRIK-1), 2026-12-31
        // Günün ilk galibiyeti ödülü en çok Gunluk.BIRIK gün bekler; bekleyenler toplu değil, her galibiyette biri verilir.
        int GalHak(int gun) { return gun == sonGalibiyetGun ? galStok : sonGalibiyetGun == int.MinValue ? 1 : (int)Math.Min(Gunluk.BIRIK, 1 + galStok + Math.Max(0L, (long)gun - sonGalibiyetGun - 1)); }
        // Rekorlar (2026-12-13, yasin: "arcade eğlenceli de olsun"): maç başına en uzun ralli, en çok tam orta vuruş, en uzun sayı
        // serisi; galibiyet serisi (şimdiki ve en iyi). Ödül vermez, yalnız maç sonunda "Yeni rekor" ve Oyna kartında seri yazar.
        // "Yeni rekor" yalnız var olan bir rekor (> 0) geçilince: ilk maçta her sayı rekor olurdu, gürültü.
        public int rekorRalli, rekorTamOrta, rekorSeri, galSeri, rekorGalSeri;

        // ---- Oyuncu seviyesi (tahmin, yasin onaylamadı) ----
        // Seviye 1→2 için 100 xp, her seviye +50. Galibiyet 50 xp, yenilgi 20: ilk seviyeler 2–3 maçta gelir, katalog kilitleri
        // (3–8. seviye) ilk haftaya yayılır. Seviye üst sınırı yok; kilitler 8'de biter.
        public const int XP_GALIBIYET = 50, XP_YENILGI = 20;
        public int XpHedef { get { return 100 + 50 * (seviye - 1); } }
        // Seviye yolu (2026-12-13, tur-3 fikir 1): her yeni seviye jeton verir, eşya kilitleri (kilitSeviye) aynı yolda görünür.
        // 40 + 10n: Sv 2 → 60, Sv 8 → 120 (kabaca iki galibiyet). Tahmin, yasin onaylamadı.
        public static int SeviyeOdul(int yeniSeviye) { return 40 + 10 * Math.Max(1, yeniSeviye); }
        // O seviyede kilidi açılan eşyalar (seviye yolu ekranı); tahsisatsız sayım + n'inci.
        public static int AcilanSayisi(int sv) { int n = 0; for (int s = 0; s < SLOT_N; s++) foreach (var e in KATALOG[s]) if (e.kilitSeviye == sv && e.fiyat > 0) n++; return n; }
        public static Esya Acilan(int sv, int k) { for (int s = 0; s < SLOT_N; s++) foreach (var e in KATALOG[s]) if (e.kilitSeviye == sv && e.fiyat > 0) { if (k == 0) return e; k--; } return KATALOG[0][0]; }

        // ---- Yetenekler (tahmin, yasin onaylamadı) ----
        // Seviye 2, 3, 4, 5'e çıkış bedeli 2, 3, 4, 6 puan: yetenek başına 15, hepsi 75. Puan: galibiyet 2, yenilgi 1, günün ilk
        // galibiyeti +2. Yaklaşık 30 maçta bir yetenek, 120+ maçta tamamı dolar. Puan hiçbir zaman satılmaz.
        static readonly int[] BEDEL = { 0, 0, 2, 3, 4, 6 };   // BEDEL[hedef seviye]
        // Seviye 1'in üstündeki her seviye için oran: servis hızı +%2, smaç hızı +%2, kesik top sekmeden sonra %2 yavaş/alçak,
        // camdan alınan topta nişan sapması %2 az, koşu hızı +%1,5. Tavanda +%8 / +%6: zamanlama (tam orta ≈ ×1,08 güç ve
        // sapma ≈ ÷3) bundan büyük kalır.
        static readonly float[] ORAN = { .02f, .02f, .02f, .02f, .015f };
        public const int PUAN_GALIBIYET = 2, PUAN_YENILGI = 1, PUAN_GUNUN_ILKI = 2;
        public const int JETON_GALIBIYET = 60, JETON_YENILGI = 25;

        public int YetenekSeviye(Yetenek y) { int i = (int)y; return i >= 0 && i < YETENEK_N ? yet[i] : 1; }
        public int Bedel(Yetenek y) { int l = YetenekSeviye(y); return l >= SEVIYE_MAX ? -1 : BEDEL[l + 1]; }
        public bool Yukseltebilir(Yetenek y) { int b = Bedel(y); return b > 0 && yetenekPuan >= b; }
        public bool Yukselt(Yetenek y)
        {
            if (!Yukseltebilir(y)) return false;
            yetenekPuan -= Bedel(y); yet[(int)y]++; return true;
        }
        public float Bonus(Yetenek y) { int i = (int)y; return i >= 0 && i < YETENEK_N ? (yet[i] - 1) * ORAN[i] : 0; }
        // Seviye başı oran (görünüm "seviye başına %2" yazabilsin).
        public static float BonusOran(Yetenek y) { int i = (int)y; return i >= 0 && i < YETENEK_N ? ORAN[i] : 0; }

        static readonly string[] YAD = { "Servis", "Smaç gücü", "Kesik vuruş", "Cam oyunu", "Ayak hızı" };
        static readonly string[] YACIK =
        {
            "Servisin her seviyede biraz daha hızlı gider.",
            "Smaçın her seviyede biraz daha sert çıkar.",
            "Kesik topun sektikten sonra daha alçak ve yavaş kalır.",
            "Camdan dönen topa daha isabetli vurursun.",
            "Topa daha hızlı koşarsın.",
        };
        public static string YetenekAd(Yetenek y) { int i = (int)y; return i >= 0 && i < YETENEK_N ? YAD[i] : ""; }
        public static string YetenekAciklama(Yetenek y) { int i = (int)y; return i >= 0 && i < YETENEK_N ? YACIK[i] : ""; }

        // ---- Katalog (tahmin, yasin onaylamadı) ----
        // Öğe 0 her slotta ücretsiz ve baştan sahip. Fiyat jeton (galibiyet 60, yenilgi 25): 300 ≈ 5 galibiyet, 1250 ≈ 20.
        // Saç anahtarları karakterdeki mesh adları (SporcuView SAC: kisa, atkuyrugu, yan, topuz). Saç rengi görünümde, renk null.
        // Aksesuar yalnız renk ya da aç/kapa ile ifade edilebilen şey: yok, ter bandı (kafa), bileklik.
        // 2026-12-11 (yasin'in seçtiği karakter sayfası): varsayılan görünüm konsept: öğe 0'lar lacivert "Saha" forma, lacivert raket,
        // limon ter bandı (eski 0'lar: beyaz forma, grafit raket, aksesuarsız). Beyaz forma 1'e, eski "Gece mavisi" (lacivertle
        // aynı) çıktı; aksesuar 2 limon yerine mavi bant; "Bantsız" sona eklendi (ücretsiz, bir kez "alınır"). Yayın öncesi:
        // TestFlight kayıtlarında id anlamı değişen öğeler yalnız renk değiştirir, kayıt bozulmaz.
        // Dizi paylaşılır (kare başı tahsisat olmasın): çağıran değiştirmez.
        static readonly Esya[][] KATALOG =
        {
            new[]
            {
                E(Slot.Sac, 0, "Kısa", 0, 1, null, "kisa"),
                E(Slot.Sac, 1, "At kuyruğu", 300, 1, null, "atkuyrugu"),
                E(Slot.Sac, 2, "Yana taralı", 600, 3, null, "yan"),
                E(Slot.Sac, 3, "Topuz", 1250, 5, null, "topuz"),
            },
            new[]
            {
                E(Slot.Kiyafet, 0, "Saha", 0, 1, "#0b1630", "forma"),
                E(Slot.Kiyafet, 1, "Beyaz", 300, 1, "#f2f4f7", "forma"),
                E(Slot.Kiyafet, 2, "Mercan", 600, 2, "#ff6b5a", "forma"),
                E(Slot.Kiyafet, 3, "Limon", 600, 3, "#d7f23c", "forma"),
                E(Slot.Kiyafet, 4, "Gece siyahı", 1250, 6, "#16181d", "forma"),
            },
            new[]
            {
                E(Slot.Raket, 0, "Lacivert", 0, 1, "#0b1630", "raket"),
                E(Slot.Raket, 1, "Turuncu", 300, 1, "#ff7a1a", "raket"),
                E(Slot.Raket, 2, "Buz mavisi", 600, 4, "#7fd3ff", "raket"),
                E(Slot.Raket, 3, "Altın", 1250, 8, "#d4a72c", "raket"),
            },
            new[]
            {
                E(Slot.Aksesuar, 0, "Limon ter bandı", 0, 1, "#d7f23c", "bant"),
                E(Slot.Aksesuar, 1, "Beyaz ter bandı", 300, 1, "#f2f4f7", "bant"),
                E(Slot.Aksesuar, 2, "Mavi ter bandı", 600, 3, "#1a5fc4", "bant"),
                E(Slot.Aksesuar, 3, "Kırmızı bileklik", 600, 4, "#e84a3c", "bileklik"),
                E(Slot.Aksesuar, 4, "Siyah ter bandı", 1250, 7, "#16181d", "bant"),
                E(Slot.Aksesuar, 5, "Bantsız", 0, 1, null, "yok"),
            },
            // 2026-12-13 (tur 3 fikir 5): şort ve ayakkabı yuvaları. Parçalar karakterde zaten ayrı (docs/karakter_skin_yapisi.md:
            // oy_sort, ayk_klasik saya + panel); yeni mesh yok, yalnız renk. Ayakkabıda renk = saya, anahtar = yan panel + topuk.
            new[]
            {
                E(Slot.Sort, 0, "Lacivert", 0, 1, "#0b1630", "sort"),
                E(Slot.Sort, 1, "Beyaz", 300, 1, "#f2f4f7", "sort"),
                E(Slot.Sort, 2, "Saha mavisi", 300, 2, "#1a5fc4", "sort"),
                E(Slot.Sort, 3, "Siyah", 600, 4, "#16181d", "sort"),
                E(Slot.Sort, 4, "Mercan", 600, 6, "#ff6b5a", "sort"),
            },
            new[]
            {
                E(Slot.Ayakkabi, 0, "Klasik", 0, 1, "#f4f1ea", "#1a5fc4"),
                E(Slot.Ayakkabi, 1, "Gece", 300, 1, "#0b1630", "#d7f23c"),
                E(Slot.Ayakkabi, 2, "Mercan", 600, 2, "#f4f1ea", "#ff6b5a"),
                E(Slot.Ayakkabi, 3, "Limon", 600, 5, "#d7f23c", "#0b1630"),
                E(Slot.Ayakkabi, 4, "Altın taban", 1250, 9, "#16181d", "#d4a72c"),
            },
        };
        static Esya E(Slot s, int id, string ad, int fiyat, int kilit, string renk, string anahtar)
        { return new Esya { slot = s, id = id, ad = ad, fiyat = fiyat, kilitSeviye = kilit, renk = renk, anahtar = anahtar }; }

        public static Esya[] Katalog(Slot s) { int i = (int)s; return i >= 0 && i < SLOT_N ? KATALOG[i] : KATALOG[0]; }
        static readonly string[] SAD = { "Saç", "Forma", "Raket", "Aksesuar", "Şort", "Ayakkabı" };
        public static string SlotAd(Slot s) { int i = (int)s; return i >= 0 && i < SLOT_N ? SAD[i] : ""; }

        static bool Gecerli(Slot s, int id) { int i = (int)s; return i >= 0 && i < SLOT_N && id >= 0 && id < KATALOG[i].Length; }
        public bool Sahip(Slot s, int id) { return Gecerli(s, id) && (sahip[(int)s] & (1 << id)) != 0; }
        public int Giyili(Slot s) { int i = (int)s; return i >= 0 && i < SLOT_N ? giyili[i] : 0; }
        public bool Giy(Slot s, int id) { if (!Sahip(s, id)) return false; giyili[(int)s] = id; return true; }
        public bool Alabilir(Slot s, int id)
        {
            if (!Gecerli(s, id) || Sahip(s, id)) return false;
            var e = KATALOG[(int)s][id]; return jeton >= e.fiyat && seviye >= e.kilitSeviye;
        }
        public bool SatinAl(Slot s, int id)
        {
            if (!Alabilir(s, id)) return false;
            jeton -= KATALOG[(int)s][id].fiyat; sahip[(int)s] |= 1 << id; giyili[(int)s] = id; return true;
        }
        // Giyili öğe (görünüm kısayolu).
        public Esya GiyiliEsya(Slot s) { return Katalog(s)[Giyili(s)]; }
        // Ekranda yuva sırası (kayıt sırasından ayrı): baştan ayağa, sonra raket ve aksesuar.
        public static readonly Slot[] SLOT_SIRA = { Slot.Sac, Slot.Kiyafet, Slot.Sort, Slot.Ayakkabi, Slot.Raket, Slot.Aksesuar };

        // ---- Nadirlik (2026-12-13, tur 3 fikir 4) ----
        // Fiyattan türetilir (veri tek yerde): 0 Temel, ≤300 Sıradan, ≤600 Nadir, üstü Efsane. Ekranda glif + yazı, yalnız renk değil.
        public static int Nadirlik(Esya e) { return e.fiyat <= 0 ? 0 : e.fiyat <= 300 ? 1 : e.fiyat <= 600 ? 2 : 3; }
        static readonly string[] NAD = { "Temel", "Sıradan", "Nadir", "Efsane" };
        public static string NadirlikAd(int n) { return NAD[n < 0 ? 0 : n > 3 ? 3 : n]; }

        // ---- Setler (2026-12-13, tur 3 fikir 4) ----
        // Birlikte tasarlanmış görünüm; eksik parçaların toplamından SET_INDIRIM yüzde indirimle tek seferde alınır, hepsi giyilir.
        // Rastgelelik ve süre yok (Birdie kuralı). Kilit: setin en yüksek parça kilidi. Tahmin, yasin onaylamadı.
        public const int SET_INDIRIM = 20;
        public struct Set { public string ad, aciklama; public int[] id; }   // id[slot] = eşya, -1 setin parçası değil
        public static readonly Set[] SETLER =
        {
            new Set { ad = "Gece kulübü", aciklama = "Siyah ve altın, gece kortlarına", id = new[] { -1, 4, 3, -1, 3, 4 } },
            new Set { ad = "Mercan sahil", aciklama = "Açık renk, yaz turnuvası", id = new[] { -1, 2, -1, 1, 1, 2 } },
            new Set { ad = "Limon hızı", aciklama = "Takımın rengi, baştan ayağa", id = new[] { -1, 3, -1, 2, 2, 3 } },
        };
        public bool SetSahip(int k) { var t = SETLER[k]; for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0 && !Sahip((Slot)s, t.id[s])) return false; return true; }
        public bool SetGiyili(int k) { var t = SETLER[k]; for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0 && giyili[s] != t.id[s]) return false; return true; }
        public static int SetKilit(int k) { var t = SETLER[k]; int m = 1; for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0) m = Math.Max(m, KATALOG[s][t.id[s]].kilitSeviye); return m; }
        public int SetTekTek(int k) { var t = SETLER[k]; int f = 0; for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0 && !Sahip((Slot)s, t.id[s])) f += KATALOG[s][t.id[s]].fiyat; return f; }
        public int SetFiyat(int k) { int f = SetTekTek(k); return f <= 0 ? 0 : (f * (100 - SET_INDIRIM) / 100 + 5) / 10 * 10; }
        public bool SetAlabilir(int k) { return !SetSahip(k) && seviye >= SetKilit(k) && jeton >= SetFiyat(k); }
        public bool SetAl(int k)
        {
            if (!SetAlabilir(k)) return false;
            jeton -= SetFiyat(k); var t = SETLER[k];
            for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0) { sahip[s] |= 1 << t.id[s]; giyili[s] = t.id[s]; }
            return true;
        }
        public void SetGiy(int k) { if (!SetSahip(k)) return; var t = SETLER[k]; for (int s = 0; s < SLOT_N; s++) if (t.id[s] >= 0) giyili[s] = t.id[s]; }

        // ---- Kariyer (tahmin, yasin onaylamadı) ----
        // Tek başına kariyer: oyuncu tek karakteri yönetir, ortak YZ. Her basamakta belli sayıda galibiyetle üst basamağa çıkılır;
        // yenilgi ilerlemeyi geri almaz (ceza yok, arcade). Rakip becerisi .3 → .9: denge ölçümünde .5 varsayılan, .85 "güçlü".
        // Son basamakta kalınır (galibiyetler sayılmaya devam eder, atlama yok).
        static readonly string[] BAD = { "Mahalle kortu", "Kulüp turnuvası", "Şehir ligi", "Bölge şampiyonası", "Ulusal tur", "Açık turnuva", "Büyük final" };
        static readonly float[] BRAKIP = { .3f, .4f, .5f, .6f, .7f, .8f, .9f };
        static readonly int[] BKORT = { 0, 1, 1, 2, 3, 3, 4 };
        static readonly int[] BGAL = { 3, 3, 4, 4, 5, 5, 6 };
        public static int BasamakSayisi { get { return BAD.Length; } }
        static int Bi(int i) { return i < 0 ? 0 : i >= BAD.Length ? BAD.Length - 1 : i; }
        public static string BasamakAd(int i) { return BAD[Bi(i)]; }
        public static float BasamakRakip(int i) { return BRAKIP[Bi(i)]; }
        public static int BasamakKort(int i) { return BKORT[Bi(i)]; }
        public static int BasamakGalibiyet(int i) { return BGAL[Bi(i)]; }
        public int BasamakIlerleme { get { return basIlerleme; } }
        // Ortak becerisi rakiple birlikte büyür ama yavaş (oyuncunun maçı kalsın): .3 → .59, .9 → .77 (tahmin).
        public static float BasamakOrtak(int i) { return .5f + .3f * BasamakRakip(i); }

        // Maç ayarına geçerli basamağın rakip/ortak becerisini ve yetenek bonuslarını yazar.
        public void Uygula(MacAyar a)
        {
            if (a == null) return;
            a.rakipBeceri = BasamakRakip(basamak); a.ortakBeceri = BasamakOrtak(basamak);
            a.yServis = Bonus(Yetenek.Servis); a.ySmac = Bonus(Yetenek.Smac); a.yKesik = Bonus(Yetenek.Kesik);
            a.yCam = Bonus(Yetenek.Cam); a.yAyak = Bonus(Yetenek.Ayak);
        }

        // ---- Maç sonu ----
        // gunNo: çağıranın gün sayısı (epoch'tan gün); Core saat okumaz. Kariyer dışı maç (hızlı maç) da puan/jeton/xp verir ama
        // basamak ilerletmez: o yol MacBitti(kazandi, gunNo, false).
        public MacOdul MacBitti(bool kazandi, int gunNo) { return MacBitti(kazandi, gunNo, true); }
        public MacOdul MacBitti(bool kazandi, int gunNo, bool kariyer)
        {
            var o = new MacOdul { kazandi = kazandi };
            mac++;
            if (kazandi)
            {
                galibiyet++; galSeri++;
                if (galSeri > rekorGalSeri) { o.rekorGalibiyet = rekorGalSeri > 0 && galSeri > 1; rekorGalSeri = galSeri; }
                int hak = GalHak(gunNo); o.gununIlki = hak > 0; o.bekleyenIlk = hak > 0 && gunNo == sonGalibiyetGun; if (hak > 0) galStok = hak - 1; sonGalibiyetGun = gunNo;
                o.xp = XP_GALIBIYET; o.jeton = JETON_GALIBIYET; o.yetenekPuan = PUAN_GALIBIYET + (o.gununIlki ? PUAN_GUNUN_ILKI : 0);
                if (kariyer)
                {
                    basIlerleme++;
                    if (basamak < BasamakSayisi - 1 && basIlerleme >= BasamakGalibiyet(basamak))
                    { basamak++; basIlerleme = 0; kort = BasamakKort(basamak); o.basamakAtladi = true; }
                }
            }
            else { o.xp = XP_YENILGI; o.jeton = JETON_YENILGI; o.yetenekPuan = PUAN_YENILGI; galSeri = 0; }
            o.galibiyetSerisi = galSeri;
            jeton += o.jeton; yetenekPuan += o.yetenekPuan; xp += o.xp;
            while (xp >= XpHedef) { xp -= XpHedef; seviye++; o.seviyeAtladi = true; int sj = SeviyeOdul(seviye); o.seviyeJeton += sj; jeton += sj; }
            o.yeniSeviye = seviye;
            return o;
        }

        // Maç içi rekorlar: GameRoot maç sonunda MacOzet'in sayılarıyla çağırır (MacBitti'den sonra, aynı ödül kaydına yazar).
        public void Rekorla(ref MacOdul o, int ralli, int tamOrta, int seri)
        {
            if (ralli > rekorRalli) { o.rekorRalli = rekorRalli > 0; rekorRalli = ralli; }
            if (tamOrta > rekorTamOrta) { o.rekorTamOrta = rekorTamOrta > 0; rekorTamOrta = tamOrta; }
            if (seri > rekorSeri) { o.rekorSeri = rekorSeri > 0; rekorSeri = seri; }
        }

        // ---- Kayıt ----
        // Biçim (sürüm 1): "PI1|seviye|xp|jeton|yp|mac|galibiyet|kort|basamak|basIlerleme|sonGun|y0,y1,y2,y3,y4|s0,s1,s2,s3|g0,g1,g2,g3"
        // s = sahiplik bit maskesi, g = giyili id. Bilinmeyen sürüm, eksik alan ya da bozuk sayı → güvenli varsayılan (yeni oyuncu);
        // aralık dışı değer sınıra çekilir. 2026-12-13: isteğe bağlı 15. alan "rekorRalli,rekorTamOrta,rekorSeri,galSeri,rekorGalSeri";
        // 14 alanlı eski kayıt okunur, rekorlar 0 başlar (sürüm aynı: eski uygulama 15 alanlı kaydı okuyamaz ama geri dönüş yok).
        // Sürüm artarsa eski sürümü okuyan dal buraya eklenir (oyuncu ilerlemesi sıfırlanmasın).
        const string SURUM = "PI1";
        public string Kaydet()
        {
            var b = new StringBuilder(96); b.Append(SURUM);
            int[] alan = { seviye, xp, jeton, yetenekPuan, mac, galibiyet, kort, basamak, basIlerleme, sonGalibiyetGun };
            for (int i = 0; i < alan.Length; i++) b.Append('|').Append(Yaz(alan[i]));
            b.Append('|');
            for (int i = 0; i < YETENEK_N; i++) { if (i > 0) b.Append(','); b.Append(Yaz(yet[i])); }
            b.Append('|');
            for (int i = 0; i < SLOT_N; i++) { if (i > 0) b.Append(','); b.Append(Yaz(sahip[i])); }
            b.Append('|');
            for (int i = 0; i < SLOT_N; i++) { if (i > 0) b.Append(','); b.Append(Yaz(giyili[i])); }
            int[] rk = { rekorRalli, rekorTamOrta, rekorSeri, galSeri, rekorGalSeri };
            b.Append('|'); for (int i = 0; i < rk.Length; i++) { if (i > 0) b.Append(','); b.Append(Yaz(rk[i])); }
            if (galStok > 0) b.Append('|').Append(Yaz(galStok));   // 16. alan yalnız bekleyen varsa
            return b.ToString();
        }

        public static Ilerleme Yukle(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return new Ilerleme();
                var p = s.Split('|');
                if ((p.Length < 14 || p.Length > 16) || p[0] != SURUM) return new Ilerleme();
                var r = new Ilerleme();
                int v;
                if (!Sayi(p[1], out v)) return new Ilerleme(); r.seviye = Sinir(v, 1, 9999);
                if (!Sayi(p[2], out v)) return new Ilerleme(); r.xp = Sinir(v, 0, r.XpHedef - 1);
                if (!Sayi(p[3], out v)) return new Ilerleme(); r.jeton = Sinir(v, 0, int.MaxValue);
                if (!Sayi(p[4], out v)) return new Ilerleme(); r.yetenekPuan = Sinir(v, 0, int.MaxValue);
                if (!Sayi(p[5], out v)) return new Ilerleme(); r.mac = Sinir(v, 0, int.MaxValue);
                if (!Sayi(p[6], out v)) return new Ilerleme(); r.galibiyet = Sinir(v, 0, r.mac);
                if (!Sayi(p[7], out v)) return new Ilerleme(); r.kort = Sinir(v, 0, 4);
                if (!Sayi(p[8], out v)) return new Ilerleme(); r.basamak = Sinir(v, 0, BasamakSayisi - 1);
                if (!Sayi(p[9], out v)) return new Ilerleme(); r.basIlerleme = Sinir(v, 0, BasamakGalibiyet(r.basamak) * 1000);
                if (!Sayi(p[10], out v)) return new Ilerleme(); r.sonGalibiyetGun = v;
                var ys = p[11].Split(','); var ss = p[12].Split(','); var gs = p[13].Split(',');
                if (ys.Length != YETENEK_N || ss.Length != gs.Length || (ss.Length != SLOT_N && ss.Length != SLOT_ESKI)) return new Ilerleme();   // 2026-12-13: 4 yuvalı eski kayıt okunur, yeni yuvalar varsayılan
                for (int i = 0; i < YETENEK_N; i++) { if (!Sayi(ys[i], out v)) return new Ilerleme(); r.yet[i] = Sinir(v, 1, SEVIYE_MAX); }
                for (int i = 0; i < ss.Length; i++)
                {
                    if (!Sayi(ss[i], out v)) return new Ilerleme();
                    int tum = (1 << KATALOG[i].Length) - 1; r.sahip[i] = (v & tum) | 1;   // öğe 0 hep sahip; katalog dışı bit düşer
                    if (!Sayi(gs[i], out v)) return new Ilerleme();
                    r.giyili[i] = v >= 0 && v < KATALOG[i].Length && (r.sahip[i] & (1 << v)) != 0 ? v : 0;
                }
                if (p.Length == 16) { if (!Sayi(p[15], out v) || v < 1 || v >= Gunluk.BIRIK) return new Ilerleme(); r.galStok = v; }
                if (p.Length >= 15)
                {   // rekorlar bozuksa yalnız rekorlar sıfır kalır (ilerleme silinmez)
                    var rs = p[14].Split(','); int[] rk = new int[5]; bool iyi = rs.Length == 5;
                    for (int i = 0; iyi && i < 5; i++) { if (!Sayi(rs[i], out v)) iyi = false; else rk[i] = Sinir(v, 0, 100000); }
                    if (iyi) { r.rekorRalli = rk[0]; r.rekorTamOrta = rk[1]; r.rekorSeri = rk[2]; r.rekorGalSeri = Math.Max(rk[3], rk[4]); r.galSeri = Math.Min(rk[3], r.galibiyet); }
                }
                return r;
            }
            catch (Exception) { return new Ilerleme(); }
        }
        // Kültürden bağımsız (bazı yerel ayarlar eksi için U+2212 yazar; kayıt cihaz dili değişince bozulmasın).
        static string Yaz(int v) { return v.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        static bool Sayi(string s, out int v) { return int.TryParse(s, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out v); }
        static int Sinir(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
    }
}
