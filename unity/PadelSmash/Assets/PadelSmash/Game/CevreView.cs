// Kort çevresi (yasin 2026-12-08: "atmosfer de yaratabiliriz oyun alanı dışındaki yerlere"). Açılış görselinin dili oyuna
// taşınır: gece, dört projektör, kortun çevresinde taş zemin, çim, alttan aydınlatılmış fıstık çamları, çit, bank.
// Çevre gölge atmaz (direkler hariç; r5 yazılım GL'de kare süresi 33 → 96 ms çıktı, gölge geçişi hafifletildi).
// Hepsi kurulumda bir kez, ilkel şekillerden ve paylaşılan birkaç malzemeden kurulur (doku dosyası yok, karede iş yok):
// takılma kuralı gereği çevre maç karesine ana iş parçacığı yükü eklemez. Kameranın gördüğü alan dar olduğu için (yüksek
// eğim) ayrıntı kortun iki yanına ve uzak ucun arkasına yığılır; yakın uçta HUD ve başparmak için sakin zemin kalır.
// 2026-12-10 tema turu: renkler Tema.Aktif'ten, ağaç türü temadan (Cam = çam, Palmiye = sahil, Tribun = salon). Tema 0 eski
// kurulumla birebir aynı ilkel/malzeme dizisini üretir. Yeni temada da kural aynı: çevre gölge atmaz (direkler hariç), ışık
// yok (yalnız Sprites/Default ışık havuzları; alfa 0 olanlar hiç kurulmaz), parça sayısı tema 0 civarında. Yarattığımız
// malzeme/doku tek listede tutulur, yeniden kurulumda Destroy edilir (tema değiştirmek sızıntı bırakmaz).
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public static class CevreView
    {
        public static Transform Build(Transform parent)
        {
            var kok = new GameObject("cevre").transform; kok.SetParent(parent, false);
            float EN = Kort.YARI_EN, BOY = Kort.YARI_BOY;
            var T = Tema.Aktif;
            Temizle();
            var cim = M(Kit.Lit(T.Cim, 0f)); var tas = M(Kit.Lit(T.Tas, .1f)); var tasAcik = M(Kit.Lit(T.TasAcik, .1f));
            var govde = M(Kit.Lit(T.Govde, 0f)); var yaprak = M(Kit.Lit(T.Yaprak, 0f)); var yaprak2 = M(Kit.Lit(T.Yaprak2, 0f));
            var cit = M(Kit.Lit(T.Cit, 0f)); var metal = M(Kit.Lit(T.Metal, .3f)); var ahsap = M(Kit.Lit(T.Ahsap, .1f));
            var lamba = M(Kit.Unlit(T.Lamba));
            var radyal = Tex(Kit.RadialTex());   // üç ışık malzemesi tek dokuyu paylaşır (eskiden üç kopya, görüntü aynı)
            var hale = T.Hale.a > .01f ? M(Kit.Clear(T.Hale, radyal)) : null;
            var sicak = T.Sicak.a > .01f ? M(Kit.Clear(T.Sicak, radyal)) : null;
            var soguk = T.Soguk.a > .01f ? M(Kit.Clear(T.Soguk, radyal)) : null;

            // Zemin katmanları: geniş çim, kortu saran taş avlu, avluda açık renkli yürüme bandı.
            Kit.Prim(PrimitiveType.Cube, "cim", kok, new Vector3(0, -.12f, 0), new Vector3(120, .1f, 120), cim);
            Kit.Prim(PrimitiveType.Cube, "avlu", kok, new Vector3(0, -.08f, 0), new Vector3(2 * EN + 7, .1f, 2 * BOY + 9), tas);
            for (int e = -1; e <= 1; e += 2) Kit.Prim(PrimitiveType.Cube, "yol", kok, new Vector3(e * (EN + 2.2f), -.028f, 0), new Vector3(1.3f, .004f, 2 * BOY + 9), tasAcik);

            // Projektörler: dört direk, kortun iki yanında. Başlık kendinden ışıklı, üstünde hale; kort zemininde soğuk ışık havuzu.
            for (int e = -1; e <= 1; e += 2) for (int s = -1; s <= 1; s += 2)
            {
                float x = e * (EN + .9f), y = s * BOY * .5f;
                Kit.Prim(PrimitiveType.Cylinder, "direk", kok, new Vector3(x, 3f, y), new Vector3(.12f, 3f, .12f), metal, true);
                var bas = Kit.Prim(PrimitiveType.Cube, "projektor", kok, new Vector3(x - e * .35f, 6.05f, y), new Vector3(.9f, .12f, .5f), lamba);
                bas.transform.localRotation = Quaternion.Euler(0, 0, e * 18);
                if (hale != null) Yatay(Kit.Prim(PrimitiveType.Quad, "hale", kok, new Vector3(x - e * .35f, 6.2f, y), Vector3.one * 4.5f, hale));
                if (soguk != null) Yatay(Kit.Prim(PrimitiveType.Quad, "havuz", kok, new Vector3(e * EN * .45f, .006f, y), new Vector3(9, 9, 1), soguk));
            }

            // Fıstık çamları (tema 0-2), palmiyeler (sahil) ya da tribün (salon): konumlar sabit (tohumlu).
            uint r = 20261208u;
            if (T.Tur == CevreTuru.Tribun) Tribun(kok, T, EN, BOY, metal);
            else
            {
                bool palm = T.Tur == CevreTuru.Palmiye;
                for (int i = 0; i < 9; i++) Agac(palm, kok, -16 + i * 4f + Rnd(ref r) * 1.6f, BOY + 5.5f + Rnd(ref r) * 4f, 3.2f + Rnd(ref r) * 1.6f, govde, i % 2 == 0 ? yaprak : yaprak2, sicak, palm ? Rnd(ref r) : 0f);
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) Agac(palm, kok, e * (EN + 6f + Rnd(ref r) * 2.5f), -BOY + 3 + i * 6.5f + Rnd(ref r) * 2f, 3f + Rnd(ref r) * 1.4f, govde, i % 2 == 0 ? yaprak2 : yaprak, sicak, palm ? Rnd(ref r) : 0f);
            }
            if (T.Deniz)
            {   // Ufuk bandı: uzak uçta düz deniz + ince köpük çizgisi (kendinden renkli, ışıksız; kum zeminin hemen üstünde).
                var deniz = M(Kit.Unlit(T.DenizRenk)); var kopuk = M(Kit.Unlit(T.Kopuk));
                Kit.Prim(PrimitiveType.Cube, "deniz", kok, new Vector3(0, -.07f, BOY + 14 + 150), new Vector3(500, .02f, 300), deniz);
                Kit.Prim(PrimitiveType.Cube, "kopuk", kok, new Vector3(0, -.06f, BOY + 14.4f), new Vector3(500, .02f, .8f), kopuk);
            }

            // Çit: avlunun iki yanında ve uzak uçta alçak yeşil duvar; yanlarda birer bank ve çanta (kulüp hissi).
            for (int e = -1; e <= 1; e += 2)
            {
                Kit.Prim(PrimitiveType.Cube, "cit", kok, new Vector3(e * (EN + 3.6f), .55f, 0), new Vector3(.7f, 1.1f, 2 * BOY + 9), cit);
                float bx = e * (EN + 2.9f);
                Kit.Prim(PrimitiveType.Cube, "bank", kok, new Vector3(bx, .42f, -3f), new Vector3(.45f, .07f, 1.8f), ahsap);
                Kit.Prim(PrimitiveType.Cube, "bank_ayak", kok, new Vector3(bx, .2f, -3.7f), new Vector3(.4f, .4f, .08f), metal);
                Kit.Prim(PrimitiveType.Cube, "bank_ayak", kok, new Vector3(bx, .2f, -2.3f), new Vector3(.4f, .4f, .08f), metal);
                Kit.Prim(PrimitiveType.Capsule, "canta", kok, new Vector3(bx, .16f, e > 0 ? -5.1f : 4.4f), new Vector3(.3f, .38f, .3f), M(Kit.Lit(Kit.Hex(e > 0 ? "#e4572e" : "#d7f23c"), .1f))).transform.localRotation = Quaternion.Euler(90, 20, 0);
                if (sicak != null)
                {
                    Yatay(Kit.Prim(PrimitiveType.Quad, "isik", kok, new Vector3(e * (EN + 2.4f), .004f, 6f), new Vector3(4, 4, 1), sicak));
                    Yatay(Kit.Prim(PrimitiveType.Quad, "isik", kok, new Vector3(e * (EN + 2.4f), .004f, -7f), new Vector3(4, 4, 1), sicak));
                }
            }
            Kit.Prim(PrimitiveType.Cube, "cit_uzak", kok, new Vector3(0, .55f, BOY + 4.2f), new Vector3(2 * EN + 8, 1.1f, .7f), cit);
            return kok;
        }

        static float Rnd(ref uint r) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return (r & 0xffff) / 65535f; }
        static void Yatay(GameObject g) { g.transform.localRotation = Quaternion.Euler(90, 0, 0); }

        static readonly List<Object> sahip = new List<Object>();   // yarattığımız malzeme/doku
        static T Sahip<T>(T o) where T : Object { sahip.Add(o); return o; }
        static Material M(Material m) { return Sahip(m); }
        static Texture2D Tex(Texture2D t) { return Sahip(t); }
        static void Temizle()
        {
            for (int i = 0; i < sahip.Count; i++) if (sahip[i] != null) Object.Destroy(sahip[i]);
            sahip.Clear();
        }

        static void Agac(bool palmiye, Transform kok, float x, float z, float h, Material govde, Material yaprak, Material isik, float rastgele)
        {
            if (palmiye) Palmiye(kok, x, z, h + 1.2f, govde, yaprak, rastgele); else Cam(kok, x, z, h, govde, yaprak, isik);
        }

        static void Cam(Transform kok, float x, float z, float h, Material govde, Material yaprak, Material isik)
        {
            Kit.Prim(PrimitiveType.Cylinder, "cam_govde", kok, new Vector3(x, h * .5f, z), new Vector3(.28f, h * .5f, .28f), govde);
            Kit.Prim(PrimitiveType.Sphere, "cam_tac", kok, new Vector3(x, h + .5f, z), new Vector3(4.2f, 1.5f, 4.2f), yaprak);
            Kit.Prim(PrimitiveType.Sphere, "cam_tac2", kok, new Vector3(x + .9f, h + 1.1f, z - .5f), new Vector3(2.6f, 1.1f, 2.6f), yaprak);
            if (isik != null) Yatay(Kit.Prim(PrimitiveType.Quad, "cam_isik", kok, new Vector3(x, .004f, z - .8f), new Vector3(3.4f, 3.4f, 1), isik));
        }

        // Palmiye: hafif eğik gövde + tepede dört sarkık yaprak (yassı küre). Altı parça; gölge yok, ışık havuzu yok.
        static void Palmiye(Transform kok, float x, float z, float h, Material govde, Material yaprak, float rastgele)
        {
            float egim = (rastgele - .5f) * 10f, dx = Mathf.Sin(egim * Mathf.Deg2Rad) * h * .5f;
            var g = Kit.Prim(PrimitiveType.Cylinder, "palmiye_govde", kok, new Vector3(x + dx * .5f, h * .5f, z), new Vector3(.22f, h * .5f, .22f), govde);
            g.transform.localRotation = Quaternion.Euler(0, 0, -egim);
            var tepe = new Vector3(x + dx, h, z);
            for (int k = 0; k < 4; k++)
            {
                float yaw = k * 90f + rastgele * 40f, rad = yaw * Mathf.Deg2Rad;
                var f = Kit.Prim(PrimitiveType.Sphere, "palmiye_yaprak", kok, tepe + new Vector3(Mathf.Cos(rad), -.15f, -Mathf.Sin(rad)) * 1.3f, new Vector3(3.2f + (k % 2) * .6f, .12f, .8f), yaprak);
                f.transform.localRotation = Quaternion.Euler(0, yaw, -16);
            }
            Kit.Prim(PrimitiveType.Sphere, "palmiye_tepe", kok, tepe, Vector3.one * .5f, govde);
        }

        // Salon tribünü: uzak uçta ve iki yanda üçer basamak (koyu küpler), basamak önünde kendinden ışıklı reklam şeridi,
        // üstünde döşenen küçük benekli doku (seyirci silüeti). Çit/avlu aynı kalır; tribün avlunun dışından başlar.
        static void Tribun(Transform kok, TemaVeri T, float EN, float BOY, Material metal)
        {
            var seyir = Tex(SeyirciTex());
            var t1 = M(Kit.Lit(T.Tribun1, 0f)); var t2 = M(Kit.Lit(T.Tribun2, 0f)); var t3 = M(Kit.Lit(T.Tribun3, 0f));
            t1.mainTexture = seyir; t2.mainTexture = seyir; t3.mainTexture = seyir;
            var rek = M(Kit.Unlit(T.Reklam)); var tm = new[] { t1, t2, t3 };
            float uzunUzak = 2 * EN + 16, uzunYan = 2 * BOY + 12;
            for (int i = 0; i < 3; i++)
            {
                float h = 1.1f * (i + 1), z = BOY + 7f + i * 1.7f;
                Kit.Prim(PrimitiveType.Cube, "tribun_uzak", kok, new Vector3(0, h * .5f - .1f, z), new Vector3(uzunUzak, h, 1.7f), tm[i]);
                for (int e = -1; e <= 1; e += 2)
                    Kit.Prim(PrimitiveType.Cube, "tribun_yan", kok, new Vector3(e * (EN + 6.2f + i * 1.7f), h * .5f - .1f, 0), new Vector3(1.7f, h, uzunYan), tm[i]);
            }
            // Reklam şeridi: ilk basamağın önünde, 0,4 m yüksek, parlak mor (tek renk vurgu; yazı yok).
            Kit.Prim(PrimitiveType.Cube, "reklam_uzak", kok, new Vector3(0, .35f, BOY + 6.1f), new Vector3(uzunUzak, .4f, .08f), rek);
            for (int e = -1; e <= 1; e += 2) Kit.Prim(PrimitiveType.Cube, "reklam_yan", kok, new Vector3(e * (EN + 5.3f), .35f, 0), new Vector3(.08f, .4f, uzunYan), rek);
        }

        // 32x32 döşenir: koyu zemin üstünde seyrek, sönük renkli beneklerle seyirci kalabalığı hissi (kalabalık yüzeye boyalı, kare başına iş yok).
        static Texture2D SeyirciTex(int n = 32)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            var px = new Color32[n * n]; uint r = 77u;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float v = Rnd(ref r);
                if (x % 4 < 2 && y % 4 < 2 && v > .45f)
                {
                    var c = Color.HSVToRGB(Rnd(ref r), .35f, .55f + .3f * Rnd(ref r)); px[y * n + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255);
                }
                else px[y * n + x] = new Color32(150, 150, 160, 255);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
