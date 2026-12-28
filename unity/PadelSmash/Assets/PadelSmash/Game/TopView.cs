// Top görünümü. Top mobil ekranda okunabilsin diye gerçek çapının OLCEK katı (r2 karesinde 1,7 kat telefonda 2-3 piksel kalıyordu;
// 2,6 idi, 2026-12-10'dan beri 4,2, aşağıdaki okunurluk turu)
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
// 2026-12-10 okunurluk turu (yasin cihaz testi: "padelde top perspektifini anlayamıyorum"; r16/r19 karelerinde top 4-6 px nokta):
//  - Çizim ölçeği 2,6 → 4,2 (×1,6; G6). Fizik çapı aynı; yerden kaldırma formülü ölçekle birlikte değişir (görünen topun altı
//    temas anında zemine değer). Birdie tüy topu ×3,2 çizer; padel topu küre olduğu için aynı ekran boyuna 4,2 ile gelir.
//  - Kenar (rim): topun arkasında kameraya dönük tek quad, koyu lacivert halka + ince açık dış kenar. Kürenin derinliği halkanın
//    ortasını örter, yalnız dış bandı görünür: kum (Sahil) gibi açık zeminde koyu bant, gece mavisi gibi koyu zeminde açık kenar
//    topu ayırır (G5). Ek shader yok (Sprites/Default + koddan doku), karede yalnız konum/dönüş atanır.
//  - Yükseklik çubuğu (Birdie ShuttleView hLine: "z > .25'te kesikli yükseklik çizgisi"): topun altından tam altındaki
//    gölgeye ince dikey çizgi. 46° kamerada yükseklik ile derinlik aynı ekran yönüne düşer; çubuk ikisini ayırır (çubuğun dibi =
//    topun kort üstündeki yeri, boyu = yüksekliği). 0,35 m altında söner, 0,75 m'de tam (yere yakın topta gölge zaten bitişik).
//  - Gölge hiçbir yükseklikte kaybolmaz: yüksekteki en soluk alfa .12 → .26 (koyu zeminde de seçilsin).
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class TopView : MonoBehaviour
    {
        public const float OLCEK = 4.2f;          // çizim/fizik çap oranı (2026-12-10: 2,6 → 4,2)
        const float RIM = 1.34f;                  // kenar quad'ı / görünen çap
        const float CUBUK_ALT = .35f, CUBUK_UST = .75f;   // yükseklik çubuğunun belirip tamamlandığı yükseklik (m)
        const float CEKIRDEK_YUK = 1.2f;          // temas çekirdeğinin belirdiği yükseklik (m)
        const float SPIN_GORSEL_MAX = 15f, SPIN_YARI = 60f;   // görsel dönüş doyumu (rad/sn)
        const float UZAMA_MAX = .22f, UZAMA_HIZ = 30f;        // uçuşta hız boyunca uzama
        const float EZ_SURE = .14f;               // ezilmenin geri gelme süresi (sn)
        const float IZ_ESIK = 5f;                 // izin açıldığı hız (m/sn)

        Transform govde, kure, golge, cekirdek, izT, rim; Material golgeM, cekirdekM; TrailRenderer iz; LineRenderer cubuk;
        Texture2D topTex, radyal, rimTex;                 // alanlarda tutulur: Resources.UnloadUnusedAssets düşürmesin
        Quaternion kureRot = Quaternion.identity;
        float ezT = 1f, ezGuc; Vector3 ezYon = Vector3.up; bool ezYonBekle;
        Vector3 yer, oncekiYer; bool ilk = true;
        Color izRenk = Color.white; float izGenislik = .05f;

        // His yazar: vuruş duraklamasında ez sayacı durur; hareketi azaltta ez yarıya iner.
        [System.NonSerialized] public float ZamanOlcegi = 1f;
        [System.NonSerialized] public bool Azalt;
        public Vector3 Yer { get { return yer; } }
        // GameRoot bağlar: kenar quad'ı kameraya döner (yoksa Camera.main).
        [System.NonSerialized] public Camera Kam;
        public float GorunenYaricap { get { return Top.R * OLCEK; } }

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

            v.rimTex = RimTex();
            v.rim = Kit.Prim(PrimitiveType.Quad, "kenar", g.transform, Vector3.zero, Vector3.one * Top.R * 2 * OLCEK * RIM, Kit.Clear(Color.white, v.rimTex)).transform;
            var cg = new GameObject("yukseklik"); cg.transform.SetParent(g.transform, false); var cl = cg.AddComponent<LineRenderer>(); v.cubuk = cl;
            cl.sharedMaterial = Kit.Clear(Color.white); cl.useWorldSpace = false; cl.positionCount = 2; cl.alignment = LineAlignment.View; cl.numCapVertices = 0;
            cl.widthMultiplier = .022f; cl.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cl.receiveShadows = false; cl.enabled = false;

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

        // Kenar dokusu: merkezden .9'a kadar koyu lacivert (iç kısmı kürenin arkasında kalır), .9–1 açık kenar (yumuşak).
        static Texture2D RimTex(int n = 64)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n]; Color koyu = new Color(.04f, .07f, .16f), acik = new Color(.96f, .97f, 1f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - n / 2f + .5f) * (x - n / 2f + .5f) + (y - n / 2f + .5f) * (y - n / 2f + .5f)) / (n / 2f);
                Color c = d < .9f ? koyu : acik; float a = d < .9f ? .88f : .7f * Mathf.Clamp01((1f - d) / .06f);
                if (d >= .9f && d < .92f) c = Color.Lerp(koyu, acik, (d - .9f) / .02f);
                c.a = Mathf.Clamp01(a); px[y * n + x] = c;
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

        // Güç vuruşu izi (2026-12-13, arcade): üç tam zamanlamanın ödülü olan vuruşta iz altın renge döner, ~1,7 kat geniş ve
        // ~1,5 kat uzun kalır; yazı "Güç vuruşu!" ile birlikte gelir (durum yalnız renkle verilmez). His'in vuruş izinden SONRA çağrılır.
        static readonly Color GUC_IZ = new Color(1f, .78f, .2f, 1f);
        public void GucIz() { izRenk = GUC_IZ; izGenislik *= 1.7f; iz.time *= 1.5f; }

        // Temas anı (tur 5a, Core/VurusHis.cs): raket topa girerken ve tutarken çizilen top temas noktasında durur, çıkışta fizik
        // topuna yetişir. Fizik değişmez; gölge ve çubuk da çizilen yere göredir (top ile gölgesi ayrılmasın).
        [System.NonSerialized] public TemasAni Ani;
        // Mükemmel vuruşun izi (tur 5a): kendi rengi, 1,35 kat geniş ve 1,3 kat uzun (altın yalnız güç vuruşunun).
        public void KalinIz() { izGenislik *= 1.35f; iz.time *= 1.3f; }

        public Vector3 CizilenYer { get { return govde != null ? govde.position : Vector3.zero; } }   // video kaydı (2026-12-12)

        [System.NonSerialized] public Vector3 El; [System.NonSerialized] public float ElPay;   // servis bekleyişinde topu tutan avuç ve payı (GameRoot.ServisTopu)
        public void Ciz(Top t)
        {
            float dtGercek = Zaman.Dt, dt = dtGercek * ZamanOlcegi * Mathf.Clamp01(t.zamanK);
            float a = Mathf.Clamp01(t.araOran);
            float ax = t.onX + (t.x - t.onX) * a, ay = t.onY + (t.y - t.onY) * a, az = t.onZ + (t.z - t.onZ) * a;
            if (Ani != null && Ani.Kim >= 0 && Ani.Pay < 1f)
            {
                float p = Ani.Pay; ax = Ani.X + (ax - Ani.X) * p; ay = Ani.Y + (ay - Ani.Y) * p; az = Ani.Z + (az - Ani.Z) * p;
            }
            if (ElPay > 0) { ax += (El.x - ax) * ElPay; ay += (El.z - ay) * ElPay; az += (El.y - Top.R * (OLCEK - 1f) - az) * ElPay; }   // tur 5g: servis topu elde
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

            // ---- kenar: topun arkasında (kameradan uzakta) bir yarıçap, kameraya dönük ----
            var kam = Kam != null ? Kam : Camera.main;
            if (kam != null) { var kt = kam.transform; rim.localPosition = yer + kt.forward * (Top.R * OLCEK); rim.rotation = kt.rotation; }

            // ---- gölge ----
            bool icerde = !t.disarda;
            golge.gameObject.SetActive(icerde); cekirdek.gameObject.SetActive(icerde);
            if (icerde)
            {
                float k = Mathf.Clamp01(1 - az / 6f);
                golge.localPosition = Kit.W(ax, ay, .012f);
                golge.localScale = Vector3.one * Mathf.Lerp(.6f, .34f, k);   // 2026-12-10: top 4,2× çizildiği için gölge de büyüdü (yerde topun çapını geçer)
                golgeM.color = new Color(0, 0, 0, Mathf.Lerp(.26f, .45f, k));
                float c = Mathf.Clamp01(1 - az / CEKIRDEK_YUK); c *= c;
                cekirdek.localPosition = Kit.W(ax, ay, .013f);
                cekirdek.localScale = Vector3.one * Mathf.Lerp(.26f, .15f, c);
                cekirdekM.color = new Color(0, 0, 0, .62f * c);
            }
            // ---- yükseklik çubuğu: gölgeden topun altına ----
            float ca = icerde ? Mathf.Clamp01((az - CUBUK_ALT) / (CUBUK_UST - CUBUK_ALT)) : 0;
            cubuk.enabled = ca > .01f;
            if (cubuk.enabled)
            {
                cubuk.SetPosition(0, Kit.W(ax, ay, .015f)); cubuk.SetPosition(1, yer - Vector3.up * (Top.R * OLCEK));
                cubuk.startColor = new Color(1, 1, 1, .2f * ca); cubuk.endColor = new Color(1, 1, 1, .55f * ca);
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
