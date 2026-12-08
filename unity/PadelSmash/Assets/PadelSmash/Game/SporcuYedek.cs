// YEDEK (2026-12-08 akşam): gerçek karakter SporcuView'da; bu ilkel figür yalnız karakter FBX'i yüklenemezse çizilir.
// Sporcu görünümü, YER TUTUCU (2026-12-08): gövde + baş + raketli kol, ilkel şekillerden. Amaç çekirdeğin oynanışını
// cihazda denemek; gerçek karakter, rig ve padel klipleri (bandeja, víbora, duvar çıkışı, küçük adımlar) Birdie'nin
// karakter hattıyla (tool/karakter, FBX) ayrı işte gelir. yasin'in ölçüsü: hareket anatomik olarak akıcı ve tüm gövde
// olmalı; bu yer tutucu o ölçüyü KARŞILAMAZ ve mağaza sürümüne girmez. Klip seçimi için gereken her şey Sporcu
// alanlarında hazır (vurus, ters, sw, hazir, hazirT, split, duvarCikisi).
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class SporcuYedek : MonoBehaviour
    {
        Transform govde, kol, golge; float yon; float egim;

        public static SporcuYedek Build(Transform parent, Sporcu s, Color renk)
        {
            var g = new GameObject("sporcu" + s.taraf + s.no); g.transform.SetParent(parent, false); var v = g.AddComponent<SporcuYedek>();
            v.yon = s.taraf == 0 ? 0 : 180;
            var ten = Kit.Lit(Kit.Hex("#e0b18a")); var forma = Kit.Lit(renk); var raket = Kit.Lit(Kit.Hex("#20242c"), .4f);
            v.govde = new GameObject("govde").transform; v.govde.SetParent(g.transform, false);
            Kit.Prim(PrimitiveType.Capsule, "beden", v.govde, new Vector3(0, .82f, 0), new Vector3(.42f, .78f, .3f), forma, true);
            Kit.Prim(PrimitiveType.Sphere, "bas", v.govde, new Vector3(0, 1.66f, 0), Vector3.one * .25f, ten, true);
            v.kol = new GameObject("kol").transform; v.kol.SetParent(v.govde, false); v.kol.localPosition = new Vector3(.26f, 1.38f, 0);
            Kit.Prim(PrimitiveType.Capsule, "onkol", v.kol, new Vector3(0, -.3f, 0), new Vector3(.09f, .3f, .09f), ten, true);
            // Padel raketi: delikli dolu kafa, kısa sap (tenis raketi değil).
            Kit.Prim(PrimitiveType.Cylinder, "sap", v.kol, new Vector3(0, -.68f, 0), new Vector3(.035f, .09f, .035f), raket, true);
            Kit.Prim(PrimitiveType.Sphere, "kafa", v.kol, new Vector3(0, -.92f, 0), new Vector3(.26f, .3f, .04f), raket, true);
            v.golge = Kit.Prim(PrimitiveType.Quad, "golge", g.transform, new Vector3(0, .01f, 0), Vector3.one * 1.1f, Kit.Clear(new Color(0, 0, 0, .35f), Kit.RadialTex())).transform;
            v.golge.localRotation = Quaternion.Euler(90, 0, 0);
            return v;
        }

        public void Ciz(Sporcu s, float dt)
        {
            transform.localPosition = Kit.W(s.x, s.y, 0);
            // Gövde koşu yönüne hafif eğilir, split step'te çöker; ani poz değişimi olmasın diye yumuşatılır.
            float hiz = Mathf.Sqrt(s.vx * s.vx + s.vy * s.vy);
            float hedefEgim = Mathf.Clamp(hiz * 2.2f, 0, 12);
            egim = Mathf.Lerp(egim, hedefEgim, 1 - Mathf.Exp(-10 * dt));
            float kosuYaw = hiz > .4f ? Mathf.Atan2(s.vx, s.vy) * Mathf.Rad2Deg : yon;
            float yaw = Mathf.LerpAngle(yon, kosuYaw, Mathf.Clamp01(hiz / 4f) * .35f);
            govde.localRotation = Quaternion.Euler(egim, yaw, 0);
            govde.localPosition = new Vector3(0, -.08f * Mathf.Sin(s.split * Mathf.PI), 0);
            // Kol: salınım sayacı 1 → 0. Baş üstü vuruşlarda kol yukarıdan, diğerlerinde yandan geçer; ters elde aynalanmaz,
            // gövdenin önünden sola uzanır (raket hep sağ elde).
            float p = 1 - s.sw; bool ust = s.vurus == Vurus.Bandeja || s.vurus == Vurus.Vibora || s.vurus == Vurus.Remate;
            Quaternion bos = Quaternion.Euler(-20, 0, s.ters ? 35 : -12), hedef;
            if (s.sw > 0)
            {
                float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(p * 2.2f));
                hedef = ust ? Quaternion.Euler(Mathf.Lerp(-200, -60, a), 0, -10) : Quaternion.Euler(Mathf.Lerp(-10, -100, a), s.ters ? Mathf.Lerp(-70, 40, a) : Mathf.Lerp(70, -40, a), s.ters ? 30 : -20);
            }
            else if (s.hazirT > 0) hedef = s.hazir == Vurus.Bandeja ? Quaternion.Euler(-170, 0, -15) : Quaternion.Euler(-35, s.ters ? -60 : 60, s.ters ? 30 : -20);
            else hedef = bos;
            kol.localRotation = Quaternion.Slerp(kol.localRotation, hedef, 1 - Mathf.Exp(-22 * dt));
        }
    }
}
