// Maç: dört sporcu (oyuncu + otomatik ortak, rakip çift), servis düzeni, ralli, vuruş penceresi, yapay zekâ.
// Birdie'nin Match.cs'inin padel karşılığı; his mekanikleri bilerek aynı (yasin 2026-12-08: "mekanikler benzer olsun, aynı
// zevk"): top erişime girince zaman yavaşlar (vuruş penceresi), kaydırmanın yönü hedefi, hızı vuruş türünü, topa yakınlığı
// isabeti belirler; dokunuş güvenli vuruştur. Padele özgü olan: vurmayıp topu cama bırakmak da bir karardır (pencere
// sekmeden ve camdan sonra yeniden açılır), çift birlikte fileye çıkar ya da geri çekilir.
// Görünüm yalnız sporcu alanlarını ve olay kuyruğunu okur. UnityEngine yok; adım içinde tahsisat yok.
using System;

namespace PadelSmash.Core
{
    public enum Faz { ServisBekle, Ralli, Ara, Bitti }
    public enum Ev { Vurus, Zemin, Cam, Tel, File, Bant, Disari, Sayi, ServisHata, CiftHata, Let, Oyun, Set, Mac, Pencere, ServisHazir }
    public enum Isabet { Kotu, Iyi, TamOrta }

    public struct Olgu { public Ev tur; public int kim; public Vurus vurus; public Isabet isabet; public Neden neden; public float x, y, z, a; }

    // Kaydırma girdisi (Birdie SwipeInput ile aynı anlam): dx, dy 640 px referans yükseklikte ekran pikseli (yukarı = dy < 0),
    // speed px/ms, dist = dokunuşun topun ekrandaki merkezine uzaklığı, R = isabet yarıçapı.
    public struct Kaydirma { public float dx, dy, speed, dist, R; public bool tap, curved; }

    public class Sporcu
    {
        public int taraf, no;             // no 0 = çiftin sağ oyuncusu (kendi bakışına göre), 1 = sol
        public bool insan;
        public float x, y, vx, vy, tx, ty;
        public float hiz = 4.8f, beceri = .6f;
        public float yanX;                // bu sayıda tuttuğu yarı (x işareti); servis atan o sayıda attığı yanda kalır
        // Görünüm için: son vuruş, el, salınım sayacı (1 → 0), hazırlanılan vuruş.
        public Vurus vurus, hazir; public bool ters; public float sw, hazirT = -1;
        public float split;               // rakip vururken küçük sıçrama (1 → 0)
        public bool duvarCikisi;          // son vuruş cam sonrası alındı (klip seçimi)
    }

    public class MacAyar
    {
        public SkorAyar skor = new SkorAyar { altinPuan = true, setOyun = 4, kazanilacakSet = 1, tieBreak = 5 };   // mobil kısa maç; mağaza sürümü ayarı sonra
        public uint tohum = 1;
        public bool kolay = true;         // yardım kademesi: geniş erişim, derin yavaşlama (Birdie "Kolay")
        public bool insanBot;             // oyuncuyu da yapay zekâ oynatır (bot maçı, vitrin)
        public float ortakBeceri = .6f, rakipBeceri = .5f, insanBeceri = .6f;
        public int ilkServis = 0;
    }

    public class Mac
    {
        public readonly Top top = new Top();
        public readonly Kural kural = new Kural();
        public readonly Skor skor = new Skor();
        public readonly Sporcu[] s = new Sporcu[4];   // 0 oyuncu, 1 ortak (taraf 0); 2, 3 rakip çift (taraf 1)
        public readonly bool[] filede = new bool[2];  // çift file önünde mi (hücum konumu)
        public MacAyar ayar;
        public Faz faz; public float saat, araT; public int servisHak, servisci;
        public int ralliVurus, toplamVurus, sayiNo;

        // Olay kuyruğu: görünüm her kare okur, sonra OlaylariBosalt çağırır.
        public readonly Olgu[] olgu = new Olgu[32]; public int olguN;
        public void OlaylariBosalt() { olguN = 0; }
        void Yay(Ev e, int kim, float x, float y, float z, float a) { if (olguN >= olgu.Length) return; olgu[olguN] = new Olgu { tur = e, kim = kim, x = x, y = y, z = z, a = a }; olguN++; }

        // Tahmin: son vuruştan itibaren topun yolu (120 Hz örnek). Hakemin kopyası da ileri sarılır ki "top ne zamana kadar oyunda" bilinsin.
        const int TN = 600; const float TDT = Top.DT * 2;
        readonly float[] px = new float[TN], py = new float[TN], pz = new float[TN], pvz = new float[TN]; readonly byte[] psek = new byte[TN]; readonly bool[] pduvar = new bool[TN];
        int pN; float pBas; readonly Top gTop = new Top(); readonly Kural gKural = new Kural();
        // Plan: karşılayan çiftte topu kim, nerede, ne zaman alacak.
        public int alan = -1; public float planT, planX, planY, planZ; public bool planVole, planDuvar, planYetisir; public float planBaski;   // baski: yetişmek için gereken hız / sporcunun hızı (0 rahat, 1 son anda)

        uint rs;
        float R01() { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs & 0xFFFFFF) / (float)0x1000000; }
        float Gauss() { return (R01() + R01() + R01() - 1.5f) * 1.4f; }
        static float Hyp(float a, float b) { return (float)Math.Sqrt(a * a + b * b); }
        static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

        public Mac(MacAyar a)
        {
            ayar = a; rs = a.tohum * 2654435761u | 1u; top.tohum = rs ^ 0x9E3779B9u | 1u;
            for (int i = 0; i < 4; i++) s[i] = new Sporcu { taraf = i / 2, no = i % 2 };
            s[0].insan = true; s[0].beceri = a.insanBeceri; s[1].beceri = a.ortakBeceri; s[2].beceri = s[3].beceri = a.rakipBeceri;
            skor.Sifirla(a.skor, a.ilkServis);
            ServisKur(.6f);
        }

        // ---- Konum ----
        // Taraf 0'ın sağı +x, taraf 1'in sağı −x (Kort.ServisKutusunda ile aynı kural).
        static float SagX(int taraf) { return taraf == 0 ? 1f : -1f; }
        static float YSign(int taraf) { return taraf == 0 ? -1f : 1f; }
        const float EV_FILE = 2.7f, EV_DIP = 8.1f, EV_X = 2.5f, TEPKI = .27f;

        void EvKonumu(Sporcu a, out float x, out float y)
        {
            x = a.yanX * EV_X; y = YSign(a.taraf) * (filede[a.taraf] ? EV_FILE : EV_DIP);
            // Çift birlikte kayar: top hangi yandaysa ikisi de o yana yarım adım kapanır (ortayı açık bırakmamak için).
            if (faz == Faz.Ralli) x += Clamp(top.x * .28f, -1.1f, 1.1f);
            x = Clamp(x, -4.5f, 4.5f);
        }

        void ServisKur(float bekle)
        {
            faz = Faz.ServisBekle; araT = bekle; servisHak = 2; ralliVurus = 0; alan = -1;
            int st = skor.ServisciTaraf; servisci = st * 2 + skor.ServisciOyuncu; bool sag = skor.ServisSagdan;
            for (int i = 0; i < 4; i++) s[i].yanX = SagX(s[i].taraf) * (s[i].no == 0 ? 1 : -1);
            // Servis atan o sayıda attığı yanda kalır; ortağı öbür yarıyı alır.
            var sv = s[servisci]; var so = s[st * 2 + (1 - sv.no)];
            sv.yanX = SagX(st) * (sag ? 1 : -1); so.yanX = -sv.yanX;
            filede[st] = true; filede[1 - st] = false;
            for (int i = 0; i < 4; i++) { float hx, hy; EvKonumu(s[i], out hx, out hy); s[i].tx = hx; s[i].ty = hy; s[i].hazirT = -1; s[i].hazir = Vurus.Yok; }
            sv.tx = sv.yanX * 2.2f; sv.ty = YSign(st) * (Kort.SERVIS_CIZGI + .35f);
            ServisTopu();
        }
        void ServisTopu() { var sv = s[servisci]; top.Koy(sv.tx + SagX(sv.taraf) * .35f, sv.ty, .85f); top.durdu = true; }

        // ---- Erişim ----
        // Raket kolu ~1,2 m (Kolay 1,5); alçak topa uzanma daha geniş. Baş üstü 2,9 m'ye kadar (sıçrayarak).
        public bool Erisim(Sporcu a, out bool uzanma)
        {
            uzanma = false;
            if (faz != Faz.Ralli || !kural.canli || kural.vuran == a.taraf || top.disarda) return false;
            if (Kort.TarafOf(top.y) != a.taraf || top.z < .15f || top.z > 2.9f) return false;
            if (kural.servis && kural.sek == 0) return false;                       // servis sekmeden karşılanmaz
            if (kural.servis && a != Karsilayan()) return false;                     // servisi yalnız çaprazdaki karşılar
            float d = Hyp(top.x - a.x, top.y - a.y), r1 = a.insan && ayar.kolay ? 1.5f : 1.2f, r2 = a.insan && ayar.kolay ? 2.2f : 1.8f;
            if (d <= r1) return true;
            if (d <= r2 && top.z < 1.4f) { uzanma = true; return true; }
            return false;
        }
        Sporcu Karsilayan() { int rt = 1 - kural.vuran; return s[rt * 2 + (kural.servisSagdan ? 0 : 1)]; }

        // ---- Vuruş penceresi (Birdie ile aynı sabitler) ----
        public const float PENCERE_KOLAY = .45f, PENCERE_USTA = .6f, PENCERE_IN = .12f, PENCERE_OUT = .15f, PENCERE_VURUS_OUT = .05f;
        public float pencereK = 1; bool pencereVurus, pencereAcik;
        void PencereAdim(float dt)
        {
            bool uz; bool pencere = !ayar.insanBot && Erisim(s[0], out uz);
            if (pencere && !pencereAcik) Yay(Ev.Pencere, 0, top.x, top.y, top.z, 0);
            pencereAcik = pencere;
            float taban = ayar.kolay ? PENCERE_KOLAY : PENCERE_USTA, hedef = pencere ? taban : 1, aralik = 1 - taban;
            if (pencere) pencereVurus = false;
            if (pencereK > hedef) pencereK = Math.Max(hedef, pencereK - aralik * dt / PENCERE_IN);
            else if (pencereK < hedef) pencereK = Math.Min(hedef, pencereK + aralik * dt / (pencereVurus ? PENCERE_VURUS_OUT : PENCERE_OUT));
        }

        // ---- Döngü ----
        float birikim;
        // dt: gerçek kare süresi. Pencere çarpanı içeride uygulanır; fizik 240 Hz sabit adımla ilerler.
        public void Guncelle(float dt)
        {
            if (faz == Faz.Bitti) return;
            PencereAdim(dt);
            birikim += dt * pencereK; int n = 0;
            while (birikim >= Top.DT && n++ < 16) { birikim -= Top.DT; Adim(); }
            if (birikim > Top.DT) birikim = 0;   // uzun kare (duraklama dönüşü): arayı kapatmaya çalışma
        }

        void Adim()
        {
            const float dt = Top.DT; saat += dt;
            for (int i = 0; i < 4; i++) Yuru(s[i], dt);
            switch (faz)
            {
                case Faz.ServisBekle:
                    ServisTopu();
                    if (araT > 0) { araT -= dt; if (araT <= 0) Yay(Ev.ServisHazir, servisci, top.x, top.y, top.z, servisHak); break; }
                    var sv = s[servisci];
                    if ((!sv.insan || ayar.insanBot) && Hyp(sv.x - sv.tx, sv.y - sv.ty) < .3f) YzServis(sv);
                    break;
                case Faz.Ralli:
                    top.Adim();
                    for (int k = 0; k < top.temasN; k++)
                    {
                        var t = top.temas[k];
                        Yay(t.yuzey == Yuzey.Zemin ? Ev.Zemin : t.yuzey == Yuzey.Cam ? Ev.Cam : t.yuzey == Yuzey.Tel ? Ev.Tel : t.yuzey == Yuzey.File ? Ev.File : t.yuzey == Yuzey.Bant ? Ev.Bant : Ev.Disari, -1, t.x, t.y, t.z, t.hiz);
                        Karar kr = kural.TemasAl(ref t);
                        if (kr != Karar.Yok) { KararUygula(kr); return; }
                        if (t.yuzey == Yuzey.Bant || t.yuzey == Yuzey.File) Tahmin();   // file topun yolunu değiştirdi
                    }
                    if (alan >= 0) { var a = s[alan]; if (!a.insan || ayar.insanBot) YzVurusDene(a); }
                    // Güvenlik: hakemin karar veremediği bir durumda (olmamalı) ralli asılı kalmasın.
                    if (top.durdu && kural.canli) { durTemas.x = top.x; durTemas.y = top.y; KararUygula(kural.TemasAl(ref durTemas) == Karar.Yok ? Karar.Let : Karar.Sayi); }
                    break;
                case Faz.Ara:
                    araT -= dt;
                    if (araT <= 0) { if (skor.MacBitti) { faz = Faz.Bitti; Yay(Ev.Mac, skor.MacKazanan, 0, 0, 0, 0); } else ServisKur(.5f); }
                    break;
            }
            for (int i = 0; i < 4; i++) { var a = s[i]; if (a.sw > 0) a.sw = Math.Max(0, a.sw - dt * 3.2f); if (a.split > 0) a.split = Math.Max(0, a.split - dt * 3.5f); }
        }
        Temas durTemas = new Temas { yuzey = Yuzey.Zemin };

        void Yuru(Sporcu a, float dt)
        {
            float dx = a.tx - a.x, dy = a.ty - a.y, d = Hyp(dx, dy);
            float hedef = Math.Min(a.hiz, d * 7f), ivme = 18f;   // varışta yumuşak dur; padelde mesafe kısa, ivme yüksek (küçük adımlar)
            float hx = d > 1e-3f ? dx / d * hedef : 0, hy = d > 1e-3f ? dy / d * hedef : 0;
            float ex = hx - a.vx, ey = hy - a.vy, e = Hyp(ex, ey), m = ivme * dt;
            if (e > m) { ex *= m / e; ey *= m / e; }
            a.vx += ex; a.vy += ey; a.x += a.vx * dt; a.y += a.vy * dt;
            a.x = Clamp(a.x, -4.6f, 4.6f);
            float ys = YSign(a.taraf); float ay = Clamp(a.y * ys, .5f, 9.6f); if (faz == Faz.ServisBekle && a == s[servisci]) ay = Clamp(a.y * ys, Kort.SERVIS_CIZGI + .2f, 9.6f);
            a.y = ay * ys;
        }

        void KararUygula(Karar kr)
        {
            alan = -1; pencereAcik = false;
            if (kr == Karar.Let) { Yay(Ev.Let, kural.vuran, top.x, top.y, top.z, 0); faz = Faz.ServisBekle; araT = .7f; HazirSifirla(); return; }
            if (kr == Karar.ServisHata)
            {
                servisHak--;
                if (servisHak > 0) { Yay(Ev.ServisHata, kural.vuran, top.x, top.y, top.z, (float)kural.neden); olgu[olguN - 1].neden = kural.neden; faz = Faz.ServisBekle; araT = .8f; HazirSifirla(); return; }
                Yay(Ev.CiftHata, kural.vuran, top.x, top.y, top.z, 0);
                SayiVer(1 - kural.vuran, kural.neden); return;
            }
            SayiVer(kural.kazanan, kural.neden);
        }
        void HazirSifirla() { for (int i = 0; i < 4; i++) { s[i].hazirT = -1; s[i].hazir = Vurus.Yok; } var sv = s[servisci]; sv.tx = sv.yanX * 2.2f; sv.ty = YSign(sv.taraf) * (Kort.SERVIS_CIZGI + .35f); }

        public int sonKazanan = -1; public Neden sonNeden;
        void SayiVer(int taraf, Neden n)
        {
            sonKazanan = taraf; sonNeden = n; sayiNo++;
            Yay(Ev.Sayi, taraf, top.x, top.y, top.z, ralliVurus); olgu[olguN - 1].neden = n;
            Olay o = skor.SayiVer(taraf);
            if ((o & Olay.Oyun) != 0) Yay(Ev.Oyun, skor.OlayTaraf, 0, 0, 0, 0);
            if ((o & Olay.Set) != 0) Yay(Ev.Set, skor.OlayTaraf, 0, 0, 0, 0);
            faz = Faz.Ara; araT = (o & (Olay.Oyun | Olay.Set)) != 0 ? 1.6f : 1.1f;
            for (int i = 0; i < 4; i++) { s[i].tx = s[i].x; s[i].ty = s[i].y; s[i].hazirT = -1; }
        }

        // ---- Vuruş ----
        // Tüm vuruşların tek çıkışı (oyuncu, ortak, rakip, servis). sapma: hedefe eklenecek hata (m, standart sapma).
        void Vur(Sporcu a, Vurus tur, float tx, float ty, float guc, float sapma, Isabet isabet)
        {
            bool servis = tur == Vurus.Servis;
            float hx = tx + Gauss() * sapma, hy = ty + Gauss() * sapma * 1.3f;
            // Hedef hep karşı yarıda kalsın (hata topu fileye ya da dışarı taşıyabilir; kendi sahasına nişan almaz).
            float ys = YSign(a.taraf); if (hy * ys > -.4f) hy = -.4f * ys;
            float vx, vy, vz, wx, wy, wz;
            Atis.Coz(tur, top.x, top.y, top.z, hx, hy, guc, out vx, out vy, out vz, out wx, out wy, out wz);
            vz += Gauss() * sapma * .8f;   // yükseklik hatası: fileye takılan ve uzun kaçan toplar buradan doğar
            top.durdu = false; top.yuvar = false; top.vx = vx; top.vy = vy; top.vz = vz; top.wx = wx; top.wy = wy; top.wz = wz;
            a.duvarCikisi = !servis && kural.duvarSonrasi;
            if (servis) kural.ServisBasla(a.taraf, skor.ServisSagdan); else kural.Vurus(a.taraf);
            a.vurus = tur; a.sw = 1; a.hazirT = -1; a.hazir = Vurus.Yok;
            a.ters = !servis && (top.x - a.x) * SagX(a.taraf) < -.05f;   // top gövdenin solundaysa ters el (raket hep sağ elde)
            ralliVurus++; toplamVurus++;
            Yay(Ev.Vurus, Array.IndexOf(s, a), top.x, top.y, top.z, top.Hiz()); olgu[olguN - 1].vurus = tur; olgu[olguN - 1].isabet = isabet;
            if (a.insan) pencereVurus = true;
            // Çiftin konumu: lob ve chiquita fileye çıkış vuruşudur; servis atan da çıkar. Sert/derin vuruşta olduğu yerde kalır.
            // Chiquita ve blok yerinde bırakır: fileyi ancak rakibi geri iten vuruş (lob) ya da rakip dipteyken derin vuruş kazandırır.
            if (tur == Vurus.Globo || tur == Vurus.Servis || tur == Vurus.Volea || tur == Vurus.Bandeja || tur == Vurus.Vibora || tur == Vurus.Remate) filede[a.taraf] = true;
            else if ((tur == Vurus.Drive || tur == Vurus.Sert || tur == Vurus.Bajada) && !filede[1 - a.taraf]) filede[a.taraf] = true;
            // Rakip vururken küçük sıçrama (split step): karşı çift hazırlanır.
            for (int i = 0; i < 4; i++) if (s[i].taraf != a.taraf) s[i].split = 1;
            Tahmin();
        }

        // Topun yolunu ileri sar ve karşılayan çift için plan yap.
        void Tahmin()
        {
            top.Kopyala(gTop); kural.Kopyala(gKural); pBas = saat; pN = 0;
            for (int i = 0; i < TN; i++)
            {
                bool bitti = false;
                for (int k = 0; k < 2 && !bitti; k++)
                {
                    gTop.Adim();
                    for (int j = 0; j < gTop.temasN; j++) if (gKural.TemasAl(ref gTop.temas[j]) != Karar.Yok) { bitti = true; break; }
                    if (gTop.durdu) bitti = true;
                }
                if (bitti) break;
                px[i] = gTop.x; py[i] = gTop.y; pz[i] = gTop.z; pvz[i] = gTop.vz; psek[i] = (byte)gKural.sek; pduvar[i] = gKural.duvarSonrasi; pN = i + 1;
            }
            Planla();
        }

        void Planla()
        {
            int rt = 1 - kural.vuran; alan = -1; planYetisir = false;
            float enIyi = 1e9f, enBas = 1; int enI = -1, enA = -1; float gec = saat - pBas;
            for (int ai = 0; ai < 2; ai++)
            {
                var a = s[rt * 2 + ai];
                if (kural.servis && a != Karsilayan()) continue;
                for (int i = 0; i < pN; i += 2)
                {
                    float t = (i + 1) * TDT - gec; if (t < .08f) continue;
                    if (Kort.TarafOf(py[i]) != rt || pz[i] < .3f || pz[i] > 2.75f) continue;
                    bool vole = psek[i] == 0; if (vole && kural.servis) continue;
                    float d = Math.Max(0, Hyp(px[i] - a.x, py[i] - a.y) - .9f);  // gövde topa 0,9 m'ye gelsin yeter
                    float bas = d / (a.hiz * Math.Max(.03f, t - TEPKI));          // tepki payı: rakibin vuruşunu okuma süresi
                    if (bas > 1) continue;
                    float m;
                    if (vole)
                    {   // Vole/baş üstü: file önündeki için doğal; dipteki oyuncu topu sektirmeyi yeğler.
                        // Baş üstü (bandeja/víbora/smaç) servis çizgisinin gerisine kadar alınır: lobu sektirmek fileyi kaybettirir.
                        float yf = Math.Abs(py[i]); bool ust = pz[i] > 1.9f;
                        m = (yf < (ust ? 7.6f : 6f) ? (ust ? .3f : .35f) : 2.2f) + Math.Abs(pz[i] - (ust ? 2.4f : 1.4f)) * .35f + t * .15f;
                        if (pz[i] < .7f) m += 1.2f;                                // diz altı vole zordur
                        if (ust && pvz[i] > 0) m += 1f;                            // yükselen topa baş üstü vurulmaz
                    }
                    else
                    {   // Sektikten sonra: bel hizası ve top alçalırken en rahat; cam sonrası da olur (duvar çıkışı).
                        m = .5f + Math.Abs(pz[i] - .95f) * .9f + (pvz[i] > 0 ? .25f : 0) + (pduvar[i] ? .15f : 0);
                        if (Math.Abs(py[i]) > 9.3f || Math.Abs(px[i]) > 4.5f) m += .8f; // cama yapışık top
                    }
                    m += d * .12f + bas * .7f;                                    // uzağa ve son ana kalan koşu
                    if (m < enIyi) { enIyi = m; enI = i; enA = rt * 2 + ai; enBas = bas; }
                }
            }
            if (enA < 0)
            {   // Kimse yetişemiyor: en yakın olan yine de koşar (görüntü: uzanır, kaçırır).
                int son = -1; for (int i = pN - 1; i >= 0; i--) if (Kort.TarafOf(py[i]) == rt) { son = i; break; }
                if (son < 0) return;
                float da = Hyp(px[son] - s[rt * 2].x, py[son] - s[rt * 2].y), db = Hyp(px[son] - s[rt * 2 + 1].x, py[son] - s[rt * 2 + 1].y);
                enA = rt * 2 + (da <= db ? 0 : 1); if (kural.servis) enA = Array.IndexOf(s, Karsilayan()); enI = son;
            }
            else planYetisir = true;
            alan = enA; planT = pBas + (enI + 1) * TDT; planX = px[enI]; planY = py[enI]; planZ = pz[enI]; planVole = psek[enI] == 0; planDuvar = pduvar[enI]; planBaski = planYetisir ? enBas : 1;
            var al = s[alan]; float ysn = YSign(rt);
            // Duruş: top gövdenin yanında (yarım kol) ve biraz önünde kalsın; forehand yanı yeğlenir.
            float yan = planX - al.x > 0 ? -.45f : .45f; if (Math.Abs(planX - al.x) < .3f) yan = -SagX(rt) * .45f;
            al.tx = Clamp(planX + yan, -4.6f, 4.6f); al.ty = planY + ysn * .25f;
            al.hazirT = planT; al.hazir = planZ > 1.9f ? Vurus.Bandeja : planVole ? Vurus.Volea : Vurus.Drive;
            // Top çiftin üstünden aşıp dipte alınacaksa çift geri çekilir; karşı çift fileyi alır.
            if (!planVole && Math.Abs(planY) > 6.2f) { if (filede[rt]) filede[1 - rt] = true; filede[rt] = false; }
            for (int i = 0; i < 4; i++) { if (i == alan) continue; float hx, hy; EvKonumu(s[i], out hx, out hy); s[i].tx = hx; s[i].ty = hy; }
        }

        // ---- Yapay zekâ ----
        void YzServis(Sporcu a)
        {
            bool sag = skor.ServisSagdan; float xs = (a.taraf == 0 ? !sag : sag) ? 1f : -1f;   // hedef kutunun x işareti
            // Hedef: kutunun cam tarafı ya da T; ikinci serviste kutunun ortası ve daha yavaş.
            float tx = xs * (servisHak == 2 ? (R01() < .6f ? 3.9f : 1.0f) : 2.5f), ty = -YSign(a.taraf) * (servisHak == 2 ? 5.9f : 5.0f);
            faz = Faz.Ralli;
            Vur(a, Vurus.Servis, tx, ty, servisHak == 2 ? 1f : .85f, .25f + (1 - a.beceri) * .5f, Isabet.Iyi);
        }

        void YzVurusDene(Sporcu a)
        {
            bool uz; if (!Erisim(a, out uz)) return;
            // Planlanan ana gelindiyse ya da top erişimden çıkmak üzereyse vur.
            float d = Hyp(top.x - a.x, top.y - a.y), yaklasma = (top.x - a.x) * top.vx + (top.y - a.y) * top.vy;
            if (saat < planT - .012f && !(yaklasma > 0 && d > 1.0f)) return;
            Vurus tur; float tx, ty; YzSec(a, out tur, out tx, out ty);
            // Hata: beceri, gelen topun hızı ve uzanma. Zayıf oyuncu ara sıra topu ıskalar gibi kötü vurur.
            // Baskı: son anda yetişilen top bazen hiç alınamaz (raket geç kalır); alınırsa da kontrol düşer. Padelde sayıyı
            // çoğu kez bu "zorlanmış hata" getirir: ayağa vole, cama yapışan top, üstünden aşan lob.
            float zor = top.Hiz() * .02f + (uz ? .45f : 0) + planBaski * .8f + (kural.sek == 0 && top.z < .7f ? .5f : 0) + (kural.duvarSonrasi ? .2f : 0);
            if (R01() < Clamp((planBaski - .5f) * 1.5f, 0, .75f) + (1 - a.beceri) * .04f) { alan = -1; return; }
            float sapma = .2f + (1 - a.beceri) * (.6f + zor) + zor * .2f;
            if (R01() < (1 - a.beceri) * (.08f + zor * .2f)) sapma += 1.4f;
            Vur(a, tur, tx, ty, 1f, sapma, Isabet.Iyi);
        }

        void YzSec(Sporcu a, out Vurus tur, out float tx, out float ty)
        {
            int rt = 1 - a.taraf; bool rakipFilede = filede[rt]; float ys = -YSign(a.taraf);   // hedef yarının y işareti
            float yf = Math.Abs(top.y), z = top.z, r = R01(); bool vole = kural.sek == 0;
            // Hedef x: rakiplerin arası (orta) ya da köşe; biraz da kişiye (ayağına).
            float kose = (R01() < .5f ? -1 : 1) * 3.6f, orta = (R01() - .5f) * 1.2f;
            if (z > 1.9f && yf < 7f)
            {   // Baş üstü: yüksek ve file yakınında smaç, değilse bandeja/víbora ile fileyi koru.
                if (z > 2.15f && yf < 4.2f && r < .35f + a.beceri * .3f) { tur = Vurus.Remate; tx = orta * 2; ty = ys * 5.2f; }
                else if (r < .3f) { tur = Vurus.Vibora; tx = kose; ty = ys * 7.6f; }
                else { tur = Vurus.Bandeja; tx = kose * .9f; ty = ys * 8.2f; }
            }
            else if (vole && yf < 6f)
            {
                if (r < .12f && !rakipFilede) { tur = Vurus.Dejada; tx = kose * .7f; ty = ys * 1.6f; }
                else { tur = Vurus.Volea; tx = r < .5f ? kose : orta; ty = ys * (rakipFilede ? 3.2f : 7.4f); }
            }
            else if (kural.duvarSonrasi && z > 1.6f && r < .3f) { tur = Vurus.Bajada; tx = orta * 2; ty = ys * 7f; }
            else if (rakipFilede)
            {   // Savunmadan çıkış: lob ile fileyi geri al, chiquita ile ayağa oynat, arada sert geçiş dene.
                if (r < .5f) { tur = Vurus.Globo; tx = kose * .85f; ty = ys * 8.3f; }
                else if (r < .82f) { tur = Vurus.Chiquita; tx = orta; ty = ys * 3.0f; }
                else { tur = Vurus.Sert; tx = r < .91f ? orta : kose; ty = ys * 7.6f; }
            }
            else
            {
                if (r < .7f) { tur = Vurus.Drive; tx = kose; ty = ys * 7.6f; }
                else if (r < .9f) { tur = Vurus.Globo; tx = kose * .85f; ty = ys * 8.3f; }
                else { tur = Vurus.Sert; tx = orta; ty = ys * 7.8f; }
            }
        }

        // ---- Oyuncu girdisi ----
        // Kaydırmadan tür + hedef. Canlı önizleme ve gerçek vuruş aynı fonksiyonu kullanır (Birdie ShotPlan ilkesi).
        public Vurus KaydirmaTuru(Kaydirma sw)
        {
            float z = top.z, yf = Math.Abs(top.y), sp = sw.speed; bool asagi = sw.dy > 0, vole = kural.sek == 0, rakipFilede = filede[1];
            if (z > 1.9f)
            {
                if (asagi) return Vurus.Dejada;
                if (sw.tap) return Vurus.Bandeja;
                if (sp > 1.7f) return kural.duvarSonrasi ? Vurus.Bajada : Vurus.Remate;
                if (sw.curved) return Vurus.Vibora;
                return sp < .75f ? Vurus.Dejada : Vurus.Bandeja;
            }
            if (vole && yf < 6f)
            {
                if (asagi) return Vurus.Blok;
                if (sw.tap) return Vurus.Volea;
                if (sp < .75f) return Vurus.Dejada;
                return Vurus.Volea;
            }
            if (asagi) return Vurus.Blok;
            if (sw.tap) return rakipFilede ? Vurus.Globo : Vurus.Drive;
            if (sp > 1.7f) return kural.duvarSonrasi && z > 1.5f ? Vurus.Bajada : Vurus.Sert;
            if (sp < .75f) return Vurus.Globo;
            return rakipFilede ? Vurus.Chiquita : Vurus.Drive;
        }

        public bool Kaydir(Kaydirma sw)
        {
            var a = s[0]; bool uz; if (!Erisim(a, out uz)) return false;
            Vurus tur = KaydirmaTuru(sw); var t = Atis.Tanim(tur);
            // Yön = parmağın yönü: top vuruş noktasından o doğrultuda gider (Birdie 2026-11-22 "yön tutarlılığı").
            float r = sw.tap ? 0 : Clamp(sw.dx / Math.Max(50, Math.Abs(sw.dy)), -1.3f, 1.3f);
            float ty = t.derin, tx = Clamp(top.x + r * (ty - top.y) * .75f, -4.4f, 4.4f);
            float cq = sw.R > 0 ? sw.dist / sw.R : 0;
            Isabet q = sw.tap ? Isabet.Iyi : cq < .4f ? Isabet.TamOrta : cq <= 1 || ayar.kolay ? Isabet.Iyi : Isabet.Kotu;
            if (uz && q == Isabet.TamOrta) q = Isabet.Iyi;
            float sapma = (q == Isabet.TamOrta ? .12f : q == Isabet.Iyi ? .4f : 1.1f) + (uz ? .45f : 0);
            float guc = (tur == Vurus.Sert || tur == Vurus.Remate || tur == Vurus.Volea) ? Clamp(.85f + (sw.speed - 1.7f) * .2f, .85f, 1.15f) * (q == Isabet.TamOrta ? 1.06f : 1) : 1;
            Vur(a, tur, tx, ty, guc, sapma, q);
            return true;
        }

        // Servis: kaydırmanın yönü kutunun içinde hedefi, hızı servisin hızını verir. Yalnız oyuncu servis sırasındayken.
        public bool KaydirServis(float dx, float dy, float speed)
        {
            var a = s[0]; if (faz != Faz.ServisBekle || araT > 0 || servisci != 0 || ayar.insanBot) return false;
            bool sag = skor.ServisSagdan; float xs = !sag ? 1f : -1f;
            float r = Clamp(dx / Math.Max(50, Math.Abs(dy)), -1f, 1f);
            float tx = Clamp(xs * 2.5f + r * 2.2f, xs > 0 ? .3f : -4.6f, xs > 0 ? 4.6f : -.3f);
            float ty = Clamp(4.6f + speed * .7f, 3.5f, 6.5f);
            faz = Faz.Ralli;
            Vur(a, Vurus.Servis, tx, ty, Clamp(.8f + speed * .15f, .8f, 1.15f), ayar.kolay ? .2f : .35f, Isabet.Iyi);
            return true;
        }
    }
}
