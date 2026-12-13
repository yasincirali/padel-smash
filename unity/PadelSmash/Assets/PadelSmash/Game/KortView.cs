// Kort görünümü: zemin, çizgiler, file, cam ve tel paneller. Ölçüler Core/Kort'tan okunur (tek kaynak): duvar düzeni
// değişirse görüntü de değişir. Bu ilk iskelettir; padele özgü görsel kimlik (renk, tribün, ışık) ayrı tasarım turunda.
// 2026-12-10 his turu (yasin: "Zemin ve top hissi çok kritik"): zemin düz mavi dolguydu, yüzey gibi okunmuyordu. Koddan üretilen
// kumlu suni çim dokusu (ince kum tanesi + hafif lif yönü + iki oktav düşük frekans dalgalanma, 256² döşenir, mipmap + anizotropik
// 4: eğik kamerada parıldamasın). Doku gri tonlu ve ortalaması ~0,9: malzeme rengi #1a5fc4 / ortalama alınır ki renk ailesi ve
// ortalama parlaklık değişmesin. Anahtar sözcük (detail map, normal map) kullanılmadı: Standard'ın yalnız _MainTex varyantı
// gerekir, yapıda ek shader varyantı istemez. Duvar dibine 0,6 m'lik yumuşak koyu şerit (ortam gölgesi taklidi): zemin camla
// "birleşir", kort havada durmaz; dört ince şerit, ihmal edilebilir overdraw. Çizgiler saf beyaz yerine boyalı beyaz.
// 2026-12-10 tema turu: her renk/doku genliği Tema.Aktif'ten okunur (tema 0 eski sabitlerle birebir). Doku temaya göre
// bir kez üretilir ve alanda tutulur; tema değişince eski doku ve bu sınıfın yarattığı tüm malzeme/doku Destroy edilir
// (tema değiştirip durmak sızıntı bırakmaz). Build kurulumda çalışır, karede iş yok.
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public static class KortView
    {
        public static Transform Build(Transform parent)
        {
            var kok = new GameObject("kort").transform; kok.SetParent(parent, false);
            var T = Tema.Aktif;
            Temizle();
            if (zeminTex == null || zeminTema != Tema.No)
            {
                if (zeminTex != null) Object.Destroy(zeminTex);
                zeminTex = CimTex(T, out zeminOrt); zeminTema = Tema.No;
            }
            if (dipTex == null) dipTex = DipTex();
            var mavi = T.Zemin;   // tema 0: açılış görselindeki gece mavisi
            var zemin = Sahip(Kit.Lit(new Color(Mathf.Min(1, mavi.r / zeminOrt), Mathf.Min(1, mavi.g / zeminOrt), Mathf.Min(1, mavi.b / zeminOrt)), T.ZeminPurus));
            zemin.mainTexture = zeminTex; zemin.mainTextureScale = new Vector2(2 * Kort.YARI_EN / DOSEME_M, 2 * Kort.YARI_BOY / DOSEME_M);
            var cizgi = Sahip(Kit.Unlit(T.Cizgi));
            Kit.Prim(PrimitiveType.Cube, "zemin", kok, new Vector3(0, -.05f, 0), new Vector3(2 * Kort.YARI_EN, .1f, 2 * Kort.YARI_BOY), zemin);
            // Çizgiler 5 cm: servis çizgileri ve orta servis çizgisi (padelde dış sınırı duvar çizer).
            const float K = .05f, Y = .004f;
            for (int s = -1; s <= 1; s += 2)
                Kit.Prim(PrimitiveType.Cube, "servis", kok, new Vector3(0, Y, s * Kort.SERVIS_CIZGI), new Vector3(2 * Kort.YARI_EN, .002f, K), cizgi);
            Kit.Prim(PrimitiveType.Cube, "orta", kok, new Vector3(0, Y, 0), new Vector3(K, .002f, 2 * Kort.SERVIS_CIZGI), cizgi);
            // Duvar dibi şeritleri: dokunun +v kenarı opak, şerit yerel +y'si duvara bakar (Euler(90, yaw, 0): yerel y → yaw yönü).
            var dipM = Sahip(Kit.Clear(new Color(0, 0, 0, T.DipAlfa), dipTex));
            Serit(kok, dipM, new Vector3(0, .0035f, Kort.YARI_BOY - DIP_M / 2), 2 * Kort.YARI_EN, 0);
            Serit(kok, dipM, new Vector3(0, .0035f, -Kort.YARI_BOY + DIP_M / 2), 2 * Kort.YARI_EN, 180);
            Serit(kok, dipM, new Vector3(Kort.YARI_EN - DIP_M / 2, .0035f, 0), 2 * Kort.YARI_BOY, 90);
            Serit(kok, dipM, new Vector3(-Kort.YARI_EN + DIP_M / 2, .0035f, 0), 2 * Kort.YARI_BOY, -90);

            // File: yarı saydam bant + üst şerit; direklerde 0,92, ortada 0,88 (görselde düz 0,90 yeter).
            var telTex = Sahip(Kit.TelTex()); var fileM = Sahip(Kit.Clear(new Color(1, 1, 1, .32f), telTex)); fileM.mainTextureScale = new Vector2(60, 6);
            Kit.Prim(PrimitiveType.Quad, "file", kok, new Vector3(0, .45f, 0), new Vector3(2 * Kort.YARI_EN, .9f, 1), fileM);
            Kit.Prim(PrimitiveType.Cube, "bant", kok, new Vector3(0, .9f, 0), new Vector3(2 * Kort.YARI_EN, .05f, .02f), cizgi);

            var cam = Sahip(Kit.Clear(T.Cam));
            var tel = Sahip(Kit.Clear(T.Tel, telTex));   // file ile aynı tel dokusu paylaşılır (eskiden ikinci kopya üretiliyordu; görüntü aynı)
            var direk = Sahip(Kit.Lit(T.Direk, .3f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Arka duvar: 3 m cam + 1 m tel.
                Panel(kok, "arka_cam", new Vector3(0, Kort.ARKA_CAM / 2, s * Kort.YARI_BOY), 2 * Kort.YARI_EN, Kort.ARKA_CAM, 0, cam, 1);
                Panel(kok, "arka_tel", new Vector3(0, (Kort.ARKA_CAM + Kort.ARKA_UST) / 2, s * Kort.YARI_BOY), 2 * Kort.YARI_EN, Kort.ARKA_UST - Kort.ARKA_CAM, 0, tel, 10);
                for (int e = -1; e <= 1; e += 2)
                {
                    float x = e * Kort.YARI_EN;
                    // Yan duvar basamakları: köşe paneli 3 m cam + 1 m tel, ikinci panel 2 m cam + 1 m tel, sonrası 3 m tel.
                    float y1 = s * (Kort.YARI_BOY + Kort.YAN_BASAMAK1) / 2, y2 = s * (Kort.YAN_BASAMAK1 + Kort.YAN_BASAMAK2) / 2, y3 = s * Kort.YAN_BASAMAK2 / 2;
                    Panel(kok, "yan_cam1", new Vector3(x, 1.5f, y1), Kort.YARI_BOY - Kort.YAN_BASAMAK1, 3, 90, cam, 1);
                    Panel(kok, "yan_tel1", new Vector3(x, 3.5f, y1), Kort.YARI_BOY - Kort.YAN_BASAMAK1, 1, 90, tel, 2);
                    Panel(kok, "yan_cam2", new Vector3(x, 1f, y2), Kort.YAN_BASAMAK1 - Kort.YAN_BASAMAK2, 2, 90, cam, 1);
                    Panel(kok, "yan_tel2", new Vector3(x, 2.5f, y2), Kort.YAN_BASAMAK1 - Kort.YAN_BASAMAK2, 1, 90, tel, 2);
                    Panel(kok, "yan_tel3", new Vector3(x, 1.5f, y3), Kort.YAN_BASAMAK2, 3, 90, tel, 6);
                    Kit.Prim(PrimitiveType.Cube, "direk", kok, new Vector3(x, 2f, s * Kort.YARI_BOY), new Vector3(.08f, 4f, .08f), direk);
                    Kit.Prim(PrimitiveType.Cube, "direk", kok, new Vector3(x, 1.5f, s * Kort.YAN_BASAMAK1), new Vector3(.06f, 3f, .06f), direk);
                    Kit.Prim(PrimitiveType.Cube, "direk", kok, new Vector3(x, 1.5f, s * Kort.YAN_BASAMAK2), new Vector3(.06f, 3f, .06f), direk);
                }
            }
            Kit.Prim(PrimitiveType.Cube, "file_direk", kok, new Vector3(-Kort.YARI_EN, .46f, 0), new Vector3(.08f, .92f, .08f), direk);
            Kit.Prim(PrimitiveType.Cube, "file_direk", kok, new Vector3(Kort.YARI_EN, .46f, 0), new Vector3(.08f, .92f, .08f), direk);
            return kok;
        }

        const float DOSEME_M = 2.5f;            // doku bir karesinin kortta kapladığı boy (m)
        const float DIP_M = .6f;  // duvar dibi şeridi genişliği (en koyu alfa temadan)
        static Texture2D zeminTex, dipTex; static float zeminOrt = .9f; static int zeminTema = -1;
        static readonly List<Object> sahip = new List<Object>();   // bu sınıfın yarattığı malzeme/doku: yeniden kurulumda yok edilir   // statik: UnloadUnusedAssets düşürmesin, yeniden kurulumda tekrar üretilmez

        static T Sahip<T>(T o) where T : Object { sahip.Add(o); return o; }
        static void Temizle()
        {
            for (int i = 0; i < sahip.Count; i++) if (sahip[i] != null) Object.Destroy(sahip[i]);
            sahip.Clear();
        }

        static void Serit(Transform kok, Material m, Vector3 pos, float en, float yaw)
        {
            var g = Kit.Prim(PrimitiveType.Quad, "duvar_dibi", kok, pos, new Vector3(en, DIP_M, 1), m);
            g.transform.localRotation = Quaternion.Euler(90, yaw, 0);
        }

        // Kumlu suni çim: döşenebilir (tüm gürültüler 256'yı bölen ızgarada sarılır). Değer 0,78–1 arası gri.
        static Texture2D CimTex(TemaVeri T, out float ort, int n = 256)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
            var px = new Color32[n * n]; double top = 0;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dalga = Deger(x, y, 8, n) * .55f + Deger(x, y, 32, n) * .45f;            // geniş, yumuşak dalgalanma
                float lif = Hash((uint)(x / 2), (uint)y * 7u) * .5f + Hash((uint)(x / 2 + 1), (uint)y * 7u) * .5f;   // dikey ince lif
                float kum = Hash((uint)x, (uint)y);                                               // kum tanesi
                float v = T.DokuTaban + (dalga - .5f) * T.DokuDalga + (lif - .5f) * T.DokuLif + (kum - .5f) * T.DokuTane;
                if (kum > .985f) v += T.DokuParlak;                                                       // seyrek parlak tane
                v = Mathf.Clamp(v, .78f, 1f); top += v;
                byte b = (byte)(v * 255); px[y * n + x] = new Color32(b, b, b, 255);
            }
            ort = (float)(top / (n * n));
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        static float Hash(uint x, uint y)
        {
            uint h = x * 374761393u + y * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f;
        }
        // Sarılan değer gürültüsü: hucre = ızgara adımı (piksel), n'e bölünmeli.
        static float Deger(int x, int y, int hucre, int n)
        {
            int m = n / hucre; int gx = x / hucre, gy = y / hucre; float fx = (x % hucre) / (float)hucre, fy = (y % hucre) / (float)hucre;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash((uint)(gx % m), (uint)(gy % m) + 999u), b = Hash((uint)((gx + 1) % m), (uint)(gy % m) + 999u);
            float c = Hash((uint)(gx % m), (uint)((gy + 1) % m) + 999u), d = Hash((uint)((gx + 1) % m), (uint)((gy + 1) % m) + 999u);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        // Dikey alfa gradyanı (alt 0 → üst 1, karesel): duvar dibi şeridi.
        static Texture2D DipTex(int n = 32)
        {
            var t = new Texture2D(4, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[4 * n];
            for (int y = 0; y < n; y++) { float a = y / (float)(n - 1); byte b = (byte)(a * a * 255); for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, b); }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }

        static void Panel(Transform kok, string ad, Vector3 pos, float en, float boy, float yaw, Material m, float doseme)
        {
            var g = Kit.Prim(PrimitiveType.Quad, ad, kok, pos, new Vector3(en, boy, 1), m);
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (m.mainTexture != null)
            {   // Tel dokusu panel boyuna göre döşenir; malzeme panel başına kopyalanır (kurulumda bir kez).
                var r = g.GetComponent<Renderer>(); var mi = Sahip(r.material); mi.mainTextureScale = new Vector2(en * 5, boy * 5);
            }
        }
    }
}
