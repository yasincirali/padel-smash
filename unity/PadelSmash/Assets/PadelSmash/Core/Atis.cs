// Vuruş sözlüğü ve atış çözücü: "şu noktaya, şu türde vur" isteğini topun ilk hızına ve dönüşüne çevirir.
// Çözücü duvarsız serbest uçuşu (Top ile aynı ivme: yerçekimi + direnç + Magnus) düşey düzlemde ileri sarar; ilk zemin
// sekmesinin hedefe düşmesini ve filenin payla geçilmesini arar. Rakip, ortak ve oyuncu aynı çözücüyü kullanır
// (Birdie ilkesi: tahmin = canlı uçuş). Sayılar docs/vurus-ve-animasyon.md'deki hız aralıklarından; denge BotMac ile ayarlanır.
using System;

namespace PadelSmash.Core
{
    public enum Vurus { Yok, Servis, Drive, Sert, Chiquita, Globo, Volea, Dejada, Bandeja, Vibora, Remate, Bajada, Blok }

    public struct VurusTanim
    {
        public float hiz;     // m/s (aci NaN ise hız sabit, açı aranır)
        public float aci;     // rad (NaN değilse açı sabit, hız aranır: lob)
        public float spin;    // rad/sn, + topspin, − kesik
        public float yan;     // rad/sn yan dönüş (víbora): camda yön değiştirir
        public float derin;   // varsayılan hedef derinliği: fileden uzaklık (m)
        public float pay;     // file üstü güvenlik payı (m)
    }

    public static class Atis
    {
        static readonly VurusTanim[] T = Kur();
        static VurusTanim[] Kur()
        {
            var t = new VurusTanim[13];
            t[(int)Vurus.Servis]   = new VurusTanim { hiz = 16f,  aci = float.NaN, spin = -60,  derin = 5.6f, pay = .25f };
            t[(int)Vurus.Drive]    = new VurusTanim { hiz = 19f,  aci = float.NaN, spin = 120,   derin = 7.6f, pay = .30f };
            t[(int)Vurus.Sert]     = new VurusTanim { hiz = 25f,  aci = float.NaN, spin = 100,  derin = 7.8f, pay = .18f };
            // Chiquita (2026-12-12, tur-2 B7): eski 12 m/s + topspin 50 dipten fileyi geçemeyecek kadar yavaştı, çözücü 26°'lik yaya
            // düşüyordu (tepe 2,18 m, file payı 0,80) ve top 1,18 m'ye sekiyordu: file önündekine bel hizası, "ayağa" top değil.
            // Sekme tepesi ≈ e² × düşüş yüksekliği; topspin düşüşü hızlandırır, sekmeyi alçaltmaz. Kesik (backspin) Magnus kaldırması
            // inişi yumuşatır, sekme alçak kalır. Tarama (dinamik, 5 konum × hız 10–16 × spin −60…−240 × pay): 14 m/s, −180, .15
            // → sekme tepesi 0,45–0,56 m (önce 1,18). Hız çözücüde tavandır: hedefi aşarsa fileyi geçen en alçak yola yavaşlar.
            // Kısa vuruş toleransıyla (aşağıda, 0,25 m) dipten 46 km/h, tepe 1,59, file payı 0,29, ilk sekme 3,05 m, sekme tepesi 0,56.
            t[(int)Vurus.Chiquita] = new VurusTanim { hiz = 14f,  aci = float.NaN, spin = -180, derin = 3.0f, pay = .15f };   // file önündekinin ayağına, kesik
            t[(int)Vurus.Globo]    = new VurusTanim { hiz = 0,    aci = 1.02f,     spin = 30,   derin = 8.3f, pay = 1.5f };   // lob: fileye çıkmış çiftin üstünden
            t[(int)Vurus.Volea]    = new VurusTanim { hiz = 17.5f,  aci = float.NaN, spin = -120, derin = 7.4f, pay = .20f };
            t[(int)Vurus.Dejada]   = new VurusTanim { hiz = 7.5f, aci = float.NaN, spin = -160, derin = 1.6f, pay = .15f };
            t[(int)Vurus.Bandeja]  = new VurusTanim { hiz = 15f,  aci = float.NaN, spin = -190, derin = 8.2f, pay = .30f };   // kesik, derin, alçak seker: fileyi korur
            t[(int)Vurus.Vibora]   = new VurusTanim { hiz = 19f,  aci = float.NaN, spin = -150, yan = 170, derin = 7.6f, pay = .22f };
            t[(int)Vurus.Remate]   = new VurusTanim { hiz = 33f,  aci = float.NaN, spin = 60,   derin = 5.2f, pay = .15f };   // sert smaç: sekip duvardan döner ya da üstünden çıkar
            t[(int)Vurus.Bajada]   = new VurusTanim { hiz = 23f,  aci = float.NaN, spin = 40,   derin = 7.0f, pay = .20f };   // arka camdan dönen yüksek topa inen vuruş
            t[(int)Vurus.Blok]     = new VurusTanim { hiz = 9f,   aci = float.NaN, spin = -60,  derin = 3.2f, pay = .20f };
            return t;
        }
        public static VurusTanim Tanim(Vurus v) { return T[(int)v]; }

        // Düşey düzlemde serbest uçuş. s: yatay yol, z: yükseklik. Dönen: topun zemine değdiği yatay uzaklık;
        // zFile: sFile uzaklığındaki yükseklik (oraya varmadıysa −1). Tahsisat yok; 120 Hz yeter (çözücü ±5 cm arar).
        static float Ucus(float z0, float v, float th, float spin, float sFile, out float zFile)
        {
            const float dt = 1f / 120f;
            float s = 0, z = z0, vs = v * (float)Math.Cos(th), vz = v * (float)Math.Sin(th); zFile = -1;
            float w = Math.Abs(spin), yon = spin >= 0 ? 1 : -1;
            for (int i = 0; i < 600; i++)
            {
                float sp = (float)Math.Sqrt(vs * vs + vz * vz);
                float a_s = -Top.KD * sp * vs, a_z = -Top.G - Top.KD * sp * vz;
                if (w > 1f && sp > .5f)
                {
                    float m = Top.KD / 0.55f * (1f / (2f + sp / (Top.R * w))) * sp * yon;   // topspin: hıza dik, aşağı
                    a_s += m * vz; a_z -= m * vs;
                }
                float os = s, oz = z;
                vs += a_s * dt; vz += a_z * dt; s += vs * dt; z += vz * dt;
                if (zFile < 0 && os < sFile && s >= sFile) zFile = oz + (z - oz) * (sFile - os) / (s - os);
                if (z <= Top.R) return os + (s - os) * (oz - Top.R) / Math.Max(1e-5f, oz - z);
            }
            return s;
        }

        // (x0,y0,z0) noktasından (tx,ty) zemin hedefine atış. guc: hız çarpanı (ekipman, isabet). Dönen false = hedefe bu türle
        // varılamıyor; yine de en yakın atış yazılır (çağıran vurur, top kısa ya da uzun düşer: kötü konumun bedeli).
        public static bool Coz(Vurus tur, float x0, float y0, float z0, float tx, float ty, float guc,
                               out float vx, out float vy, out float vz, out float wx, out float wy, out float wz)
        { return Coz(tur, x0, y0, z0, tx, ty, guc, float.NaN, out vx, out vy, out vz, out wx, out wy, out wz); }

        // Kesik (slice) dönüş (2026-12-10, yasin "kesme, slice ... ayırt edebilmeliyiz"): kavisli kaydırma vuruşun türünü
        // değiştirmez (klip aynı drive/vole), topun dönüşünü değiştirir. spin NaN değilse tablonun spin'i yerine o kullanılır;
        // çözücü aynı dönüşle uçurduğu için hedef korunur, top daha alçak ve süzülerek gider, sekince "tutar" (MU_ZEMIN).
        public const float KESIK_SPIN_YER = -150f, KESIK_SPIN_VOLE = -220f;
        public static bool Coz(Vurus tur, float x0, float y0, float z0, float tx, float ty, float guc, float spinUst,
                               out float vx, out float vy, out float vz, out float wx, out float wy, out float wz)
        { return Coz(tur, x0, y0, z0, tx, ty, guc, spinUst, 0, out vx, out vy, out vz, out wx, out wy, out wz); }

        // aciUst: NaN değilse açısı sabit vuruşun (lob) tablo açısı yerine geçer (tur 5h, LobAcisi).
        // payEk: file üstü ek pay (m). Kötü zamanlanmış vuruş (2026-12-10 denge) "kalkar": aynı türde ama fileyi bol payla geçen,
        // yavaş ve yüksek top; rakibin file önündeki oyuncusuna hazır vole/smaç. Rastgele fileye gömmek yerine zayıf top cezası.
        public static bool Coz(Vurus tur, float x0, float y0, float z0, float tx, float ty, float guc, float spinUst, float payEk,
                               out float vx, out float vy, out float vz, out float wx, out float wy, out float wz, float aciUst = float.NaN)
        {
            bool ok = CozIc(tur, x0, y0, z0, tx, ty, guc, spinUst, payEk, aciUst, out vx, out vy, out vz, out wx, out wy, out wz);
            if (T[(int)tur].yan == 0) return ok;
            // Yan dönüş (víbora) düzeltmesi (2026-12-12, tur-2 ölçümü): çözücü düşey düzlemde uçurur, yan dönüşün Magnus sapmasını
            // görmez; canlı top köşe hedefinden 0,65 m ortaya düşüyordu (oyuncunun kaydırma yönü ve YZ'nin köşesi kayıyordu).
            // Canlı uçuşla (duvarlar dahil Top) ilk sekme bulunur, nişan sapmanın tersine kaydırılıp bir kez yeniden çözülür. Yay
            // görünür kalır (top dışarıdan köşeye kıvrılır); yalnız varış noktası hedefle eşleşir. Tahsisat yok (tek statik top).
            var u = yanTop; u.Koy(x0, y0, z0); u.vx = vx; u.vy = vy; u.vz = vz; u.wx = wx; u.wy = wy; u.wz = wz;
            for (int i = 0; i < 240 * 4 && !u.durdu && !u.disarda; i++)
            {
                u.Adim();
                for (int k = 0; k < u.temasN; k++)
                    if (u.temas[k].yuzey == Yuzey.Zemin)
                    {
                        float ex = u.temas[k].x - tx, ey = u.temas[k].y - ty;
                        return CozIc(tur, x0, y0, z0, tx - ex, ty - ey, guc, spinUst, payEk, aciUst, out vx, out vy, out vz, out wx, out wy, out wz) && ok;
                    }
                    else if (u.temas[k].yuzey != Yuzey.Bant) return ok;   // duvar/file önce geldi: düzeltme yok
            }
            return ok;
        }
        static readonly Top yanTop = new Top();

        static bool CozIc(Vurus tur, float x0, float y0, float z0, float tx, float ty, float guc, float spinUst, float payEk, float aciUst,
                          out float vx, out float vy, out float vz, out float wx, out float wy, out float wz)
        {
            var t = T[(int)tur]; if (!float.IsNaN(spinUst)) t.spin = spinUst; if (!float.IsNaN(aciUst)) t.aci = aciUst; t.pay += payEk;
            float dx = tx - x0, dy = ty - y0, D = (float)Math.Sqrt(dx * dx + dy * dy); if (D < .5f) { D = .5f; dy = y0 < 0 ? .5f : -.5f; dx = 0; }
            float ux = dx / D, uy = dy / D;
            // File bu atışın yolunda mı ve ne kadar uzakta (y = 0 düzlemi)?
            float sFile = (y0 < 0) != (ty < 0) && Math.Abs(uy) > 1e-3f ? -y0 / uy : -1;
            float hFile = sFile > 0 ? Kort.FileYuk(x0 + ux * sFile) + Top.R + t.pay : 0;
            float v, th, zf; bool tamam = false;
            if (!float.IsNaN(t.aci))
            {   // Açı sabit: hız ikiye bölerek aranır (menzil hızla tekdüze artar).
                th = t.aci; float lo = 3, hi = 40;
                for (int i = 0; i < 22; i++) { v = (lo + hi) / 2; if (Ucus(z0, v, th, t.spin, sFile, out zf) < D) lo = v; else hi = v; }
                v = (lo + hi) / 2; tamam = hi < 39.9f;
            }
            else
            {   // Hız sabit: en alçak açıdan başlayıp hedefe varan ve fileyi geçen ilk açı; sonra iki açı arasında ikiye bölme.
                v = t.hiz * guc; th = float.NaN; float once = -1.1f, enIyi = -1.1f, enIyiD = -1;
                for (float a = -1.1f; a <= 1.15f; a += .03f)
                {
                    float d = Ucus(z0, v, a, t.spin, sFile, out zf);
                    bool gecer = sFile <= 0 || (zf >= hFile);
                    if (gecer && d > enIyiD) { enIyiD = d; enIyi = a; }
                    if (gecer && d >= D)
                    {
                        float lo = once, hi = a;
                        for (int i = 0; i < 12; i++) { float m = (lo + hi) / 2; float dm = Ucus(z0, v, m, t.spin, sFile, out zf); if (dm >= D && (sFile <= 0 || zf >= hFile)) hi = m; else lo = m; }
                        th = hi; tamam = true; break;
                    }
                    once = a;
                }
                if (!tamam) th = enIyi;   // hız yetmiyor (ya da file yüzünden uzun kaçıyor): elden gelen en uzun/alçak geçerli atış
                // File payı yüzünden top hedefi aşıyorsa (alçaktan sert vuruş) hız düşürülür: hedef korunur, vuruş yumuşar.
                // Kısa vuruşta (tablo derinliği < 4 m) tolerans 0,25 m (2026-12-12, B5/B7): 0,6 m'lik pay chiquitayı hedefin 0,3–0,6 m
                // ötesine düşürüyor, kaydırma hızının seçtiği ±0,4 m'lik derinliği yutuyordu (Yarı/Yardımlı'da hız farkı 0 m).
                if (tamam && Ucus(z0, v, th, t.spin, sFile, out zf) > D + (t.derin < 4f ? .25f : .6f))
                {
                    float lo = 4, hi = v;
                    for (int i = 0; i < 14; i++)
                    {
                        float m = (lo + hi) / 2; float a2 = EnAlcakGecen(z0, m, t.spin, sFile, hFile);
                        if (Ucus(z0, m, a2, t.spin, sFile, out zf) > D) hi = m; else lo = m;
                    }
                    v = hi; th = EnAlcakGecen(z0, v, t.spin, sFile, hFile);
                }
            }
            float c = (float)Math.Cos(th);
            vx = v * c * ux; vy = v * c * uy; vz = v * (float)Math.Sin(th);
            // Topspin ekseni: gidiş yönüne dik, yatay. ω = spin·(−uy, ux, 0) (+y'ye giden topta wx < 0 = topspin; FizikTest 2).
            wx = -t.spin * uy; wy = t.spin * ux; wz = t.yan * (ux * uy >= 0 ? 1 : -1);
            return tamam;
        }

        static float EnAlcakGecen(float z0, float v, float spin, float sFile, float hFile)
        {
            if (sFile <= 0) return -.2f;
            float zf; for (float a = -1.1f; a <= 1.15f; a += .03f) { Ucus(z0, v, a, spin, sFile, out zf); if (zf >= hFile) return a; }
            return 1.15f;
        }
    }
}
