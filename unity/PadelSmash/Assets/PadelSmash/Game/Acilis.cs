// Açılış ekranı (yasin 2026-12-08: "splash için canlı bir loading hissi ... zekice bir şey"; önizlemeye "okdir" dedi,
// tek düzeltmesi "top fiziği daha sporun gerçeğine uygun olsun" idi). Fikir: yükleme çubuğu yok; kort loş açılır, top
// içeri sekerek girer ve her temasta (zemin, sol cam, zemin, zemin) dört projektörden biri yanar. Dört lamba = yükleme bitti.
//  - Görsel yasin'in gece kortu görseli (asıl /mnt/project-files/padel/marka/); içindeki gömülü top yamayla silindi,
//    çünkü top burada ayrı katmandır. Yazı ve hareket kodda kalır, görsele gömülmez (Birdie görsel kuralı).
//  - Top elle çizilmiş yay DEĞİL: kortun metre uzayında oyundaki sabitlerle benzetilir (yerçekimi, hava direnci, zemin
//    sekmesi Top.E_ZEMIN ile aynı 0,775, cam 0,80) ve görseldeki kort çizgilerinden ölçülen kamerayla ekrana izdüşer.
//  - Lamba yalnız yükleme o aşamaya geldiyse yanar (Ilerleme 0..1); yükleme geride kalırsa top yerinde sekmeye devam eder.
//  - Hareketi azalt (PlayerPrefs padel_hareket_azalt = 1): top yok, lambalar sırayla yanar.
// IMGUI ile çizilir: açılış birkaç saniye yaşar ve sonra yok edilir; kalıcı HUD gelince UI Toolkit'e taşınması gerekmez.
using UnityEngine;

namespace PadelSmash.Game
{
    public class Acilis : MonoBehaviour
    {
        public float Ilerleme = 1f;                 // GameRoot yazar: 0..1 gerçek yükleme aşaması
        public bool Acik { get { return !bitti; } }
        public int YananLamba { get { return yanan; } }

        // Görsel 430 px genişlik tabanında ölçüldü (asıl 1290x2796 → 430x932).
        const float GEN = 430f, BOY = 932f;
        // Kamera kalibrasyonu: file (y=0) ve servis çizgisi (y=-6,95) genişlik oranından derinlik 22,6 m, odak 634 px,
        // kamera yüksekliği 4,46 m, ufuk satırı 437, orta sütun 243.
        const float DERINLIK = 22.6f, ODAK = 634f, KAMERA_Z = 4.46f, UFUK = 437f, ORTA = 243f;
        const float G = 9.81f, E_ZEMIN = .775f, E_CAM = .80f, SURT = .80f, KD = .0193f;
        const float CIZIM_R = .2f;                   // okunurluk için çizim yarıçapı (m); fizik yarıçapı .033
        static readonly Vector2[] LAMBA = { new Vector2(402, 317), new Vector2(78, 317), new Vector2(137, 402), new Vector2(338, 402) };

        Texture2D zemin, topT, golgeT, halkaT, parlaT; readonly Texture2D[] karanlik = new Texture2D[4];
        readonly float[] lambaT = { -1, -1, -1, -1 };  // yandığı an (sn), -1 = sönük
        int yanan; float t, bitisT = -1; bool bitti, azalt;
        // top (metre): x enine, y boyuna (file 0, biz eksi), z yukarı
        float x = 1.6f, y = -15f, z = 1f, vx = -5.6f, vy = 5f, vz = 3.5f;
        // son temas halkası
        float halkaX, halkaY, halkaZ, halkaT0 = -9; bool halkaCam;

        public static Acilis Build(Transform parent)
        {
            var tex = Resources.Load<Texture2D>("acilis/kort_gece");
            if (tex == null) return null;           // görsel yoksa açılış atlanır, oyun doğrudan başlar
            var g = new GameObject("acilis"); g.transform.SetParent(parent, false); var a = g.AddComponent<Acilis>(); a.zemin = tex; a.Kur(); return a;
        }

        void Kur()
        {
            azalt = PlayerPrefs.GetInt("padel_hareket_azalt", 0) == 1;
            // Lamba başına karanlık örtü: komşu lambalarla normalleştirilmiş Gauss ağırlığı. Dördü birden çizilince kort
            // loş, biri kalkınca o lambanın bölgesi aydınlanır. 43x93 yeter, çift doğrusal büyütme geçişi yumuşatır.
            const int W = 43, H = 93; var px = new Color32[W * H]; var w = new float[4];
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < H; j++) for (int k = 0; k < W; k++)
                {
                    float gx = (k + .5f) * GEN / W, gy = (j + .5f) * BOY / H, top = 0;
                    for (int l = 0; l < 4; l++) { float dx = gx - LAMBA[l].x, dy = gy - (LAMBA[l].y + 40); w[l] = Mathf.Exp(-(dx * dx + dy * dy) / (2 * 110f * 110f)) + .10f; top += w[l]; }
                    float ex = gx - LAMBA[i].x, ey = gy - LAMBA[i].y;
                    float a = Mathf.Clamp01(w[i] / top * .70f + .45f * Mathf.Exp(-(ex * ex + ey * ey) / (2 * 12f * 12f)));
                    px[(H - 1 - j) * W + k] = new Color32(0, 5, 22, (byte)(a * 255));
                }
                var tx = new Texture2D(W, H, TextureFormat.RGBA32, false); tx.wrapMode = TextureWrapMode.Clamp; tx.SetPixels32(px); tx.Apply(false, true); karanlik[i] = tx;
            }
            topT = Daire(64, (d, u, v) => { float isik = Mathf.Clamp01(1.05f - .55f * Mathf.Sqrt((u + .3f) * (u + .3f) + (v + .35f) * (v + .35f))); return new Color(.84f * isik, .95f * isik, .24f * isik, Mathf.Clamp01((1 - d) * 16)); });
            golgeT = Daire(32, (d, u, v) => new Color(0, .02f, .1f, Mathf.Clamp01(1 - d) * .55f));
            halkaT = Daire(64, (d, u, v) => new Color(.84f, .95f, .24f, Mathf.Clamp01(1 - Mathf.Abs(d - .88f) * 12)));
            parlaT = Daire(32, (d, u, v) => new Color(1, .88f, .6f, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d)));
            if (azalt) { x = -2.5f; y = -6.3f; z = .033f; vx = vy = vz = 0; }
            else Ilerlet(.45f, false);               // top kadraja girmek üzereyken başla: açılış gereksiz uzamasın
        }

        delegate Color Boya(float d, float u, float v);
        static Texture2D Daire(int n, Boya f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp; var p = new Color[n * n];
            for (int j = 0; j < n; j++) for (int k = 0; k < n; k++) { float u = (k + .5f) / n * 2 - 1, v = (j + .5f) / n * 2 - 1; p[(n - 1 - j) * n + k] = f(Mathf.Sqrt(u * u + v * v), u, v); }
            t.SetPixels(p); t.Apply(false, true); return t;
        }

        void Update()
        {
            if (bitti) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); t += dt;
            if (azalt) { if (yanan < 4 && t > .35f * (yanan + 1)) Yak(); }
            else Ilerlet(dt, true);
            if (yanan == 4 && bitisT < 0) bitisT = t + .55f;   // dört lamba yandı: kısa bir nefes, sonra oyuna geç
            if (bitisT > 0 && t > bitisT + .35f) { bitti = true; Destroy(gameObject); }
        }

        void Yak() { if (yanan < 4 && Ilerleme >= (yanan + 1) * .25f - .001f) lambaT[yanan++] = t; }

        void Ilerlet(float sure, bool olayli)
        {
            const float H = 1f / 240f;
            for (float kalan = sure; kalan > 0; kalan -= H)
            {
                float v = Mathf.Sqrt(vx * vx + vy * vy + vz * vz);
                vx -= KD * v * vx * H; vy -= KD * v * vy * H; vz -= (G + KD * v * vz) * H;
                x += vx * H; y += vy * H; z += vz * H;
                if (z < .033f && vz < 0)
                {
                    z = .033f; vz = -vz * E_ZEMIN; vx *= SURT; vy *= SURT;
                    // Yükleme geride kaldıysa top sönmesin: yerinde küçük sekmelerle beklesin.
                    if (vz < 1.4f) { if (yanan < 4) { vz = 2.6f; vx *= .5f; vy *= .5f; } else vz = 0; }
                    if (olayli && vz > 0) Temas(false);
                }
                if (x < -5 && vx < 0) { x = -5; vx = -vx * E_CAM; if (olayli) Temas(true); }
                if (y > -1.2f && vy > 0) vy = 0;      // fileye yürümesin
            }
        }

        void Temas(bool cam) { halkaX = x; halkaY = y; halkaZ = cam ? z : 0; halkaT0 = t; halkaCam = cam; Yak(); }

        // metre → 430 tabanlı görsel pikseli; r = o derinlikte 1 m'nin piksel karşılığı
        static Vector2 Izd(float mx, float my, float mz, out float r) { float d = my + DERINLIK; r = ODAK / d; return new Vector2(ORTA + ODAK * mx / d, UFUK + ODAK * (KAMERA_Z - mz) / d); }

        void OnGUI()
        {
            if (bitti || Event.current.type != EventType.Repaint) return;
            GUI.depth = -100;
            // Görsel ekranı kaplar (taşan kenar kırpılır), ortadan hizalı: kort görselin ortasında olduğu için tablette de görünür.
            float sw = Screen.width, sh = Screen.height, k = Mathf.Max(sw / GEN, sh / BOY);
            float ox = (sw - GEN * k) * .5f, oy = (sh - BOY * k) * .5f;
            float soluk = bitisT > 0 ? Mathf.Clamp01(1 - (t - bitisT) / .35f) : 1;
            var tam = new Rect(ox, oy, GEN * k, BOY * k);
            GUI.color = new Color(1, 1, 1, soluk); GUI.DrawTexture(tam, zemin);
            for (int i = 0; i < 4; i++)
            {
                float a = lambaT[i] < 0 ? 0 : Mathf.Clamp01((t - lambaT[i]) / .10f);
                if (a < 1) { GUI.color = new Color(1, 1, 1, (1 - a) * soluk); GUI.DrawTexture(tam, karanlik[i]); }
                float p = lambaT[i] < 0 ? 0 : Mathf.Clamp01(1 - (t - lambaT[i]) / .35f);
                if (p > 0) { GUI.color = new Color(1, 1, 1, p * .6f * soluk); float pr = 46 * k; GUI.DrawTexture(new Rect(ox + LAMBA[i].x * k - pr, oy + LAMBA[i].y * k - pr, pr * 2, pr * 2), parlaT); }
            }
            float r1;
            float hd = t - halkaT0;
            if (hd >= 0 && hd < .4f && !azalt)
            {
                var hp = Izd(halkaX, halkaY, halkaZ, out r1); float rr = r1 * CIZIM_R * (1 + 2.2f * hd / .4f) * k;
                GUI.color = new Color(1, 1, 1, .65f * (1 - hd / .4f) * soluk);
                GUI.DrawTexture(halkaCam ? new Rect(ox + hp.x * k - rr * .5f, oy + hp.y * k - rr, rr, rr * 2) : new Rect(ox + hp.x * k - rr, oy + hp.y * k - rr * .3f, rr * 2, rr * .6f), halkaT);
            }
            if (!azalt)
            {
                float isik = .55f + .45f * yanan / 4f;
                var gp = Izd(x, y, 0, out r1); float gr = r1 * CIZIM_R * (1 + z * .25f) * k;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(1 - z / 4f) * soluk); GUI.DrawTexture(new Rect(ox + gp.x * k - gr, oy + gp.y * k - gr * .3f, gr * 2, gr * .6f), golgeT);
                if (x < -3.6f)
                {   // camdaki yansıma: ayna x → -10 - x
                    var yp = Izd(-10 - x, y, z, out r1); float yr = r1 * CIZIM_R * k;
                    GUI.color = new Color(.5f, .7f, .5f, .3f * Mathf.Clamp01((-3.6f - x) / .6f) * soluk); GUI.DrawTexture(new Rect(ox + yp.x * k - yr, oy + yp.y * k - yr, yr * 2, yr * 2), topT);
                }
                var tp = Izd(x, y, z, out r1); float tr = r1 * CIZIM_R * k;
                GUI.color = new Color(isik, isik, isik, soluk); GUI.DrawTexture(new Rect(ox + tp.x * k - tr, oy + tp.y * k - tr, tr * 2, tr * 2), topT);
            }
            GUI.color = Color.white;
        }
    }
}
