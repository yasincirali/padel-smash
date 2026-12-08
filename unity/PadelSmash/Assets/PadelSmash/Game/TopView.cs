// Top görünümü: küre + zemin gölgesi. Top mobil ekranda okunabilsin diye gerçek çapının 2,6 katı (r2 karesinde 1,7 kat telefonda 2-3 piksel kalıyordu) çizilir (fizik gerçek
// çapla hesaplanır); gölge yüksekliği okutan tek ipucudur, lobda küçülüp solar.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class TopView : MonoBehaviour
    {
        Transform kure, golge; Material golgeM;
        const float OLCEK = 2.6f;

        public static TopView Build(Transform parent)
        {
            var g = new GameObject("top"); g.transform.SetParent(parent, false); var v = g.AddComponent<TopView>();
            v.kure = Kit.Prim(PrimitiveType.Sphere, "kure", g.transform, Vector3.zero, Vector3.one * Top.R * 2 * OLCEK, Kit.Lit(Kit.Hex("#d8f21c"), .1f), true).transform;
            v.golgeM = Kit.Clear(new Color(0, 0, 0, .45f), Kit.RadialTex());
            v.golge = Kit.Prim(PrimitiveType.Quad, "golge", g.transform, Vector3.zero, Vector3.one * .3f, v.golgeM).transform;
            v.golge.localRotation = Quaternion.Euler(90, 0, 0);
            return v;
        }

        public void Ciz(Top t)
        {
            kure.localPosition = Kit.W(t.x, t.y, Mathf.Max(t.z, Top.R * OLCEK));
            bool icerde = !t.disarda;
            golge.gameObject.SetActive(icerde);
            if (!icerde) return;
            float k = Mathf.Clamp01(1 - t.z / 6f);
            golge.localPosition = Kit.W(t.x, t.y, .012f);
            golge.localScale = Vector3.one * Mathf.Lerp(.55f, .26f, k);
            golgeM.color = new Color(0, 0, 0, Mathf.Lerp(.12f, .5f, k));
        }
    }
}
