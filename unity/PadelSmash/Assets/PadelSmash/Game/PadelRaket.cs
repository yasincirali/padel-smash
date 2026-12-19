// Padel raketi ağı (2026-12-11, yasin'in seçtiği karakter sayfası /mnt/project-files/padel/marka/karakter_konsept_gpt.png):
// damla kafa, dolu yüz + 6×7 ızgarada yuvarlak delik (kenarda azalır), boğazda üçgen açıklık, kenar ve halkalı grip, sap dibinde
// bilek kayışı ilmeği; 38 mm kalınlık (yandan kenar rengi okunur). Tanım tool/karakter/insan.py padel_geo() ile birebir (önizleme
// renderları aynı raketi çizer); değişirse ikisi birlikte değişir.
// Ağ bir kez kurulur, dört sporcu paylaşır (kare başı tahsisat yok). Alt ağlar: 0 kenar+boğaz+grip (aksan rengi), 1 yüz (giyili
// raket rengi), 2 delikler ve üçgen açıklık (açık gri: deliğin arkasındaki zemin), 3 dip kapağı ve kayış (lacivert).
// Delikler gerçek boşluk değil, yüzün 0,6 mm önünde disk: kesme (alpha cutout) gölgelendiricisi gerekmez, built-in Standard yeter.
// Eksenler (metre): x enine, y yüz normali, z sap→kafa; sap dibi z = 0, kafa ucu z = 0,465.
using System.Collections.Generic;
using UnityEngine;

namespace PadelSmash.Game
{
    public static class PadelRaket
    {
        const int N = 28, SUTUN = 6, SATIR = 7;
        const float B = .130f, A = .130f, CZ = .335f, T = .038f, IC = .90f, BOYUN0 = .150f, GRIP_R = .017f, DELIK_R = .0068f, ARALIK = .031f;
        static Mesh ag;

        static Vector2 Dis(float t)
        {
            float c = Mathf.Cos(t), w = 1 - .62f * Mathf.Pow(Mathf.Max(0, -c), 1.5f);
            return new Vector2(B * Mathf.Sin(t) * w, CZ + A * c * (1 + .12f * Mathf.Max(0, -c)));
        }

        public static Mesh Ag()
        {
            if (ag != null) return ag;
            var v = new List<Vector3>(); var alt = new List<int>[4]; for (int i = 0; i < 4; i++) alt[i] = new List<int>();
            // Çokgen: merkez yelpazesi (damla hattı alt yarıda hafif içbükey; köşe yelpazesi orada üst üste binerdi).
            System.Action<int, Vector2[], float, bool> poli = (k, p, y, ters) =>
            {
                int o = v.Count; Vector2 m = Vector2.zero; for (int i = 0; i < p.Length; i++) m += p[i]; m /= p.Length;
                v.Add(new Vector3(m.x, y, m.y)); for (int i = 0; i < p.Length; i++) v.Add(new Vector3(p[i].x, y, p[i].y));
                for (int i = 0; i < p.Length; i++)
                {
                    int a = o + 1 + i, b = o + 1 + (i + 1) % p.Length;
                    if (ters) { alt[k].Add(o); alt[k].Add(b); alt[k].Add(a); } else { alt[k].Add(o); alt[k].Add(a); alt[k].Add(b); }
                }
            };
            System.Action<int, int, int, int, int> dortgen = (k, a, b, c, d) => { alt[k].Add(a); alt[k].Add(b); alt[k].Add(c); alt[k].Add(a); alt[k].Add(c); alt[k].Add(d); };

            var dis = new Vector2[N]; for (int i = 0; i < N; i++) dis[i] = Dis(2 * Mathf.PI * i / N);
            {   // kenar duvarı
                int o = v.Count;
                for (int i = 0; i < N; i++) v.Add(new Vector3(dis[i].x, -T / 2, dis[i].y));
                for (int i = 0; i < N; i++) v.Add(new Vector3(dis[i].x, T / 2, dis[i].y));
                for (int i = 0; i < N; i++) dortgen(0, o + i, o + (i + 1) % N, o + N + (i + 1) % N, o + N + i);
            }
            poli(0, dis, T / 2, false); poli(0, dis, -T / 2, true);
            var ic = new Vector2[N]; for (int i = 0; i < N; i++) ic[i] = new Vector2(dis[i].x * IC, CZ + (dis[i].y - CZ) * IC);
            poli(1, ic, T / 2 + .0008f, false); poli(1, ic, -T / 2 - .0008f, true);

            float yt = T / 2 + .0014f; var hex = new Vector2[6];
            for (int r = 0; r < SATIR; r++)
                for (int c = 0; c < SUTUN; c++)
                {
                    float x = (c - (SUTUN - 1) / 2f) * ARALIK, z = CZ + .045f - (r - (SATIR - 1) / 2f) * ARALIK * .92f;
                    if (!Icinde(ic, x, z, DELIK_R * 2.2f)) continue;
                    for (int i = 0; i < 6; i++) hex[i] = new Vector2(x + DELIK_R * Mathf.Cos(2 * Mathf.PI * i / 6), z + DELIK_R * Mathf.Sin(2 * Mathf.PI * i / 6));
                    poli(2, hex, yt, false); poli(2, hex, -yt, true);
                }
            float zt = CZ - A * .80f; var uc = new[] { new Vector2(-.022f, zt - .012f), new Vector2(.022f, zt - .012f), new Vector2(0, zt + .026f) };
            poli(2, uc, yt, false); poli(2, uc, -yt, true);

            // boğaz (kafadan gripe daralan yassı sekizgen) ve halkalı grip
            float zb = Dis(Mathf.PI).y;
            Tup(v, alt[0], new[] { BOYUN0, zb + .01f }, new[] { GRIP_R * 1.05f, .030f }, new[] { GRIP_R * 1.05f, T * .45f }, true, false);
            float g = GRIP_R;
            Tup(v, alt[0], new[] { .012f, .016f, .040f, .044f, .068f, .072f, .096f, .100f, BOYUN0 },
                new[] { g * 1.12f, g, g, g * 1.10f, g * 1.10f, g, g, g * 1.10f, g * 1.05f }, null, true, true);
            Tup(v, alt[3], new[] { -.004f, .012f }, new[] { g * 1.14f, g * 1.14f }, null, true, true);
            {   // bilek kayışı: kapalı ilmek (x-z düzleminde damla), dörtgen kesit
                const int n = 12; int o = v.Count;
                for (int i = 0; i < n; i++)
                {
                    float th = 2 * Mathf.PI * i / n, x = .016f * Mathf.Sin(th), z = -.006f - .034f * (1 - Mathf.Cos(th));
                    float tx = Mathf.Cos(th) * .016f, tz = Mathf.Sin(th) * .034f, L = Mathf.Sqrt(tx * tx + tz * tz), nx = tz / L, nz = -tx / L;
                    for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2; v.Add(new Vector3(x + nx * .0026f * Mathf.Cos(a), .0026f * Mathf.Sin(a), z + nz * .0026f * Mathf.Cos(a))); }
                }
                for (int j = 0; j < n; j++) for (int k = 0; k < 4; k++)
                    dortgen(3, o + j * 4 + k, o + j * 4 + (k + 1) % 4, o + ((j + 1) % n) * 4 + (k + 1) % 4, o + ((j + 1) % n) * 4 + k);
            }

            ag = new Mesh { name = "padel_raket" }; ag.SetVertices(v); ag.subMeshCount = 4;
            for (int i = 0; i < 4; i++) ag.SetTriangles(alt[i], i);
            ag.RecalculateNormals(); ag.RecalculateBounds(); ag.UploadMeshData(true);
            return ag;
        }

        // Sekizgen halkalar boyunca tüp (rx, ry: yarı eksenler; ry null = yuvarlak). Uç kapakları merkez yelpazesi.
        static void Tup(List<Vector3> v, List<int> t, float[] zs, float[] rx, float[] ry, bool kapak0, bool kapak1)
        {
            const int n = 8; int o = v.Count;
            for (int j = 0; j < zs.Length; j++)
                for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * i / n; v.Add(new Vector3(rx[j] * Mathf.Cos(a), (ry != null ? ry[j] : rx[j]) * Mathf.Sin(a), zs[j])); }
            for (int j = 0; j < zs.Length - 1; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = o + j * n + i, b = o + j * n + (i + 1) % n, c = o + (j + 1) * n + (i + 1) % n, d = o + (j + 1) * n + i;
                    t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d);
                }
            // kapak köşeleri ayrı (sert kenar): yan yüzlerle ortak normal kapağı yuvarlak gösterirdi
            if (kapak0) Kapak(v, t, o, n, zs[0], true);
            if (kapak1) Kapak(v, t, o + (zs.Length - 1) * n, n, zs[zs.Length - 1], false);
        }
        static void Kapak(List<Vector3> v, List<int> t, int halka, int n, float z, bool ters)
        {
            int m = v.Count; v.Add(new Vector3(0, 0, z)); for (int i = 0; i < n; i++) v.Add(v[halka + i]);
            for (int i = 0; i < n; i++)
            {
                int a = m + 1 + i, b = m + 1 + (i + 1) % n;
                if (ters) { t.Add(m); t.Add(b); t.Add(a); } else { t.Add(m); t.Add(a); t.Add(b); }
            }
        }

        static bool Icinde(Vector2[] p, float x, float z, float pay)
        {
            bool w = false; int n = p.Length; float enk = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % n];
                if ((a.y > z) != (b.y > z) && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) w = !w;
                enk = Mathf.Min(enk, (new Vector2(x, z) - a).magnitude);
            }
            return w && enk > pay;
        }
    }
}
