// Kort kenarı seyircisi (tur 5f, 2026-12-28; Tennis'in tribünü ve alkışından ilke). Padelde seyirci camın hemen arkasındadır: uzak camın
// arkasında iki sıra küçük figür, basamakla artar (mahalle kortunda kimse yok, büyük finalde dolu). Yakın camın arkasındaki sıra yalnız
// maç sonu sahnesinde görünür (oyunda o bölge başparmağın ve HUD'ın sakin zemini). Sayıda sıçrar, alkış kaydı çalar.
// Maliyet: figürler kurulumda renk başına TEK ağda birleşir (6 malzeme, ~70 köşe/figür), gölge yok, karede en çok 6 konum ataması ve
// yalnız sıçrarken. Hareketi azaltta sıçrama yok.
using System.Collections.Generic;
using UnityEngine;

namespace PadelSmash.Game
{
    public class SeyirciView : MonoBehaviour
    {
        // Basamak → figür sayısı (iki sıra toplamı).
        static readonly int[] SAYI = { 0, 8, 12, 16, 20, 24, 28 };
        static readonly string[] UST = { "#e4572e", "#2f6fd0", "#f0e9da", "#5b8f4a" }, TEN = { "#e9b48c", "#a9744f" };
        const float SURE = 1.3f;
        Transform uzak, yakin; readonly Transform[] grup = new Transform[12]; int grupN; float t = -1, guc; readonly List<Object> sahip = new List<Object>();
        public bool Var { get { return grupN > 0; } }

        public static SeyirciView Build(Transform parent, int basamak)
        {
            var g = new GameObject("seyirci"); g.transform.SetParent(parent, false); var v = g.AddComponent<SeyirciView>();
            int n = SAYI[Mathf.Clamp(basamak, 0, SAYI.Length - 1)]; if (n == 0) return v;
            v.uzak = v.Taraf("uzak", 1, n, 11u + (uint)basamak); v.yakin = v.Taraf("yakin", -1, n, 71u + (uint)basamak); v.yakin.gameObject.SetActive(false);
            return v;
        }
        public void YakinGoster(bool g) { if (yakin != null && yakin.gameObject.activeSelf != g) yakin.gameObject.SetActive(g); }
        public void Sevin(float g) { if (grupN == 0) return; t = 0; guc = g; }

        void Update()
        {
            if (t < 0) return;
            t += Mathf.Min(Time.unscaledDeltaTime, .05f); bool bitti = t >= SURE || Ayar.HareketAzalt; float son = Mathf.Clamp01((SURE - t) / .4f);
            for (int i = 0; i < grupN; i++)
            {
                float y = bitti ? 0 : Mathf.Abs(Mathf.Sin(t * 9f + i * 1.3f)) * .22f * guc * son; var p = grup[i].localPosition; p.y = y; grup[i].localPosition = p;
            }
            if (bitti) t = -1;
        }
        void OnDestroy() { for (int i = 0; i < sahip.Count; i++) if (sahip[i] != null) Destroy(sahip[i]); }

        static float Rnd(ref uint r) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return (r & 0xffff) / 65535f; }

        Transform Taraf(string ad, int yon, int n, uint r)
        {
            var kok = new GameObject(ad).transform; kok.SetParent(transform, false); int k = UST.Length + TEN.Length;
            var kose = new List<Vector3>[k]; var nor = new List<Vector3>[k]; var uc = new List<int>[k];
            for (int i = 0; i < k; i++) { kose[i] = new List<Vector3>(); nor[i] = new List<Vector3>(); uc[i] = new List<int>(); }
            int on = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {   // iki sıra: arka sıra yarım adım kaymış ve biraz yüksek; aralıklar düzensiz ki dizilmiş durmasınlar
                bool arka = i >= on; int j = arka ? i - on : i, m = arka ? n - on : on; float adim = Mathf.Min(1.05f, 9.2f / Mathf.Max(1, m));
                float x = (j - (m - 1) * .5f + (arka ? .5f : 0)) * adim + (Rnd(ref r) - .5f) * .3f, z = yon * ((arka ? 13.1f : 12.2f) + (Rnd(ref r) - .5f) * .2f), h = .93f + .16f * Rnd(ref r), taban = arka ? .35f : 0;
                int u = (int)(Rnd(ref r) * UST.Length) % UST.Length, te = UST.Length + (Rnd(ref r) < .65f ? 0 : 1);
                Don(kose[u], nor[u], uc[u], new Vector3(x, taban, z), GOVDE, h); Don(kose[te], nor[te], uc[te], new Vector3(x, taban, z), BAS, h);
            }
            for (int i = 0; i < k; i++)
            {
                if (kose[i].Count == 0) continue;
                var me = new Mesh { name = "seyirci" + i }; me.SetVertices(kose[i]); me.SetNormals(nor[i]); me.SetTriangles(uc[i], 0); me.RecalculateBounds(); me.UploadMeshData(true); sahip.Add(me);
                var g = new GameObject("grup" + i); g.transform.SetParent(kok, false); g.AddComponent<MeshFilter>().sharedMesh = me; var mr = g.AddComponent<MeshRenderer>();
                var ma = Kit.Lit(Kit.Hex(i < UST.Length ? UST[i] : TEN[i - UST.Length]), .05f); sahip.Add(ma); mr.sharedMaterial = ma;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; if (grupN < grup.Length) grup[grupN++] = g.transform;
            }
            // arka sıranın basamağı
            var b = Kit.Lit(Kit.Hex("#3a4152"), 0f); sahip.Add(b); Kit.Prim(PrimitiveType.Cube, "basamak", kok, new Vector3(0, .175f, yon * 13.2f), new Vector3(10.2f, .35f, .9f), b);
            return kok;
        }

        // Dönel profil (yarıçap, yükseklik), 8 dilim: gövde yuvarlak omuzlu, baş küre. Oyuncağa yakın, uzaktan okunan sade biçim.
        static readonly Vector2[] GOVDE = { new Vector2(.17f, 0), new Vector2(.21f, .45f), new Vector2(.27f, 1.0f), new Vector2(.24f, 1.28f), new Vector2(.08f, 1.38f) };
        static readonly Vector2[] BAS = { new Vector2(.02f, 1.34f), new Vector2(.17f, 1.43f), new Vector2(.2f, 1.57f), new Vector2(.14f, 1.71f), new Vector2(.01f, 1.76f) };
        static void Don(List<Vector3> k, List<Vector3> n, List<int> t, Vector3 p, Vector2[] pr, float h)
        {
            const int D = 8; int b0 = k.Count;
            for (int i = 0; i < pr.Length; i++)
            {
                Vector2 a = pr[Mathf.Max(0, i - 1)], c = pr[Mathf.Min(pr.Length - 1, i + 1)]; Vector2 eg = c - a; Vector2 nn = new Vector2(eg.y, -eg.x).normalized;
                for (int d = 0; d < D; d++) { float w = d * Mathf.PI * 2 / D, co = Mathf.Cos(w), si = Mathf.Sin(w); k.Add(p + new Vector3(co * pr[i].x, pr[i].y, si * pr[i].x) * h); n.Add(new Vector3(co * nn.x, nn.y, si * nn.x)); }
            }
            for (int i = 0; i < pr.Length - 1; i++) for (int d = 0; d < D; d++)
            {
                int a = b0 + i * D + d, b = b0 + i * D + (d + 1) % D; t.Add(a); t.Add(a + D); t.Add(b); t.Add(b); t.Add(a + D); t.Add(b + D);
            }
        }
    }
}
