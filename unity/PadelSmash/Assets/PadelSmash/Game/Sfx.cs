// Ses: ses dosyası yok, her ses kodla sentezlenir (Birdie Synth kalıbı: çevrimdışı örnek örnek hesap → AudioClip önbelleği).
// İlk iskelet (2026-12-08) tek "pop" ile her vuruşu aynı çalıyordu. 2026-12-10 his turu (yasin TestFlight 1: "kesme, backhand,
// drop, slice, smash vuruşları ayırt edebilmeliyiz", "Zemin ve top hissi çok kritik"):
//  - Vuruş sesi VurusImza tablosundan (Game/VurusImza.cs), tür × el = 26 klip, Build'de bir kez sentezlenir. Katmanlar: raket
//    gövdesi (kısa sönümlü sinüs, 12 ms'de %12 yukarıdan iner: "toc"un saldırısı), ikinci kısmi, yüz tıkı (bant gürültü), kesikte
//    sıyırma (süpürülen bant gürültü), smaçta alt gümbürtü + tiz çatlama; sonda 18 ms'lik tek yansıma (cam kutu kort hissi).
//    Her katman ayrı tepeye normalize edilip tablodaki kazançla karışır ki tablo değerleri gerçekten karışım oranı olsun.
//  - Zemin: kumlu suni çim: pes, yumuşak "tup" + alçak geçiren kum hışırtısı + kısık top "pong"u; sert kort "tak"ı değil.
//    Cam: parlak ama kısa (üç kısmi, hızlı sönüm) + panelin alçak "tum"u. Tel: 7 düzensiz metal tıkırtı (iki çeşit, sırayla).
//  - Ses havuzu: 6 yakın + 4 uzak AudioSource. Eskiden tek kaynakta PlayOneShot öncesi pitch değişiyordu; üst üste binen sesin
//    perdesi de kayıyordu. Uzak (kortun karşı yarısı, dünya z > 0) kaynaklar %60 kazanç ve 3,2 kHz alçak geçiren süzgeçle
//    çalar (Birdie'de rakip vuruşu kuralı): oyuncu kendi tarafını önde duyar.
//  - Çalma anında bellek ayrılmaz: klipler Build'de hazır, kaynak seçimi döngüyle.
using UnityEngine;
using VT = PadelSmash.Core.Vurus;

namespace PadelSmash.Game
{
    public class Sfx : MonoBehaviour
    {
        const int HZ = 44100;
        const int YAKIN_N = 6, UZAK_N = 4;
        const float UZAK_KAZANC = .6f, UZAK_SUZGEC_HZ = 3200f;
        const float YANSIMA_SN = .018f, YANSIMA_KAZANC = .14f;   // cam kutu kortun kısa geri yansıması
        AudioSource[] yakin, uzak; int yakinI, uzakI;
        AudioClip pop, zemin, cam, file, sayi, isabet; AudioClip[] tel; int telI;
        AudioClip[] vurus;   // Imza.Indeks sırasıyla
        uint rnd = 2463534242u;

        System.Collections.IEnumerator VurusUret()
        {
            for (int i = 0; i < vurus.Length; i++) { if (vurus[i] == null) vurus[i] = ImzaSesi("vurus" + i, Imza.AlIndeks(i)); if (i % 2 == 1) yield return null; }
        }

        public static Sfx Build(Transform parent)
        {
            SesArabellek();   // ilk AudioSource ve AudioClip'ten ÖNCE (Reset ses sistemini yeniden kurar)
            var g = new GameObject("ses"); g.transform.SetParent(parent, false); var s = g.AddComponent<Sfx>();
            s.yakin = new AudioSource[YAKIN_N]; s.uzak = new AudioSource[UZAK_N];
            for (int i = 0; i < YAKIN_N; i++) s.yakin[i] = Kaynak(g);
            for (int i = 0; i < UZAK_N; i++)
            {   // Süzgeç GameObject'teki tüm kaynaklara uygulanır; her uzak kaynak kendi çocuğunda.
                var u = new GameObject("uzak" + i); u.transform.SetParent(g.transform, false);
                s.uzak[i] = Kaynak(u); var lp = u.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = UZAK_SUZGEC_HZ;
            }
            s.pop = Uret("pop", 420, 180, .07f, 0, 26); s.sayi = Uret("sayi", 660, 990, .22f, 0, 8);
            // Vuruş sesleri kareye bölünür (2026-12-13, performans taraması B3): eskiden hepsi açılışta tek karede sentezleniyordu
            // (uzun kare). Açılış ekranı sürerken kare başına 2 klip; maç ondan önce başlarsa eksik ses çalındığı anda üretilir (Vurus).
            s.vurus = new AudioClip[Imza.Sayi]; s.StartCoroutine(s.VurusUret());
            s.zemin = s.ZeminSesi(); s.cam = s.CamSesi(); s.file = s.FileSesi(); s.isabet = s.IsabetSesi();
            s.tel = new AudioClip[] { s.TelSesi(1), s.TelSesi(2) };
            // Seyirci (tur 5f): GERÇEK kayıtlar (Resources/ses, hepsi CC0; kaynaklar tool/ses/README.md). Kendi iki kaynağından çalar ki
            // vuruş seslerinin kanalını kesmesin; ikinci kaynak döngü (mırıltı).
            s.alkisK = Kaynak(g); s.miriltiK = Kaynak(g); s.miriltiK.loop = true; s.miriltiK.volume = 0;
            s.kibar = new[] { Ses("alkis_kibar_1"), Ses("alkis_kibar_2"), Ses("alkis_kibar_3"), Ses("alkis_kibar_4") }; s.orta = new[] { Ses("alkis_orta_1"), Ses("alkis_orta_2") }; s.buyuk = Ses("alkis_buyuk_1"); s.miriltiK.clip = Ses("mirilti");
            return s;
        }

        AudioSource alkisK, miriltiK; AudioClip[] kibar, orta; AudioClip buyuk; int alkisI; float miriltiH;
        static AudioClip Ses(string ad) { return Resources.Load<AudioClip>("ses/" + ad); }
        // boy: 0 kibar, 1 orta, 2 büyük (maç sonu).
        public void Alkis(int boy, float duzey)
        {
            var c = boy == 2 ? buyuk : boy == 1 ? orta[alkisI++ % orta.Length] : kibar[alkisI++ % kibar.Length]; if (c == null) return;
            alkisK.clip = c; alkisK.volume = duzey; alkisK.pitch = 1f + Oynat(.03f); alkisK.Play();
        }
        // Tribün mırıltısının hedef düzeyi; yumuşak izlenir (maç başında girer, kritik sayıda susar, menüde kapanır).
        public void Mirilti(float hedef) { miriltiH = hedef; if (hedef > 0 && !miriltiK.isPlaying && miriltiK.clip != null) miriltiK.Play(); }
        void Update()
        {
            if (miriltiK == null || !miriltiK.isPlaying) return;
            miriltiK.volume = Mathf.MoveTowards(miriltiK.volume, miriltiH, Time.unscaledDeltaTime * .5f); if (miriltiK.volume <= 0 && miriltiH <= 0) miriltiK.Stop();
        }

        // Ses arabelleği (2026-12-11, girdi gecikmesi turu; Birdie Kalite.SesArabellek 2026-11-06 kararının karşılığı). Vuruş sesi
        // önceden sentezli ve temas karesinde Play ile çalıyor (kuyruk yok); kalan gecikme DSP arabelleğinde. Unity'nin varsayılan
        // arabelleği iOS'ta 1024 örnek (48 kHz'de ~21 ms, karışım için iki arabellek ~43 ms); titreşim yerel çağrıyla anında
        // geldiği için ses elde hissedilen darbenin gerisinde kalıyordu. 256 örnek ≈ 5 ms. AudioManager.asset depoda yok
        // (varsayılan), ayar koddan: Sfx.Build ilk ses nesnesinden önce çağırır. Birdie zayıf cihazda (kalite basamağı 0) çıtırtı
        // riski yüzünden dokunmaz; padelde kalite basamağı yok, karşılığı 3 GB altı bellek (iPhone 8 ve öncesi sınıfı, tahmin).
        // Zaten ≤ 256 ise dokunulmaz. Cihazda doğrulanmadı: çıtırtı duyulursa eşik yükseltilir ya da 512'ye çıkılır.
        public static string ArabellekTani = "";
        static void SesArabellek()
        {
            var c = AudioSettings.GetConfiguration(); int once = c.dspBufferSize;
            if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3000) { ArabellekTani = once + " (zayıf cihaz, değişmedi)"; return; }
            if (once > 0 && once <= 256) { ArabellekTani = once + " (değişmedi)"; return; }
            c.dspBufferSize = 256; bool ok = AudioSettings.Reset(c);
            ArabellekTani = once + " -> " + AudioSettings.GetConfiguration().dspBufferSize + (ok ? "" : " (Reset reddedildi)") + " @ " + AudioSettings.outputSampleRate + " Hz";
        }

        static AudioSource Kaynak(GameObject g)
        {
            var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.loop = false; return a;
        }

        void Cal(AudioClip c, float kazanc, float perde, bool uzakMi)
        {
            if (c == null || kazanc <= 0) return;
            AudioSource a = null;
            var dizi = uzakMi ? uzak : yakin; int n = dizi.Length;
            // Boştaki ilk kaynak; hepsi doluysa sıradaki (en eskisi) kesilir.
            int bas = uzakMi ? uzakI : yakinI;
            for (int k = 0; k < n; k++) { var d = dizi[(bas + k) % n]; if (!d.isPlaying) { a = d; break; } }
            if (a == null) a = dizi[bas % n];
            if (uzakMi) uzakI = (bas + 1) % n; else yakinI = (bas + 1) % n;
            a.clip = c; a.volume = Mathf.Clamp01(kazanc * (uzakMi ? UZAK_KAZANC : 1f)); a.pitch = perde; a.Play();
        }

        float Oynat(float genlik)
        {   // ±genlik belirlenimci perde oynaması (xorshift; aynı klip makineli tüfek gibi tekrar etmesin).
            rnd ^= rnd << 13; rnd ^= rnd >> 17; rnd ^= rnd << 5; return ((rnd & 0xFFFF) / 32768f - 1f) * genlik;
        }

        // ---- Eski API (GameRoot ilk sürümü çağırıyor; imzalar korunur) ----
        public void Vurus(float hiz) { Vurus(VT.Drive, false, hiz, 1f, false); }
        public void Zemin(float hiz) { Zemin(hiz, false); }
        public void Cam(float hiz) { Cam(hiz, false); }
        public void Tel(float hiz) { Tel(hiz, false); }
        public void File() { Cal(file, .55f, 1f + Oynat(.04f), false); }
        public void Sayi(bool benim) { Cal(sayi, .5f, benim ? 1f : .7f, false); }

        // ---- His turu API'si ----
        // perde: His'in zamanlama kalitesiyle verdiği ek (1 = yok). Hız kazancı ve perdeyi hafifçe değiştirir: yavaş drop kısık,
        // sert vuruş dolu (Birdie 27 Eki "vuruşun gücü sese biner").
        // kazanc: sınıfın payı (zayıf vuruş kısık; tur 5a).
        public void Vurus(VT v, bool ters, float hiz, float perde, bool uzakMi, float kazanc = 1f)
        {
            var im = Imza.Al(v, ters); float h = Mathf.Clamp01(hiz / 30f);
            int vi = Imza.Indeks(v, ters); if (vurus[vi] == null) vurus[vi] = ImzaSesi("vurus" + vi, Imza.AlIndeks(vi));
            Cal(vurus[vi], im.ses * kazanc * Mathf.Lerp(.72f, 1f, h), perde * (Mathf.Lerp(.97f, 1.03f, h) + Oynat(.025f)), uzakMi);
        }
        public void Zemin(float hiz, bool uzakMi)
        {   // Hızlı sekme biraz daha tiz ve gür (kum daha çok savrulur).
            float h = Mathf.Clamp01(hiz / 22f); Cal(zemin, .12f + .78f * h, Mathf.Lerp(.92f, 1.06f, h) + Oynat(.03f), uzakMi);
        }
        public void Cam(float hiz, bool uzakMi) { float h = Mathf.Clamp01(hiz / 20f); Cal(cam, .18f + .72f * h, Mathf.Lerp(.95f, 1.04f, h) + Oynat(.03f), uzakMi); }
        public void Tel(float hiz, bool uzakMi)
        {
            float h = Mathf.Clamp01(hiz / 20f); telI = (telI + 1) % tel.Length; Cal(tel[telI], .18f + .7f * h, 1f + Oynat(.05f), uzakMi);
        }
        // Tam isabet çanı: kalite yükseldikçe perde bir tık çıkar (arcade ödül sesi).
        public void Isabet(float kalite) { Cal(isabet, .35f + .25f * kalite, Mathf.Lerp(1f, 1.12f, kalite), false); }

        // ================= Sentez =================
        // f0 → f1 kayan sinüs + gürültü payı, üstel sönüm (ilk iskeletin üreteci; sayı sesi hâlâ bununla).
        static AudioClip Uret(string ad, float f0, float f1, float sure, float gurultu, float sonum)
        {
            int n = (int)(sure * HZ); var d = new float[n]; float faz = 0; uint r = 2463534242u;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)HZ, f = Mathf.Lerp(f0, f1, t / sure); faz += 2 * Mathf.PI * f / HZ;
                r ^= r << 13; r ^= r >> 17; r ^= r << 5; float g = (r & 0xFFFF) / 32768f - 1f;
                d[i] = (Mathf.Sin(faz) * (1 - gurultu) + g * gurultu) * Mathf.Exp(-sonum * t) * Mathf.Min(1, i / 60f);
            }
            var c = AudioClip.Create(ad, n, 1, HZ, false); c.SetData(d, 0); return c;
        }

        float[] kat;   // katman karalama tamponu (yalnız Build'de)
        float[] Kat(int n) { if (kat == null || kat.Length < n) kat = new float[n]; System.Array.Clear(kat, 0, kat.Length); return kat; }

        // Sinüs, frekans f0'dan f1'e kayma zaman sabitiyle iner (raket/zemin saldırısı), üstel sönüm, 0,5 ms yumuşak başlangıç.
        static void Ton(float[] b, int n, float f0, float f1, float kayma, float sonum, float gecikme = 0)
        {
            int s = (int)(gecikme * HZ); float faz = 0;
            for (int i = s; i < n; i++)
            {
                float t = (i - s) / (float)HZ, f = f1 + (f0 - f1) * Mathf.Exp(-t / kayma);
                faz += 2 * Mathf.PI * f / HZ; float zarf = Mathf.Exp(-sonum * t) * Mathf.Min(1f, (i - s) / 22f);
                if (zarf < 1e-4f && t > .005f) break;
                b[i] += Mathf.Sin(faz) * zarf;
            }
        }

        // Gürültü, durum değişkenli süzgeçten (Chamberlin SVF): cikis 0 alçak, 1 bant, 2 yüksek geçiren. Merkez fc0 → fc1 süpürülür
        // (sıyırma). q küçük = dar bant (tınlayan), büyük = geniş.
        void Gurultu(float[] b, int n, float fc0, float fc1, float q, float atak, float sonum, int cikis, float gecikme = 0)
        {
            int s = (int)(gecikme * HZ); float low = 0, band = 0; float omur = 5f / Mathf.Max(sonum, 1f);
            for (int i = s; i < n; i++)
            {
                float t = (i - s) / (float)HZ;
                float zarf = t < atak ? t / atak : Mathf.Exp(-sonum * (t - atak));
                if (t > atak && zarf < 1e-4f) break;
                float fc = Mathf.Lerp(fc0, fc1, Mathf.Clamp01(t / omur)); float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, HZ / 6.5f) / HZ);
                rnd ^= rnd << 13; rnd ^= rnd >> 17; rnd ^= rnd << 5; float g = (rnd & 0xFFFF) / 32768f - 1f;
                low += f * band; float high = g - low - q * band; band += f * high;
                b[i] += (cikis == 0 ? low : cikis == 1 ? band : high) * zarf;
            }
        }

        // Katmanı tepeye normalize edip kazançla ana tampona ekler (katmanların göreli düzeyi tablo kazancıyla belirlensin).
        static void Ekle(float[] hedef, float[] k, int n, float kazanc)
        {
            if (kazanc <= 0) return; float tepe = 0;
            for (int i = 0; i < n; i++) { float a = Mathf.Abs(k[i]); if (a > tepe) tepe = a; }
            if (tepe < 1e-6f) return; float m = kazanc / tepe;
            for (int i = 0; i < n; i++) hedef[i] += k[i] * m;
        }

        static AudioClip Bitir(string ad, float[] b, int n, float tepeHedef = .95f, bool yansima = true)
        {
            if (yansima)
            {
                int y = (int)(YANSIMA_SN * HZ);
                for (int i = n - 1; i >= y; i--) b[i] += b[i - y] * YANSIMA_KAZANC;
            }
            float tepe = 0; for (int i = 0; i < n; i++) { float a = Mathf.Abs(b[i]); if (a > tepe) tepe = a; }
            float m = tepe > 1e-6f ? tepeHedef / tepe : 1f;
            // Son 4 ms'de sıfıra in (klip sonu tıkırtısı olmasın).
            int sol = Mathf.Min(n, (int)(.004f * HZ));
            for (int i = 0; i < n; i++) { b[i] *= m; if (i >= n - sol) b[i] *= (n - i) / (float)sol; }
            var c = AudioClip.Create(ad, n, 1, HZ, false); c.SetData(b, 0); return c;
        }

        AudioClip ImzaSesi(string ad, VurusImza im)
        {
            int n = (int)(im.sure * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Ton(k, n, im.govdeHz * 1.12f, im.govdeHz, .004f, im.govdeSonum); Ekle(b, k, n, 1f);
            k = Kat(n); Ton(k, n, im.govdeHz * im.kismiOran * 1.08f, im.govdeHz * im.kismiOran, .003f, im.govdeSonum * 1.6f); Ekle(b, k, n, im.kismiKazanc);
            k = Kat(n); Gurultu(k, n, im.tikHz, im.tikHz, .7f, .0004f, im.tikSonum, 1); Ekle(b, k, n, im.tikKazanc);
            if (im.firca > 0) { k = Kat(n); Gurultu(k, n, im.fircaHz0, im.fircaHz1, .9f, .004f, im.fircaSonum, 1); Ekle(b, k, n, im.firca); }
            if (im.gum > 0) { k = Kat(n); Ton(k, n, 110, 48, .03f, 24); Ekle(b, k, n, im.gum * .9f); }
            if (im.catla > 0) { k = Kat(n); Gurultu(k, n, 6000, 6000, .9f, .0003f, 700, 2); Ekle(b, k, n, im.catla * .8f); }
            return Bitir(ad, b, n);
        }

        AudioClip ZeminSesi()
        {
            int n = (int)(.17f * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Ton(k, n, 135, 82, .012f, 36); Ekle(b, k, n, 1f);                       // yumuşak "tup"
            k = Kat(n); Gurultu(k, n, 1100, 450, 1.1f, .002f, 42, 0); Ekle(b, k, n, .5f);      // kum hışırtısı (alçak geçiren)
            k = Kat(n); Ton(k, n, 840, 760, .004f, 75); Ekle(b, k, n, .18f);                   // topun kısık "pong"u
            return Bitir("zemin", b, n, .9f, false);
        }

        AudioClip CamSesi()
        {
            int n = (int)(.2f * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Ton(k, n, 210, 165, .01f, 30); Ekle(b, k, n, .7f);                     // panelin alçak "tum"u
            k = Kat(n); Gurultu(k, n, 3600, 3600, .6f, .0003f, 520, 1); Ekle(b, k, n, .55f);   // çarpma tıkı
            k = Kat(n); Ton(k, n, 1880, 1850, .002f, 26); Ekle(b, k, n, .32f);                 // parlak kısmiler, kısa
            k = Kat(n); Ton(k, n, 2960, 2930, .002f, 32); Ekle(b, k, n, .22f);
            k = Kat(n); Ton(k, n, 4420, 4370, .002f, 40); Ekle(b, k, n, .14f);
            return Bitir("cam", b, n);
        }

        AudioClip TelSesi(uint tohum)
        {
            rnd = 2463534242u ^ (tohum * 2654435761u);
            int n = (int)(.3f * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Ton(k, n, 150, 100, .01f, 34); Ekle(b, k, n, .5f);                    // direk/çerçeve darbesi
            float t = 0, a = .85f;
            for (int c = 0; c < 7; c++)
            {   // tel örgünün düzensiz tıkırtısı: aralar 12–35 ms, her biri %20 kısık
                float fc = 900 + 700 * (Oynat(.5f) + .5f), fm = 640 * (1 + Oynat(.12f));
                k = Kat(n); Gurultu(k, n, fc, fc, .25f, .0003f, 140, 1, t); Ekle(b, k, n, a * .7f);
                k = Kat(n); Ton(k, n, fm, fm, .002f, 70, t); Ekle(b, k, n, a * .25f);
                t += .012f + .023f * (Oynat(.5f) + .5f); a *= .8f;
            }
            return Bitir("tel" + tohum, b, n, .9f, false);
        }

        AudioClip FileSesi()
        {
            int n = (int)(.16f * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Gurultu(k, n, 650, 300, 1.2f, .006f, 26, 0); Ekle(b, k, n, 1f);   // file "puf"u
            k = Kat(n); Ton(k, n, 190, 170, .01f, 30); Ekle(b, k, n, .3f);
            return Bitir("file", b, n, .9f, false);
        }

        AudioClip IsabetSesi()
        {   // Kısa parlak çan, iki nota (1320 → 1760 Hz, 50 ms arayla): "tam isabet" ödülü, vuruş sesinin üstünde ayrı duyulsun.
            int n = (int)(.36f * HZ); var b = new float[n]; float[] k;
            k = Kat(n); Ton(k, n, 1320, 1320, .001f, 11); Ekle(b, k, n, .55f);
            k = Kat(n); Ton(k, n, 2640, 2640, .001f, 16); Ekle(b, k, n, .18f);
            k = Kat(n); Ton(k, n, 1760, 1760, .001f, 10, .05f); Ekle(b, k, n, .5f);
            k = Kat(n); Ton(k, n, 3520, 3520, .001f, 18, .05f); Ekle(b, k, n, .14f);
            return Bitir("isabet", b, n, .8f, false);
        }
    }
}
