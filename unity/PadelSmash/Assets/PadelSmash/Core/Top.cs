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
        const float ATALET = 2f / 3f;                             // içi boş küre: I = ⅔·m·R²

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

        public void Koy(float px, float py, float pz) { x = px; y = py; z = pz; vx = vy = vz = wx = wy = wz = 0; disarda = false; durdu = false; yuvar = false; temasN = 0; }
        public float Hiz() { return (float)Math.Sqrt(vx * vx + vy * vy + vz * vz); }

        void Ekle(Yuzey s) { if (temasN < temas.Length) { temas[temasN].yuzey = s; temas[temasN].x = x; temas[temasN].y = y; temas[temasN].z = z; temas[temasN].hiz = Hiz(); temasN++; } }

        float Rast() { tohum ^= tohum << 13; tohum ^= tohum >> 17; tohum ^= tohum << 5; return (tohum & 0xFFFFFF) / (float)0x1000000 * 2f - 1f; }   // [-1, 1)

        public void Adim() { Adim(DT); }

        public void Adim(float dt)
        {
            temasN = 0;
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
                    if (zc > h - R * .4f)
                    {   // Bant: top şeridi sıyırıp geçer, hızı kırılır ve hafif yükselir ("let" / şanslı file topu).
                        vy *= .55f; vx *= .7f; vz = Math.Abs(vz) * .25f + .8f; wx *= .3f; wy *= .3f; wz *= .3f;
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
                    Sek(0, -sy, 0, cam ? E_CAM : E_TEL, cam ? MU_CAM : MU_TEL);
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
                    Sek(-sx, 0, 0, cam ? E_CAM : E_TEL, cam ? MU_CAM : MU_TEL);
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
                Sek(0, 0, 1, E_ZEMIN, MU_ZEMIN);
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
