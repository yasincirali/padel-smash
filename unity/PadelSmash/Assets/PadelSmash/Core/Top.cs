// Padel topu: uçuş (yerçekimi + hava direnci + Magnus) ve temaslar (zemin, cam, tel, file).
// 2026-12-08: uçuş ve genel normalli sekme arayüzü tenis thread'inin Ball.cs'iyle aynı sözleşmede (240 Hz, konum + hız +
// açısal hız rad/sn, Sek(n, geriSekme, surtunme)); onların dosyası gelince uçuş sabitleri orada ölçülenle karşılaştırılır.
// Padele özgü olan burada: duvarlar, basamaklı yan duvar, tel örgünün düzensiz sekmesi, kort dışına çıkış.
// Görünüm yalnız konumu ve temas kuyruğunu okur. Adım içinde tahsisat yok.
using System;

namespace PadelSmash.Core
{
    public struct Temas { public Yuzey yuzey; public float x, y, z, hiz; }

    public class Top
    {
        public const float DT = 1f / 240f;
        // Top: FIP onaylı aralığın ortası (kütle 56–59,4 g, çap 6,35–6,77 cm).
        public const float R = 0.0328f, KUTLE = 0.0577f;
        public const float G = 9.81f;
        // Hava direnci ivmesi = KD·|v|·v. KD = ½ρ·Cd·A/m, ρ 1,2, Cd 0,55 (tüylü top), A = πR².
        public const float KD = 0.0193f;
        // Geri sekme: FIP testi 2,54 m'den bırakılan top 135–145 cm sıçrar. Havasız hesap e = √(1,40/2,54) ≈ 0,742 verir;
        // hava direnci düşüşte ve çıkışta enerji yediği için 0,775'e kalibre edildi (FizikTest 1 ölçer: 1,40 m).
        public const float E_ZEMIN = 0.775f, MU_ZEMIN = 0.60f;   // kumlu suni çim: yüksek sürtünme, kesik top "tutar"
        public const float E_CAM = 0.80f, MU_CAM = 0.12f;        // cam: canlı ve kaygan, top duvardan "çıkar"
        public const float E_TEL = 0.45f, MU_TEL = 0.50f;        // tel: ölü ve düzensiz
        const float ATALET = 2f / 3f;
        // File bandı (üst kablo) tepkisi, tahmin: tam çarpmada karşıya kalan hız oranı ve sıçrama katsayısı (Adim'deki not).
        public const float BANT_V0 = .15f, BANT_SICRA = .6f;                             // içi boş küre: I = ⅔·m·R²
        // Hıza bağlı geri sekme (2026-12-10, yasin build 2: "zeminle etkileşimi ... gerçekçi değil"). Basınçlı top sert yüzeyde
        // yavaş çarpmada canlı, hızlı çarpmada ölüdür: dik çarpmada e ≈ 0,8 (3 m/s) → ≈ 0,6 (20 m/s), aşağı yukarı doğrusal
        // (Dignall 2005, Sheffield doktora tezi, kuvvet plakası; Haake, Carré, Goodwill 2003 aynı eğilim). Eskiden e sabitti:
        // 20 m/s ile yere çakılan smaç 8 m sıçrıyordu (lastik top). Eğim tezin oranı: normal hız 7 m/s'yi (FIP testi 6,85 m/s,
        // kalibrasyon değişmez) aştıkça her m/s için −%1,57, en az ×0,6. Topun özelliği olduğu için zemine, cama ve tele aynı çarpan.
        public const float E_HIZ_ESIK = 7f, E_HIZ_EGIM = .0157f, E_HIZ_TABAN = .6f;
        public static float EHiz(float e, float vn) { float k = 1f - E_HIZ_EGIM * (vn - E_HIZ_ESIK); return vn <= E_HIZ_ESIK ? e : e * (k < E_HIZ_TABAN ? E_HIZ_TABAN : k); }
        // Dönüşün zemin sekmesine etkisi (2026-12-10; tahmin, bilerek katı cisim modelinden sapma). Coulomb sürtünmeli katı küre
        // modelinde (Sek) topspin sekmeden hızlı çıkar ama kesik topla düz top aynı sürtünme impulsunu alır (ikisi de kayar):
        // ölçüm kesik 15 m/s → yatay %40 kayıp, düzle aynı; kesik top düzden DİK sekiyordu. Padelde kesik (bandeja, dejada, slice)
        // kumlu çimde "oturur": alçak ve yavaş kalır; topspin ileri ve biraz yüksek fırlar. Gerçekte bunu kumun ezilmesi ve keçenin
        // teğet esnekliği yapar (modelde yok). Yaklaşım: temas noktasının kayma hızı yatay hızdan büyükse (kesik) fazlalık
        // oranı k ∈ [0,1] normal geri sekmeyi KESIK_E·k azaltır, sürtünmeyi KESIK_MU·k artırır; küçükse (topspin) geri sekmeyi
        // TOPSPIN_E·|k| artırır. Bandeja/dejada (k ≈ 0,9–1) ≈ %40 alçak sekme; 250 rad/s kesik yer vuruşu ≈ %25 alçak.
        public const float KESIK_E = .25f, KESIK_MU = .35f, TOPSPIN_E = .06f;
        // Sunum (Core kullanmaz): görünümün iki fizik adımı arasında ara değerlemesi için önceki adımın konumu, birikimin adım
        // oranı ve zaman çarpanı (Mac.Guncelle yazar). 2026-12-10: 60 fps'te .45 ağır çekim kare başına 1 ya da 2 adım demek;
        // görünüm son adımı çizince top kare kare iki kat hız değiştirerek takılıyordu.
        public float onX, onY, onZ, araOran, zamanK = 1f;

        public float x, y, z, vx, vy, vz, wx, wy, wz;            // w: açısal hız, rad/sn
        public bool disarda;                                      // duvarların üstünden kort dışına çıktı
        public bool yuvar;                                        // zeminde yuvarlanmaya geçti
        public bool durdu;                                        // zeminde yuvarlanıyor (sekme bitti)
        public uint tohum = 2463534242u;                          // tel sekmesi için belirlenimci sözde rastgele

        // Son Adim çağrısındaki temaslar (en çok 4: köşede zemin + iki duvar + file olabilir).
        public readonly Temas[] temas = new Temas[4];
        public int temasN;

        public void Kopyala(Top h)
        {
            h.x = x; h.y = y; h.z = z; h.vx = vx; h.vy = vy; h.vz = vz; h.wx = wx; h.wy = wy; h.wz = wz;
            h.disarda = disarda; h.durdu = durdu; h.yuvar = yuvar; h.tohum = tohum; h.temasN = 0;
        }

        public void Koy(float px, float py, float pz) { x = px; y = py; z = pz; onX = px; onY = py; onZ = pz; vx = vy = vz = wx = wy = wz = 0; disarda = false; durdu = false; yuvar = false; temasN = 0; }
        public float Hiz() { return (float)Math.Sqrt(vx * vx + vy * vy + vz * vz); }

        void Ekle(Yuzey s) { if (temasN < temas.Length) { temas[temasN].yuzey = s; temas[temasN].x = x; temas[temasN].y = y; temas[temasN].z = z; temas[temasN].hiz = Hiz(); temasN++; } }

        float Rast() { tohum ^= tohum << 13; tohum ^= tohum >> 17; tohum ^= tohum << 5; return (tohum & 0xFFFFFF) / (float)0x1000000 * 2f - 1f; }   // [-1, 1)

        public void Adim() { Adim(DT); }

        public void Adim(float dt)
        {
            temasN = 0; onX = x; onY = y; onZ = z;
            if (durdu) return;
            float sp = Hiz();
            float ax = -KD * sp * vx, ay = -KD * sp * vy, az = -G - KD * sp * vz;
            // Magnus: yön ω × v, büyüklük (KD/Cd)·Cl·|v|², Cl = 1/(2 + |v|/(R|ω|)) (raket sporları ölçüm literatürünün yaklaşık eğrisi).
            float w = (float)Math.Sqrt(wx * wx + wy * wy + wz * wz);
            if (w > 1f && sp > .5f)
            {
                float cx = wy * vz - wz * vy, cy = wz * vx - wx * vz, cz = wx * vy - wy * vx;
                float cn = (float)Math.Sqrt(cx * cx + cy * cy + cz * cz);
                if (cn > 1e-4f)
                {
                    float cl = 1f / (2f + sp / (R * w));
                    float k = KD / 0.55f * cl * sp * sp / cn;
                    ax += k * cx; ay += k * cy; az += k * cz;
                }
            }
            float oy = y, ox = x, oz = z;
            vx += ax * dt; vy += ay * dt; vz += az * dt;
            x += vx * dt; y += vy * dt; z += vz * dt;

            if (disarda)
            {   // Kort dışında yalnız yere düşer; hakem için tek Zemin teması yeter.
                if (z < R) { z = R; durdu = true; Ekle(Yuzey.Disari); }
                return;
            }

            // File: y = 0 düzlemini geçerken yükseklik denetimi.
            if ((oy < 0) != (y < 0) && oy != y)
            {
                float t = oy / (oy - y), xc = ox + (x - ox) * t, zc = oz + (z - oz) * t;
                float h = Kort.FileYuk(xc);
                if (Math.Abs(xc) <= Kort.YARI_EN && zc - R < h)
                {
                    // Üst kablo (bant) teması geometriktir (2026-12-12, tur-2 ölçümü). Eskiden merkezi kablonun 1,3 cm altından 3,3 cm
                    // üstüne kadar her top aynı tepkiyi alıyordu (vy ×0,55, hep +0,8 m/s yukarı, hep karşıya): 0,3 cm sıyıran top hızının
                    // yarısını kaybediyor, kablonun altına çarpan top da geçiyordu. Şimdi f = (zc − h) / R ∈ (0, 1) örtüşmenin tersi:
                    // f → 1 sıyırma (top neredeyse hiç değişmez), f → 0 kabloya tam çarpma (top ölür, karşıya süzülür). Yukarı sıçrama
                    // f(1 − f) ile ortada en büyük (gerçek file topu "zıplar"). Merkezi kablonun altında kalan top kabloyla birlikte
                    // filenin gövdesine de çarpar: geçmez (aşağıdaki dal). Katsayılar tahmin (kaynak yok; file esner, enerji yutar).
                    float f = (zc - h) / R;
                    if (f > 0)
                    {
                        float hz = Math.Abs(vy);
                        vy *= BANT_V0 + (1 - BANT_V0) * f; vx *= .5f + .5f * f;
                        vz = vz * f + hz * BANT_SICRA * f * (1 - f);
                        wx *= f; wy *= f; wz *= f;
                        Ekle(Yuzey.Bant);
                    }
                    else
                    {   // File gövdesi: top ölür, geldiği tarafa düşer.
                        x = xc; y = oy < 0 ? -R : R; z = zc;
                        vy = -vy * .08f; vx *= .25f; vz = Math.Min(vz, 0) * .4f; wx = wy = wz = 0;
                        Ekle(Yuzey.File);
                    }
                }
            }

            // Arka duvarlar (y = ±10).
            float sy = y < 0 ? -1f : 1f;
            if (Math.Abs(y) > Kort.YARI_BOY - R && vy * sy > 0)
            {
                if (z < Kort.ARKA_UST)
                {
                    y = sy * (Kort.YARI_BOY - R);
                    bool cam = z < Kort.ARKA_CAM;
                    Sek(0, -sy, 0, EHiz(cam ? E_CAM : E_TEL, vy * sy), cam ? MU_CAM : MU_TEL);
                    if (!cam) TelSapma();
                    Ekle(cam ? Yuzey.Cam : Yuzey.Tel);
                }
                else if (Math.Abs(y) > Kort.YARI_BOY) { disarda = true; Ekle(Yuzey.Disari); return; }
            }
            // Yan duvarlar (x = ±5), basamaklı.
            float sx = x < 0 ? -1f : 1f;
            if (Math.Abs(x) > Kort.YARI_EN - R && vx * sx > 0)
            {
                float camH, ustH; Kort.YanDuvar(y, out camH, out ustH);
                if (z < ustH)
                {
                    x = sx * (Kort.YARI_EN - R);
                    bool cam = z < camH;
                    Sek(-sx, 0, 0, EHiz(cam ? E_CAM : E_TEL, vx * sx), cam ? MU_CAM : MU_TEL);
                    if (!cam) TelSapma();
                    Ekle(cam ? Yuzey.Cam : Yuzey.Tel);
                }
                else if (Math.Abs(x) > Kort.YARI_EN) { disarda = true; Ekle(Yuzey.Disari); return; }
            }
            // Zemin.
            if (z < R && vz < 0)
            {
                z = R;
                float giris = -vz;
                ZeminSek(giris);
                if (giris < .6f)
                {   // Sekme sönümlendi: yuvarlanmaya geç (sonsuz mikro sekme hem hakemi hem sesi bozar).
                    vz = 0; if (vx * vx + vy * vy < .04f) { vx = vy = 0; durdu = true; }
                    vx *= .985f; vy *= .985f;
                    // Yuvarlanmaya geçiş hakem için bir sekmedir (yoksa alçak ikinci sekme sayılmaz, ralli bitmez); bir kez bildirilir.
                    if (!yuvar) { yuvar = true; Ekle(Yuzey.Zemin); }
                }
                else Ekle(Yuzey.Zemin);
            }
        }

        // Zemin sekmesi: hıza bağlı geri sekme + dönüşün etkisi (yukarıdaki iki karar). n = +z.
        void ZeminSek(float vn)
        {
            float vt = (float)Math.Sqrt(vx * vx + vy * vy);
            float cx = vx - R * wy, cy = vy + R * wx, ct = (float)Math.Sqrt(cx * cx + cy * cy);
            float k = (ct - vt) / Math.Max(vt, 2f); k = k < -1 ? -1 : k > 1 ? 1 : k;
            float e = EHiz(E_ZEMIN, vn), mu = MU_ZEMIN;
            if (k > 0) { e *= 1 - KESIK_E * k; mu *= 1 + KESIK_MU * k; } else e *= 1 - TOPSPIN_E * k;
            Sek(0, 0, 1, e, mu);
        }

        // Genel normalli sekme (n birim, yüzeyden içeri bakar). Normal bileşen geriSekme ile döner; teğet bileşen temas
        // noktasının kaymasına göre sürtünme impulsu alır: kayma sürerse μ(1+e)|vn|, yuvarlanmaya oturursa tam o kadar.
        // Dönüş aynı impulsla değişir: kesik top zeminde yavaşlayıp alçak kalır, topspin ileri fırlar, yan dönüş camda yön değiştirir.
        public void Sek(float nx, float ny, float nz, float e, float mu)
        {
            float vn = vx * nx + vy * ny + vz * nz;
            if (vn >= 0) return;
            // Temas noktası hızı: v + ω × (−R n) = v − R (ω × n)
            float cx = vx - R * (wy * nz - wz * ny), cy = vy - R * (wz * nx - wx * nz), cz = vz - R * (wx * ny - wy * nx);
            float cn = cx * nx + cy * ny + cz * nz;
            cx -= cn * nx; cy -= cn * ny; cz -= cn * nz;
            float ct = (float)Math.Sqrt(cx * cx + cy * cy + cz * cz);
            float jx = 0, jy = 0, jz = 0;
            if (ct > 1e-5f)
            {
                float j = Math.Min(mu * (1 + e) * -vn, ct * ATALET / (1 + ATALET));
                jx = -j * cx / ct; jy = -j * cy / ct; jz = -j * cz / ct;
            }
            vx += -(1 + e) * vn * nx + jx; vy += -(1 + e) * vn * ny + jy; vz += -(1 + e) * vn * nz + jz;
            // Δω = −(n × J) / (ATALET·R)
            float k = 1f / (ATALET * R);
            wx -= (ny * jz - nz * jy) * k; wy -= (nz * jx - nx * jz) * k; wz -= (nx * jy - ny * jx) * k;
        }

        // Tel örgü topu düzgün yansıtmaz: yön ve hız küçük, tohumlu bir sapma alır (oyuncu "telden ne çıkacağını bilemez").
        void TelSapma()
        {
            float a = Rast() * .22f, s = 1 + Rast() * .2f;
            float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
            float nvx = (vx * c - vy * sn) * s, nvy = (vx * sn + vy * c) * s;
            // Sapma topu duvarın içine geri itmesin.
            if (Math.Abs(x) > Kort.YARI_EN - 2 * R && nvx * x > 0) nvx = -nvx;
            if (Math.Abs(y) > Kort.YARI_BOY - 2 * R && nvy * y > 0) nvy = -nvy;
            vx = nvx; vy = nvy; vz *= s; wx *= .3f; wy *= .3f; wz *= .3f;
        }
    }
}
