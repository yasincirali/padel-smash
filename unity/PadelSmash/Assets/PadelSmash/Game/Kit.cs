// Görünüm yardımcıları (Birdie Kit kalıbı): Core koordinatını Unity'ye çevirir, koddan malzeme ve ilkel üretir.
// Core: x enine, y boyuna, z yukarı. Unity: x sağ, y yukarı, z ileri. Çevirme yok (taraf 0 kameraya yakın, +z'ye bakar).
using UnityEngine;

namespace PadelSmash.Game
{
    // Görünüm saati (2026-12-12, CI ekran turu video kaydı; yasin "top hâlâ havada uçuyor gibi"). Oyun, girdi ve görünüm gerçek
    // zamanı yalnız buradan okur. Oyunda Sabit 0'dır ve davranış eskisinin birebir aynısıdır (Dt = min(unscaledDeltaTime, .05),
    // Simdi = unscaledTime). Video kaydında (EkranTuru.VideoKayit) Sabit = 1/60: yazılım GL kareyi ~130 ms'de çizse de her kare
    // tam 1/60 sn ilerler, kayıt 60 fps oynatılınca telefonun gösterdiğine eşit olur. Neden Time.captureFramerate yetmiyor:
    // Birdie r346 ölçümü (2026-12-04) captureDeltaTime açıkken unscaledDeltaTime'ın gerçek kare süresinde kaldığını gösterdi
    // (0,054); oyun ölçeksiz zaman okuduğu için .05 sınırında yavaşlardı. Simdi kaydırma izinin ms damgasıdır: duvar saati
    // okusaydı kaydırma hızı ~8 kat düşük okunur, her fiske "yavaş" (lob) sayılırdı.
    public static class Zaman
    {
        static float sabit, t0; static int k0;
        public static float Sabit { get { return sabit; } }
        public static void SabitKur(float dt) { if (dt > 0) { t0 = Simdi; k0 = Time.frameCount; } sabit = Mathf.Max(0, dt); }
        public static float Dt { get { return sabit > 0 ? sabit : Mathf.Min(Time.unscaledDeltaTime, .05f); } }
        public static float Simdi { get { return sabit > 0 ? t0 + (Time.frameCount - k0) * sabit : Time.unscaledTime; } }
    }

    public static class Kit
    {
        public static Vector3 W(float x, float y, float z) { return new Vector3(x, z, y); }

        static Shader std, spr, unl;
        public static Material Lit(Color c, float smooth = .2f)
        {
            if (std == null) std = Shader.Find("Standard");
            var m = new Material(std); m.color = c; m.SetFloat("_Glossiness", smooth); return m;
        }
        // Saydam, iki yüzlü (cam, tel, gölge): Sprites/Default her yapıda bulunur.
        public static Material Clear(Color c, Texture tex = null)
        {
            if (spr == null) spr = Shader.Find("Sprites/Default");
            var m = new Material(spr); m.color = c; if (tex != null) m.mainTexture = tex; return m;
        }
        public static Material Unlit(Color c)
        {
            if (unl == null) unl = Shader.Find("Unlit/Color");
            var m = new Material(unl != null ? unl : Shader.Find("Sprites/Default")); m.color = c; return m;
        }

        public static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool golge = false)
        {
            var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);   // fizik Core'da; çarpıştırıcı boşuna yük
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = golge ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static Color Hex(string h) { Color c; return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.magenta; }

        // Yumuşak kenarlı daire (top ve sporcu gölgesi).
        public static Texture2D RadialTex(int n = 64)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - n / 2f) * (x - n / 2f) + (y - n / 2f) * (y - n / 2f)) / (n / 2f);
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d));
            }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }

        // Tel örgü dokusu: saydam zemin üstünde çapraz çizgiler (döşenir).
        public static Texture2D TelTex(int n = 32)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                bool cizgi = (x + y) % n < 2 || (x - y + n) % n < 2;
                px[y * n + x] = cizgi ? new Color32(255, 255, 255, 235) : new Color32(255, 255, 255, 18);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
