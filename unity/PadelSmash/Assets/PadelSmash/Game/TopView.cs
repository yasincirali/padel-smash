// Top görünümü. Top mobil ekranda okunabilsin diye gerçek çapının 2,6 katı (r2 karesinde 1,7 kat telefonda 2-3 piksel kalıyordu)
// çizilir (fizik gerçek çapla hesaplanır). Yalnız SUNUM: konum, hız ve dönüş Core/Top'tan okunur, hiçbiri geri yazılmaz.
// 2026-12-10 his turu (yasin: "Zemin ve top hissi çok kritik"):
//  - Gölge iki katman: geniş yumuşak leke (yüksekte büyük ve soluk) + temas çekirdeği (top 1,2 m altına inince belirip
//    daralan koyu nokta). Yukarıdan bakan kamerada yüksekliği okutan tek ipucu gölge; top yere yaklaştıkça çekirdek topun
//    altına "oturur", sekme anını göz yakalar.
//  - Dönüş okunsun diye koddan üretilmiş doku: keçe sarısı üstünde tenis/padel topu dikişi + küçük koyu işaret. Görsel dönüş
//    hızı gerçek açısal hızın doyurulmuş hâli (ω·15/(ω+60) rad/sn): 190 rad/sn'lik kesik 60 fps'te kare başına yarım tur
//    olup stroboskopla tersine dönüyor görünürdü; doyurulunca yön (topspin öne, kesik geriye yuvarlanır) okunur, hız sırası korunur.
//    Eksen dönüşümü: Core sağ el (x, y, z yukarı), Unity y↔z takaslı; takas determinantı −1 olduğundan açısal hız
//    vektörü işaret değiştirir: Unity ekseni = −Kit.W(wx, wy, wz).
//  - Ez-uzat (squash & stretch), yalnız ölçek: temasta (vuruş, zemin, cam, tel) temas normali boyunca ezilir, sönümlü yayla
//    geri gelir (hafif taşma); uçarken hız boyunca en çok %22 uzar. Ez sayacı His'in ZamanOlcegi ile akar: vuruş duraklamasında
//    top ezik bekler (arcade "darbe anı").
//  - Hız izi: tek TrailRenderer (yerel, yönetilen bellek ayırmaz). Renk/genişlik/ömür son vuruşun imzasından (His.Vurus →
//    IzAyarla); kare başına yalnız float/Color atanır. 5 m/sn altında iz kapanır (yuvarlanan top çizgi bırakmasın); top
//    ışınlanınca (yeni servis) iz temizlenir.
// 2026-12-10 fizik turu (yasin build 2: "top mekaniği gerçekçi değil"):
//  - Ara değerleme: Core 240 Hz adımlar, kare başına adım sayısı tamsayı. 60 fps'te gerçek hızda 4 ± 1, ağır çekimde (.45)
//    1 ya da 2 adım: son adımı çizmek topu kare kare iki kat hız değiştirerek takılan, yayı bozan bir harekete çeviriyordu.
//    Şimdi önceki adımla son adım arasında birikim oranıyla (Top.araOran) doğrusal ara değer çizilir; gecikme en çok bir adım
//    (4 ms oyun zamanı), yol değişmez. Işınlanmada (Koy) önceki = şimdiki, sıçrama olmaz.
//  - Yerden kaldırma: çizilen küre fizik topunun 2,6 katı. Eskiden merkez max(z, R·2,6)'ya kırpılıyordu: top z = 3,3 cm'de
//    sekerken görünen top 3,3–8,5 cm arasında yerde "yapışık" duruyordu (sekme anı birkaç kare düz). Şimdi tüm yol (2,6 − 1)·R
//    = 5,2 cm yukarı kaydırılır: görünen topun altı tam fizik temas anında zemine değer, yayın biçimi aynı.
//  - Dönüş ve ez sayacı His'in duraklamasıyla birlikte vuruş penceresinin ağır çekimiyle de akar (Top.zamanK): ağır çekimde
//    top yavaşlarken dönüşü gerçek hızda kalıp "kayan" bir top gibi görünüyordu.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class TopView : MonoBehaviour
    {
        const float OLCEK = 2.6f;
        const float CEKIRDEK_YUK = 1.2f;          // temas çekirdeğinin belirdiği yükseklik (m)
        const float SPIN_GORSEL_MAX = 15f, SPIN_YARI = 60f;   // görsel dönüş doyumu (rad/sn)
        const float UZAMA_MAX = .22f, UZAMA_HIZ = 30f;        // uçuşta hız boyunca uzama
        const float EZ_SURE = .14f;               // ezilmenin geri gelme süresi (sn)
        const float IZ_ESIK = 5f;                 // izin açıldığı hız (m/sn)

        Transform govde, kure, golge, cekirdek, izT; Material golgeM, cekirdekM; TrailRenderer iz;
        Texture2D topTex, radyal;                 // alanlarda tutulur: Resources.UnloadUnusedAssets düşürmesin
        Quaternion kureRot = Quaternion.identity;
        float ezT = 1f, ezGuc; Vector3 ezYon = Vector3.up; bool ezYonBekle;
        Vector3 yer, oncekiYer; bool ilk = true;
        Color izRenk = Color.white; float izGenislik = .05f;

        // His yazar: vuruş duraklamasında ez sayacı durur; hareketi azaltta ez yarıya iner.
        [System.NonSerialized] public float ZamanOlcegi = 1f;
        [System.NonSerialized] public bool Azalt;
        public Vector3 Yer { get { return yer; } }

        public static TopView Build(Transform parent)
        {
            var g = new GameObject("top"); g.transform.SetParent(parent, false); var v = g.AddComponent<TopView>();
            v.govde = new GameObject("govde").transform; v.govde.SetParent(g.transform, false);
            v.topTex = TopTex();
            var km = Kit.Lit(Color.white, .12f); km.mainTexture = v.topTex;
            v.kure = Kit.Prim(PrimitiveType.Sphere, "kure", v.govde, Vector3.zero, Vector3.one * Top.R * 2 * OLCEK, km, true).transform;
            v.radyal = Kit.RadialTex();
            v.golgeM = Kit.Clear(new Color(0, 0, 0, .45f), v.radyal);
            v.golge = Kit.Prim(PrimitiveType.Quad, "golge", g.transform, Vector3.zero, Vector3.one * .3f, v.golgeM).transform;
            v.golge.localRotation = Quaternion.Euler(90, 0, 0);
            v.cekirdekM = Kit.Clear(new Color(0, 0, 0, 0), v.radyal);
            v.cekirdek = Kit.Prim(PrimitiveType.Quad, "golge_cekirdek", g.transform, Vector3.zero, Vector3.one * .12f, v.cekirdekM).transform;
            v.cekirdek.localRotation = Quaternion.Euler(90, 0, 0);

            var ig = new GameObject("iz"); ig.transform.SetParent(g.transform, false); v.izT = ig.transform;
            var tr = ig.AddComponent<TrailRenderer>(); v.iz = tr;
            tr.time = .15f; tr.minVertexDistance = .05f; tr.widthMultiplier = .05f; tr.numCapVertices = 2; tr.autodestruct = false;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));
            tr.sharedMaterial = Kit.Clear(Color.white); tr.alignment = LineAlignment.View;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false; tr.emitting = false;
            return v;
        }

        // Keçe sarısı + beyaz dikiş (iki tepeli sinüs eğrisi, küre UV'sinde tenis topu dikişinin yaklaşığı) + bir koyu işaret.
        static Texture2D TopTex(int w = 128, int h = 64)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h]; Color kece = Kit.Hex("#d8f21c"), koyu = Kit.Hex("#9bb012"); uint r = 1234567u;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, vv = y / (float)h;
                float dikis = .5f + .2f * Mathf.Sin(u * 4 * Mathf.PI);                 // iki tam dalga: dikiş eğrisi
                float d = Mathf.Abs(vv - dikis) * h;                                     // piksel cinsinden uzaklık
                r ^= r << 13; r ^= r >> 17; r ^= r << 5; float gr = ((r & 0xFF) / 255f - .5f) * .06f;   // keçe dokusu
                Color c = kece * (1 + gr);
                float isaretU = Mathf.Abs(u - .25f) * w, isaretV = Mathf.Abs(vv - .25f) * h;
                if (isaretU * isaretU + isaretV * isaretV < 16) c = koyu;                // dönüş işareti
                if (d < 1.6f) c = Color.Lerp(Color.white, c, d / 1.6f * .6f);
                c.a = 1; px[y * w + x] = c;
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // Temas: normal (Unity dünya ekseni) boyunca ez; normal sıfırsa sonraki karede topun yeni hız yönü kullanılır (raket vuruşu).
        public void Darbe(Vector3 normal, float guc)
        {
            ezGuc = Mathf.Clamp(guc, 0f, .4f) * (Azalt ? .5f : 1f); ezT = 0f;
            if (normal.sqrMagnitude > 1e-6f) { ezYon = normal.normalized; ezYonBekle = false; } else ezYonBekle = true;
        }

        public void IzAyarla(Color renk, float genislik, float sure)
        {
            izRenk = renk; izGenislik = genislik; iz.time = sure;
        }

        public void Ciz(Top t)
        {
            float dtGercek = Mathf.Min(Time.unscaledDeltaTime, .05f), dt = dtGercek * ZamanOlcegi * Mathf.Clamp01(t.zamanK);
            float a = Mathf.Clamp01(t.araOran);
            float ax = t.onX + (t.x - t.onX) * a, ay = t.onY + (t.y - t.onY) * a, az = t.onZ + (t.z - t.onZ) * a;
            yer = Kit.W(ax, ay, Mathf.Max(az, Top.R) + Top.R * (OLCEK - 1f));
            Vector3 hizV = Kit.W(t.vx, t.vy, t.vz); float hiz = hizV.magnitude;

            // ---- dönüş ----
            Vector3 eksen = -Kit.W(t.wx, t.wy, t.wz); float w = eksen.magnitude;
            if (w > .5f && dt > 0)
            {
                float gorsel = SPIN_GORSEL_MAX * w / (w + SPIN_YARI);
                kureRot = Quaternion.AngleAxis(gorsel * dt * Mathf.Rad2Deg, eksen / w) * kureRot;
                kureRot = Quaternion.Normalize(kureRot);
            }

            // ---- ez-uzat ----
            if (ezYonBekle && hiz > .1f) { ezYon = hizV / hiz; ezYonBekle = false; }
            Vector3 yon; float boy;
            if (ezT < EZ_SURE && !ezYonBekle)
            {
                ezT += dt; float p = Mathf.Clamp01(ezT / EZ_SURE);
                boy = 1f - ezGuc * Mathf.Exp(-4f * p) * Mathf.Cos(p * Mathf.PI * 2.5f);   // ezik → hafif taşma → 1
                yon = ezYon;
            }
            else
            {
                if (ezYonBekle) ezT = Mathf.Min(ezT + dt, EZ_SURE);
                boy = 1f + UZAMA_MAX * Mathf.Clamp01(hiz / UZAMA_HIZ) * (Azalt ? .5f : 1f);
                yon = hiz > .1f ? hizV / hiz : Vector3.up;
            }
            float yan = 1f / Mathf.Sqrt(Mathf.Max(boy, .2f));   // hacim korunur
            govde.localPosition = yer;
            govde.localRotation = Quaternion.FromToRotation(Vector3.up, yon);
            govde.localScale = new Vector3(yan, boy, yan);
            kure.rotation = kureRot;

            // ---- gölge ----
            bool icerde = !t.disarda;
            golge.gameObject.SetActive(icerde); cekirdek.gameObject.SetActive(icerde);
            if (icerde)
            {
                float k = Mathf.Clamp01(1 - az / 6f);
                golge.localPosition = Kit.W(ax, ay, .012f);
                golge.localScale = Vector3.one * Mathf.Lerp(.55f, .26f, k);
                golgeM.color = new Color(0, 0, 0, Mathf.Lerp(.12f, .42f, k));
                float c = Mathf.Clamp01(1 - az / CEKIRDEK_YUK); c *= c;
                cekirdek.localPosition = Kit.W(ax, ay, .013f);
                cekirdek.localScale = Vector3.one * Mathf.Lerp(.2f, .1f, c);
                cekirdekM.color = new Color(0, 0, 0, .62f * c);
            }

            // ---- iz ----
            izT.localPosition = yer;
            if (ilk || (yer - oncekiYer).sqrMagnitude > 4f) { iz.Clear(); ilk = false; }
            oncekiYer = yer;
            bool acik = hiz > IZ_ESIK && icerde;
            iz.emitting = acik;
            if (acik)
            {
                float h = Mathf.Clamp01(hiz / 30f);
                iz.widthMultiplier = izGenislik * Mathf.Lerp(.5f, 1.25f, h);
                var bas = izRenk; bas.a = Mathf.Lerp(.25f, .8f, Mathf.Clamp01((hiz - IZ_ESIK) / 18f));
                var son = izRenk; son.a = 0;
                iz.startColor = bas; iz.endColor = son;
            }
        }
    }
}
