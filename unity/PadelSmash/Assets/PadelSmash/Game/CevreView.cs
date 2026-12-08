// Kort çevresi (yasin 2026-12-08: "atmosfer de yaratabiliriz oyun alanı dışındaki yerlere"). Açılış görselinin dili oyuna
// taşınır: gece, dört projektör, kortun çevresinde taş zemin, çim, alttan aydınlatılmış fıstık çamları, çit, bank.
// Çevre gölge atmaz (direkler hariç; r5 yazılım GL'de kare süresi 33 → 96 ms çıktı, gölge geçişi hafifletildi).
// Hepsi kurulumda bir kez, ilkel şekillerden ve paylaşılan birkaç malzemeden kurulur (doku dosyası yok, karede iş yok):
// takılma kuralı gereği çevre maç karesine ana iş parçacığı yükü eklemez. Kameranın gördüğü alan dar olduğu için (yüksek
// eğim) ayrıntı kortun iki yanına ve uzak ucun arkasına yığılır; yakın uçta HUD ve başparmak için sakin zemin kalır.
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
            var cim = Kit.Lit(Kit.Hex("#0a1f15"), 0f); var tas = Kit.Lit(Kit.Hex("#171e2e"), .1f); var tasAcik = Kit.Lit(Kit.Hex("#222b3f"), .1f);
            var govde = Kit.Lit(Kit.Hex("#3a2a20"), 0f); var yaprak = Kit.Lit(Kit.Hex("#143823"), 0f); var yaprak2 = Kit.Lit(Kit.Hex("#1a4429"), 0f);
            var cit = Kit.Lit(Kit.Hex("#0f2a1a"), 0f); var metal = Kit.Lit(Kit.Hex("#1b2430"), .3f); var ahsap = Kit.Lit(Kit.Hex("#6b4a2e"), .1f);
            var lamba = Kit.Unlit(Kit.Hex("#fff1c9")); var hale = Kit.Clear(new Color(1f, .86f, .55f, .8f), Kit.RadialTex());
            var sicak = Kit.Clear(new Color(1f, .72f, .32f, .30f), Kit.RadialTex()); var soguk = Kit.Clear(new Color(.75f, .88f, 1f, .10f), Kit.RadialTex());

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
                Yatay(Kit.Prim(PrimitiveType.Quad, "hale", kok, new Vector3(x - e * .35f, 6.2f, y), Vector3.one * 4.5f, hale));
                Yatay(Kit.Prim(PrimitiveType.Quad, "havuz", kok, new Vector3(e * EN * .45f, .006f, y), new Vector3(9, 9, 1), soguk));
            }

            // Fıstık çamları: gövde + yassı taç, dibinde sıcak bahçe ışığı. Uzak uçta sık, yanlarda seyrek; konumlar sabit (tohumlu).
            uint r = 20261208u;
            for (int i = 0; i < 9; i++) Cam(kok, -16 + i * 4f + Rnd(ref r) * 1.6f, BOY + 5.5f + Rnd(ref r) * 4f, 3.2f + Rnd(ref r) * 1.6f, govde, i % 2 == 0 ? yaprak : yaprak2, sicak);
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) Cam(kok, e * (EN + 6f + Rnd(ref r) * 2.5f), -BOY + 3 + i * 6.5f + Rnd(ref r) * 2f, 3f + Rnd(ref r) * 1.4f, govde, i % 2 == 0 ? yaprak2 : yaprak, sicak);

            // Çit: avlunun iki yanında ve uzak uçta alçak yeşil duvar; yanlarda birer bank ve çanta (kulüp hissi).
            for (int e = -1; e <= 1; e += 2)
            {
                Kit.Prim(PrimitiveType.Cube, "cit", kok, new Vector3(e * (EN + 3.6f), .55f, 0), new Vector3(.7f, 1.1f, 2 * BOY + 9), cit);
                float bx = e * (EN + 2.9f);
                Kit.Prim(PrimitiveType.Cube, "bank", kok, new Vector3(bx, .42f, -3f), new Vector3(.45f, .07f, 1.8f), ahsap);
                Kit.Prim(PrimitiveType.Cube, "bank_ayak", kok, new Vector3(bx, .2f, -3.7f), new Vector3(.4f, .4f, .08f), metal);
                Kit.Prim(PrimitiveType.Cube, "bank_ayak", kok, new Vector3(bx, .2f, -2.3f), new Vector3(.4f, .4f, .08f), metal);
                Kit.Prim(PrimitiveType.Capsule, "canta", kok, new Vector3(bx, .16f, e > 0 ? -5.1f : 4.4f), new Vector3(.3f, .38f, .3f), Kit.Lit(Kit.Hex(e > 0 ? "#e4572e" : "#d7f23c"), .1f)).transform.localRotation = Quaternion.Euler(90, 20, 0);
                Yatay(Kit.Prim(PrimitiveType.Quad, "isik", kok, new Vector3(e * (EN + 2.4f), .004f, 6f), new Vector3(4, 4, 1), sicak));
                Yatay(Kit.Prim(PrimitiveType.Quad, "isik", kok, new Vector3(e * (EN + 2.4f), .004f, -7f), new Vector3(4, 4, 1), sicak));
            }
            Kit.Prim(PrimitiveType.Cube, "cit_uzak", kok, new Vector3(0, .55f, BOY + 4.2f), new Vector3(2 * EN + 8, 1.1f, .7f), cit);
            return kok;
        }

        static float Rnd(ref uint r) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return (r & 0xffff) / 65535f; }
        static void Yatay(GameObject g) { g.transform.localRotation = Quaternion.Euler(90, 0, 0); }

        static void Cam(Transform kok, float x, float z, float h, Material govde, Material yaprak, Material isik)
        {
            Kit.Prim(PrimitiveType.Cylinder, "cam_govde", kok, new Vector3(x, h * .5f, z), new Vector3(.28f, h * .5f, .28f), govde);
            Kit.Prim(PrimitiveType.Sphere, "cam_tac", kok, new Vector3(x, h + .5f, z), new Vector3(4.2f, 1.5f, 4.2f), yaprak);
            Kit.Prim(PrimitiveType.Sphere, "cam_tac2", kok, new Vector3(x + .9f, h + 1.1f, z - .5f), new Vector3(2.6f, 1.1f, 2.6f), yaprak);
            Yatay(Kit.Prim(PrimitiveType.Quad, "cam_isik", kok, new Vector3(x, .004f, z - .8f), new Vector3(3.4f, 3.4f, 1), isik));
        }
    }
}
