// Kort görünümü: zemin, çizgiler, file, cam ve tel paneller. Ölçüler Core/Kort'tan okunur (tek kaynak): duvar düzeni
// değişirse görüntü de değişir. Bu ilk iskelettir; padele özgü görsel kimlik (renk, tribün, ışık) ayrı tasarım turunda.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public static class KortView
    {
        public static Transform Build(Transform parent)
        {
            var kok = new GameObject("kort").transform; kok.SetParent(parent, false);
            var zemin = Kit.Lit(Kit.Hex("#1f6fd0"), .05f); var dis = Kit.Lit(Kit.Hex("#16324f"), .05f); var cizgi = Kit.Unlit(Color.white);
            Kit.Prim(PrimitiveType.Cube, "zemin", kok, new Vector3(0, -.05f, 0), new Vector3(2 * Kort.YARI_EN, .1f, 2 * Kort.YARI_BOY), zemin);
            Kit.Prim(PrimitiveType.Cube, "cevre", kok, new Vector3(0, -.08f, 0), new Vector3(2 * Kort.YARI_EN + 8, .1f, 2 * Kort.YARI_BOY + 8), dis);
            // Çizgiler 5 cm: servis çizgileri ve orta servis çizgisi (padelde dış sınırı duvar çizer).
            const float K = .05f, Y = .004f;
            for (int s = -1; s <= 1; s += 2)
                Kit.Prim(PrimitiveType.Cube, "servis", kok, new Vector3(0, Y, s * Kort.SERVIS_CIZGI), new Vector3(2 * Kort.YARI_EN, .002f, K), cizgi);
            Kit.Prim(PrimitiveType.Cube, "orta", kok, new Vector3(0, Y, 0), new Vector3(K, .002f, 2 * Kort.SERVIS_CIZGI), cizgi);

            // File: yarı saydam bant + üst şerit; direklerde 0,92, ortada 0,88 (görselde düz 0,90 yeter).
            var fileM = Kit.Clear(new Color(1, 1, 1, .32f), Kit.TelTex()); fileM.mainTextureScale = new Vector2(60, 6);
            Kit.Prim(PrimitiveType.Quad, "file", kok, new Vector3(0, .45f, 0), new Vector3(2 * Kort.YARI_EN, .9f, 1), fileM);
            Kit.Prim(PrimitiveType.Cube, "bant", kok, new Vector3(0, .9f, 0), new Vector3(2 * Kort.YARI_EN, .05f, .02f), cizgi);

            var cam = Kit.Clear(new Color(.75f, .9f, 1f, .13f));
            var tel = Kit.Clear(new Color(.85f, .9f, .95f, .55f), Kit.TelTex());
            var direk = Kit.Lit(Kit.Hex("#1b2430"), .3f);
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

        static void Panel(Transform kok, string ad, Vector3 pos, float en, float boy, float yaw, Material m, float doseme)
        {
            var g = Kit.Prim(PrimitiveType.Quad, ad, kok, pos, new Vector3(en, boy, 1), m);
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (m.mainTexture != null)
            {   // Tel dokusu panel boyuna göre döşenir; malzeme panel başına kopyalanır (kurulumda bir kez).
                var r = g.GetComponent<Renderer>(); r.material.mainTextureScale = new Vector2(en * 5, boy * 5);
            }
        }
    }
}
