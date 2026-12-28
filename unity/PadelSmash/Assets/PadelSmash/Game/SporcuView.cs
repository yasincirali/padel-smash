// Sporcu görünümü: gerçek karakter (yasin 2026-12-08: "kutularla değil, free karakterlerle ilerleyelim").
// Model Birdie'nin "oyuncak" figürü (kendi üretimimiz; taban ağ MakeHuman CC0, 37 klip tool/karakter ile bizim): Resources/karakter.
// Klipler: Birdie'nin 37 badminton klibi + 9 padel klibi (p_*, 2026-12-09: bandeja, víbora, vole, servis, lob, cam çıkışı).
// Ayak işi: koşu, chassé, split Birdie'nin; padel hazır duruşu (p_hazir), ayar adımları (p_ayar) ve cama çekilme (p_geri_*) kendi kliplerimiz.
//  - Raket: FBX'teki badminton raketi gizlenir; aynı tutuş ekseninde padel raketi kurulur (2026-12-11: konseptin damla kafalı,
//    delikli raketi, PadelRaket.Ag tek paylaşılan ağ; eskiden ilkel silindirler).
//  - Klip zamanı Core'dan: vuruş öncesi hazirT (maç saati) temas karesine geri sayar, vuruş sonrası sw (1 → 0) takibi oynatır.
//  - Klipler elle örneklenir (Animation.Sample; Birdie kalıbı): durum makinesi yok, iki klip arası kısa karışım var.
//  - FBX yüklenemezse SporcuYedek (ilkel figür) çizilir; oyun durmaz.
//  - Zemin hissi (2026-12-10, yasin ilk TestFlight: "Hareketler zemine göre değil, kayıyor zeminde"; "zemin hissi çok kritik"):
//    ayak işi Birdie PlayerView/Match.AyakIsi kalıbıyla yeniden kuruldu: gövde gidişe döner, klip gövde çerçevesinden ve hız
//    bandından seçilir, faz klibin eksenine düşen işaretli yolla ilerler, vuruş/hazırlıkta bacaklar ayak işinden (alt beden
//    katmanı), en sonda basan ayak dünyada kilitlenir (iki kemik IK). Ayrıntı ve ölçüm "Ayak işi" bölümünde.
//  - Oyuncunun görünümü (2026-12-10, menü Karakter): saç, forma, raket çerçevesi ve aksesuar (kafa bandı / bileklik) giyili
//    eşyadan gelir (Gorunum, GameRoot.OyuncuKur); diğer üç sporcu takım görünümünde.
//  - Konsept görünümü (2026-12-11, yasin'in karakter sayfası): forma üç parça (forma / panel / aksan), bileklik hep sağ bilekte,
//    kafa bandı varsayılan; renk kuralı Gorunum'un altındaki notta.
//  - Skin yapısı (2026-12-11, oyuncak turu; sözleşme docs/karakter_skin_yapisi.md): FBX parçaları "oy_<parça>__<parça>": bas ve ten
//    (deri), yuz (göz/kaş/ağız atlası), forma/panel/aksan (üst), sort/sortserit (alt), corap, bilek, bant, sac_<biçim>, ayk_<model>
//    (yuva 0 saya, 1 panel, 2 atlas). Eski tek atlas ağı "govde" de tanınır (eski FBX ile çalışsın).
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class SporcuView : MonoBehaviour
    {
        const float OLCEK = 1.75f;                 // model birimi → metre (Birdie ile aynı; figür ~1,65 m)
        const float BUYUT = 1.3f;                  // okunurluk: ilk gerçek karede (r5) 20 m'lik kortta figür telefonda ~30 px kaldı; top gibi figür de büyük çizilir (fizik ve erişim Core'da, değişmez)
        const float FPS = 30f;
        [System.Serializable] class Klip { public string name; public int first, last; public bool loop; public int poses; public int hitK; public float adim; }
        [System.Serializable] class Meta { public Klip[] clips; }
        static Dictionary<string, Klip> klipler;

        SporcuYedek yedek; Transform yon, model; Animation anim;
        readonly Dictionary<string, AnimationState> durum = new Dictionary<string, AnimationState>(); AnimationState[] durumlar;
        string simdi = "idle", onceki; float simdiT, oncekiT, karisim = 1, faz, bosT; int sagIsaret; float yonTaban;
        public string Tani = "";

        static readonly string[] SAC = { "kisa", "atkuyrugu", "yan", "topuz" };
        static readonly string[] SAC_RENK = { "#5a3a24", "#4e3220", "#1a1a1e", "#8a5a2b" };   // 0: konseptin kahvesi (2026-12-11; oyuncu kim = 0)

        // Oyuncunun giydikleri (2026-12-10 menü C, Karakter sayfası): yalnız insan oyuncunun görünümüne verilir, diğer üç sporcu null
        // (eski görünüm birebir). sac = katalog anahtarı (SAC listesindeki mesh adı), forma rengi Build'in renk argümanıdır.
        // aksesuar "yok" / "bant" (kafa bandı) / "bileklik": FBX'te "__bant" ve "__bilek" parçaları var; seçilmeyen gizlenir.
        public sealed class Gorunum { public string sac = "kisa", aksesuar = "bant"; public Color raket = new Color(.043f, .086f, .188f), aksRenk = new Color(.843f, .949f, .235f); public Color? sort, aykSaya, aykPanel; }   // 2026-12-13: şort + ayakkabı yuvaları (null = takım varsayılanı)

        // Forma deseni (2026-12-11, yasin'in seçtiği karakter sayfası): FBX'te forma üç parça: "__forma" ana renk (lacivert), "__panel"
        // alt-sol panel (saha mavisi), "__aksan" sağ kalçadan sol göğse çapraz şerit + şort yan şeritleri (limon). Ana renk Build'in renk
        // argümanı (takım / giyili kıyafet); panel ondan türetilir (koyu renkte açılır, açık renkte koyulaşır; varsayılan lacivertte tam
        // konsept mavisi), aksan takımın vurgu rengi: bizim takım limon, rakip (mercan forma) kırık beyaz. Ana renk limona yakınsa
        // aksan lacivert olur (limon formada limon şerit kaybolurdu). Kafa bandı aksan rengi, bileklik lacivert (giyili aksesuar
        // rengi bunları ezer). Hepsi Build anında bir kez; kare başı tahsisat yok.
        static readonly Color LACIVERT = new Color(.043f, .086f, .188f), SAHA_MAVI = new Color(.102f, .373f, .769f), LIMON = new Color(.843f, .949f, .235f), KIRIK = new Color(.957f, .945f, .918f);
        // Deri ve şort (2026-12-11 skin yapısı): eskiden atlastaydı; artık ayrı parça, bir skin ten/şort rengini yalnız burada değiştirir.
        // 3. geçiş (2026-12-11): konseptin açık sıcak teni #F4B183 (eski #EAB68E pembemsi-koyu okunuyordu); oyuncak.py TEN ile aynı.
        static readonly Color TEN = new Color(.957f, .694f, .514f), SORT = LACIVERT;
        static float Fark(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b); }
        static Color Panel(Color c)
        {
            if (Fark(c, LACIVERT) < .03f) return SAHA_MAVI;
            float h, s, v; Color.RGBToHSV(c, out h, out s, out v);
            return v < .55f ? Color.HSVToRGB(h, Mathf.Min(1, s * 1.1f), Mathf.Min(1, v + .58f)) : Color.HSVToRGB(h, s, v * .78f);
        }
        Gorunum gor;

        public static SporcuView Build(Transform parent, Sporcu s, Color renk, Gorunum gorunum = null)
        {
            var g = new GameObject("sporcu" + s.taraf + s.no); g.transform.SetParent(parent, false); var v = g.AddComponent<SporcuView>();
            v.sagIsaret = s.taraf == 0 ? 1 : -1; v.yonTaban = s.taraf == 0 ? 0 : 180;
            var prefab = Resources.Load<GameObject>("karakter/oyuncak");
            if (prefab == null) { v.yedek = SporcuYedek.Build(g.transform, s, renk); v.yedek.transform.localPosition = Vector3.zero; v.Tani = "FBX yok, yedek figür"; return v; }
            if (klipler == null)
            {
                klipler = new Dictionary<string, Klip>(); var js = Resources.Load<TextAsset>("karakter/oyuncak_clips");
                var meta = js != null ? JsonUtility.FromJson<Meta>(js.text) : null;
                if (meta != null && meta.clips != null) foreach (var c in meta.clips) klipler[c.name] = c;
            }
            v.yon = new GameObject("yon").transform; v.yon.SetParent(g.transform, false); v.yon.localRotation = Quaternion.Euler(0, s.taraf == 0 ? 0 : 180, 0);
            v.model = Instantiate(prefab, v.yon).transform; v.model.localPosition = Vector3.zero; v.model.localScale = Vector3.one * OLCEK * BUYUT;
            v.gor = gorunum; v.Kur(s, renk);
            var golge = Kit.Prim(PrimitiveType.Quad, "golge", g.transform, new Vector3(0, .012f, 0), Vector3.one * 1.4f, Kit.Clear(new Color(0, 0, 0, .35f), Kit.RadialTex())).transform;
            golge.localRotation = Quaternion.Euler(90, 0, 0); v.golge = golge;
            return v;
        }

        static string Etiket(string ad) { int i = ad.LastIndexOf("__"); if (i < 0) return null; string e = ad.Substring(i + 2); int n = e.IndexOf('.'); return n >= 0 ? e.Substring(0, n) : e; }

        void Kur(Sporcu s, Color renk)
        {
            int kim = s.taraf * 2 + s.no; string sac = gor != null && System.Array.IndexOf(SAC, gor.sac) >= 0 ? gor.sac : SAC[kim % SAC.Length];
            var atlas = Resources.Load<Texture2D>("karakter/oyuncak_govde"); var sacTx = Resources.Load<Texture2D>("karakter/oyuncak_sac");
            if (atlas != null) atlas.filterMode = FilterMode.Point;   // 8x8 düz renk hücresi: komşu hücreye sızmasın
            if (sacTx != null) sacTx.wrapMode = TextureWrapMode.Repeat;
            var govdeM = Kit.Lit(Color.white, .15f); if (atlas != null) govdeM.mainTexture = atlas;
            Color aksan = s.taraf == 0 ? LIMON : KIRIK; if (Fark(renk, aksan) < .35f) aksan = LACIVERT;
            var formaM = Kit.Lit(renk, .15f); var panelM = Kit.Lit(Panel(renk), .15f); var aksanM = Kit.Lit(aksan, .2f);
            var bantM = Kit.Lit(gor != null && gor.aksesuar == "bant" ? gor.aksRenk : aksan, .2f);
            var bilekM = Kit.Lit(gor != null && gor.aksesuar == "bileklik" ? gor.aksRenk : LACIVERT, .2f);
            var tenM = Kit.Lit(TEN, .15f); var sortM = Kit.Lit(gor != null && gor.sort.HasValue ? gor.sort.Value : SORT, .15f); var corapM = Kit.Lit(KIRIK, .1f);
            var aykM = new[] { Kit.Lit(gor != null && gor.aykSaya.HasValue ? gor.aykSaya.Value : KIRIK, .3f), Kit.Lit(gor != null && gor.aykPanel.HasValue ? gor.aykPanel.Value : SAHA_MAVI, .3f), govdeM };   // ayakkabı: yuva 0 saya (kırık beyaz), 1 yan panel + topuk (saha mavisi), 2 atlas (taban, bağcık, balıksırtı)
            var aykEskiM = new[] { aykM[0], govdeM };   // eski FBX: iki yuva
            var sacM = Kit.Lit(Kit.Hex(SAC_RENK[kim % SAC_RENK.Length]), .2f); if (sacTx != null) sacM.mainTexture = sacTx;
            Renderer kafaR = null, sapR = null; int acik = 0; bool sacBulundu = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string ad = r.gameObject.name, e = Etiket(ad); bool goster = true;
                if (e == "govde" || e == "yuz") r.sharedMaterial = govdeM;
                else if (e == "ten" || e == "bas") r.sharedMaterial = tenM;
                else if (e == "sort") r.sharedMaterial = sortM;
                else if (e == "sortserit") r.sharedMaterial = aksanM;   // şort yan şeridi takımın vurgu rengi (forma aksanıyla aynı malzeme)
                else if (e == "corap") r.sharedMaterial = corapM;
                else if (e == "forma") r.sharedMaterial = formaM;
                else if (e == "panel") r.sharedMaterial = panelM;
                else if (e == "aksan") r.sharedMaterial = aksanM;
                else if (e == "bant") { goster = gor == null || gor.aksesuar == "bant"; if (goster) r.sharedMaterial = bantM; }   // "yok"/"bileklik": bant gizli
                else if (e == "bilek") r.sharedMaterial = bilekM;   // 2026-12-11: sağ bilekte ter bilekliği kıyafetin parçası (konsept), aksesuar rengini değiştirir
                else if (e == "sac") { goster = ad.StartsWith("sac_" + sac + "__"); if (goster) { r.sharedMaterial = sacM; sacBulundu = true; } }
                else if (e == "ayakkabi") { goster = ad.StartsWith("ayk_klasik__"); if (goster) { int n = r.sharedMaterials.Length; if (n == 3) r.sharedMaterials = aykM; else if (n == 2) r.sharedMaterials = aykEskiM; } }
                else if (e == "cerceve") { kafaR = r; goster = false; }
                else if (e == "grip") { sapR = r; goster = false; }
                else if (e == "koyu" || e == "tel" || e == "tel2" || e == "tuy" || e == "mantar") goster = false;
                r.gameObject.SetActive(goster); if (!goster) continue; acik++;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var sk = r as SkinnedMeshRenderer; if (sk != null) sk.updateWhenOffscreen = true;   // sınır gerçek pozdan: koşarken kırpılmasın
            }
            anim = model.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.AlwaysAnimate;
                var l = new List<AnimationState>(); foreach (AnimationState st in anim) { l.Add(st); durum[st.name] = st; st.enabled = false; st.wrapMode = WrapMode.ClampForever; }
                durumlar = l.ToArray();
                Ornekle("idle", 0, null, 0, 1);
            }
            // Ön yönü: omuzlardan (sağ - sol) ve baştan; model hangi eksende gelirse gelsin ileri = yerel +Z olur.
            Transform bas = null, sol = null, sag = null, el = null, pivot = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant(); if (n.Contains("__")) continue;
                if (bas == null && n == "head") bas = t;
                if (n.Contains("upperarm")) { if (n.EndsWith("_l") || n.EndsWith(".l")) sol = t; else if (n.EndsWith("_r") || n.EndsWith(".r")) sag = t; }
                if (n == "hand_r") el = t; if (n == "raket_pivot") pivot = t;
            }
            if (bas != null && sol != null && sag != null)
            {
                Vector3 yukari = yon.InverseTransformPoint(bas.position), saga = yon.InverseTransformPoint(sag.position) - yon.InverseTransformPoint(sol.position);
                Vector3 ileri = Vector3.Cross(saga, yukari); ileri.y = 0;
                if (ileri.sqrMagnitude > 1e-6f) model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(ileri.normalized, Vector3.up)) * model.localRotation;
            }
            basK = bas; if (bas != null) basEksen = Quaternion.Inverse(bas.rotation) * yon.forward;   // ön düzeltmesinden sonra, hazır duruşta
            RaketKur(pivot != null ? pivot : el, kafaR, sapR);
            string ayakTani = AyakKur();
            Tani ="oyuncak · klip " + (durumlar != null ? durumlar.Length : 0) + " · açık parça " + acik + " · saç " + (sacBulundu ? sac : "YOK") + " · raket " + (kafaR != null && sapR != null ? "eksen ölçüldü" : "varsayılan eksen") + (bas == null || sol == null || sag == null ? " · ÖN YÖNÜ ÖLÇÜLEMEDİ" : "") + " · " + ayakTani;
        }

        // Padel raketi: 45,5 cm, kafa 26 cm, kalınlık 3,8 cm (FIP sınırları), dolu ve delikli yüz. Eksen FBX'teki badminton
        // raketinden ölçülür (sap merkezi → kafa merkezi), yüz normali kafa ağının en ince ekseni; böylece klip pozlarındaki
        // tutuş ve yüz açısı korunur. Okunurluk için 1,15 kat çizilir. Raket hep sağ elde (pivot hand_r / raket_pivot).
        void RaketKur(Transform tut, Renderer kafaR, Renderer sapR)
        {
            if (tut == null) return;
            Vector3 eksen = tut.up, normal = tut.forward, bas = tut.position;
            if (kafaR != null && sapR != null)
            {
                kafaR.gameObject.SetActive(true); sapR.gameObject.SetActive(true);
                Vector3 kc = kafaR.bounds.center, sc = sapR.bounds.center; var lb = kafaR.localBounds; var kt = kafaR.transform; var ksk = kafaR as SkinnedMeshRenderer; if (ksk != null && ksk.rootBone != null) kt = ksk.rootBone;
                kafaR.gameObject.SetActive(false); sapR.gameObject.SetActive(false);
                if ((kc - sc).sqrMagnitude > 1e-5f)
                {
                    eksen = (kc - sc).normalized; bas = sc;
                    Vector3 b = lb.size; Vector3 yerel = b.x <= b.y && b.x <= b.z ? Vector3.right : b.y <= b.z ? Vector3.up : Vector3.forward;
                    normal = kt.TransformDirection(yerel);
                }
            }
            normal = Vector3.ProjectOnPlane(normal, eksen); if (normal.sqrMagnitude < 1e-4f) normal = Vector3.Cross(eksen, Vector3.right); normal.Normalize();
            var kok = new GameObject("padel_raket").transform; kok.position = bas - eksen * .06f; kok.rotation = Quaternion.LookRotation(eksen, normal);
            const float K = 1.15f * BUYUT;   // el ölçeğiyle birlikte büyür
            // 2026-12-11 konsept raketi (PadelRaket.Ag, paylaşılan tek ağ, 4 alt ağ): kenar/grip takımın aksan rengi (bizde limon),
            // yüz giyili raket rengi (varsayılan lacivert), delikler açık gri, kayış lacivert. Eski ilkel raket (açık çerçeve +
            // mercan yüz, r5 okunurluk kararı) konseptle değişti: limon kenar mavi kortta yüzden daha iyi ayrılıyor.
            kok.localScale = Vector3.one * K;
            Color aksan = sagIsaret > 0 ? LIMON : KIRIK;
            var mf = kok.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = PadelRaket.Ag();
            var mr = kok.gameObject.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.sharedMaterials = new[] { Kit.Lit(aksan, .35f), Kit.Lit(gor != null ? gor.raket : LACIVERT, .3f), Kit.Lit(Kit.Hex("#c9ced6"), .2f), Kit.Lit(LACIVERT, .1f) };
            kok.SetParent(tut, true);
            // Raket kafasının merkezi (PadelRaket.CZ, 2026-12-12 B1): ekran turu raket–top uzaklığını buradan ölçer; ağın parçası değil.
            raketKafa = new GameObject("raket_kafa_merkez").transform; raketKafa.SetParent(kok, false); raketKafa.localPosition = new Vector3(0, 0, .335f);
        }
        Transform raketKafa, golge;

        // alt/altT/altW: alt beden katmanı (ayak işi klibinin "_alt" kopyası, katman 1; AltKatmanKur notu).
        // a2/b2 (2026-12-12, tur-2 B1): yükseklik harmanının eş klibi. a ile a2 aynı vuruşun alçak ve yüksek pozudur (ör. p_chiquita
        // ve drive), ikisi de kendi temas karesine göre aynı anda oynar; payları (1 − m, m). Böylece raket topun yüksekliğine bütün
        // gövdeyle iner (diz, kalça, omuz birlikte), tek kol uzatılmaz. Aynı durum iki kez gelirse payı toplanır (ilk zaman kalır).
        void Ornekle(string a, float ta, string b, float tb, float w, string alt = null, float altT = 0, float altW = 0, string a2 = null, float ta2 = 0, float m = 0, string b2 = null, float tb2 = 0, float mb = 0)
        {
            if (anim == null) return;
            // Yalnız bu çağrının açtığı durumlar kapatılır (2026-12-13, performans taraması B1): eskiden her karede tüm durumlar
            // (~60 klip) iki kez dolaşılıyordu, dört karakterde kare başı ~480 atama. Durumu yalnız bu işlev açar (Ac), her çağrı
            // sonunda açtığını kapatır; bu yüzden başta hepsi kapalıdır. İlk çağrıda (kurulumdan sonra) bir kez tam döngü.
            if (!ilkKapali) { for (int i = 0; i < durumlar.Length; i++) durumlar[i].enabled = false; ilkKapali = true; }
            AnimationState A, C = null, A2 = null, B = null, B2 = null;
            if (!durum.TryGetValue(a, out A)) { if (!durum.TryGetValue("idle", out A)) return; a2 = null; }
            if (a2 == null) m = 0; if (b2 == null) mb = 0;
            Ac(A, w * (1 - m), ta);
            if (a2 != null && m > .001f && durum.TryGetValue(a2, out A2)) Ac(A2, w * m, ta2);
            if (b != null && w < .999f)
            {
                if (durum.TryGetValue(b, out B)) Ac(B, (1 - w) * (1 - mb), tb);
                if (b2 != null && mb > .001f && durum.TryGetValue(b2, out B2)) Ac(B2, (1 - w) * mb, tb2);
            }
            if (alt != null && altW > .01f && altDurum.TryGetValue(alt, out C)) { C.enabled = true; C.weight = altW; C.time = Mathf.Clamp(altT, 0, C.length); }
            anim.Sample();
            A.enabled = false; if (A2 != null) A2.enabled = false; if (B != null) B.enabled = false; if (B2 != null) B2.enabled = false; if (C != null) C.enabled = false;
        }
        bool ilkKapali;
        void Ac(string ad, float w, float t) { AnimationState S; if (ad != null && durum.TryGetValue(ad, out S)) Ac(S, w, t); }
        static void Ac(AnimationState S, float w, float t)
        {
            if (w <= .0005f) return;
            if (S.enabled) { S.weight += w; return; }
            S.enabled = true; S.weight = w; S.time = Mathf.Clamp(t, 0, S.length);
        }

        // Padel vuruşu → klip. p_* klipleri padel için yazıldı (tool/karakter/karakter.py "PADEL KLİPLERİ", 2026-12-09).
        // 2026-12-10 (3. klip turu): chiquita, dejada, remate, bajada ve yüksek backhand padel klipleri; baş üstü vuruşların hepsinin
        // backhand'i p_alto_bh (bh_over sırtı fileye çevirip uzun yay çizdiği için padelde yanlış okunuyordu).
        // 2026-12-12 (tur-2 B1, yasin "raket topa değsin"): klip artık yalnız türden değil, topun TEMAS YÜKSEKLİĞİNDEN de seçilir ve iki
        // klip harmanlanır (KlipTemas.Sec, Core'daki tablo: tool/karakter/raket_temas.py ölçümü). Eskiden diz hizasındaki topa drive
        // klibi oynuyor, raket topun 0,6–1,0 m üstünden geçiyordu (core_test dinamik "raket–top": eski klip ort 1,04 m, p90 2,0 m).
        // duvar: top camdan döndükten sonra alınıyorsa gövde cama dönük başlar (cam çıkışı); yüksek top bajada.
        static void KlipSec(Vurus v, bool ters, bool duvar, float z, out string a, out string a2, out float m)
        {
            int ia, ib; KlipTemas.Sec(v, ters, duvar, z, out ia, out ib, out m);
            a = KlipTemas.T[ia].ad; a2 = ib != ia ? KlipTemas.T[ib].ad : null; if (a2 == null) m = 0;
        }
        static float Uzunluk(string k) { Klip c; return klipler != null && klipler.TryGetValue(k, out c) ? (c.last - c.first) / FPS : .7f; }
        static float TemasT(string k) { Klip c; if (klipler == null || !klipler.TryGetValue(k, out c) || c.poses < 2) return .3f; return (c.last - c.first) / FPS * c.hitK / (c.poses - 1f); }
        static bool Dongu(string k) { Klip c; return klipler != null && klipler.TryGetValue(k, out c) && c.loop; }
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
        float NisanAci(Sporcu s, float hx, float hy)
        {
            float yan = (hx - s.x) * sagIsaret, ileri = (hy - s.y) * sagIsaret; if (ileri < .5f) return 0;   // geriye nişan yok
            return Mathf.Clamp(Mathf.Atan2(yan, ileri) * Mathf.Rad2Deg * NISAN_K, -NISAN_AZAMI, NISAN_AZAMI);
        }


        // Vuruş anı (2026-12-11, girdi gecikmesi turu; yasin "kaydırmam birebir, anında"). Ölçüm (klip/Core okuması): top temas
        // karesinde raketten çıkıyor ve klip zaten temas pozundan (TemasT) başlıyor, ama (1) geçiş 0,11 sn smoothstep idi: ilk
        // karede temas pozunun payı %6, yarıya ~50 ms'de, tamamına 110 ms'de varıyordu; (2) geçiş benzetim dt'siyle (sdt) ilerliyordu,
        // vuruş duraklamasında (smaç 72 ms, sonra 90 ms .35 rampa) sdt = 0 olduğu için figür duraklama boyunca %94 eski pozda
        // donuyordu: top gitmiş, raket henüz gelmemiş. Birdie Match.GecisSure vuruştan vuruşa .06 sn kullanır. Şimdi vuruş klibine
        // geçiş VURUS_GECIS ve gerçek dt (gdt) ile: duraklama temas pozunu dondurur, geçişi değil. Erken kaydırma tamponda beklerken
        // (Mac.TamponVar) kaydırılan vuruşun klibi hazırlıktan hemen oynar, temasa kalan tahmini süreyle temas pozuna varır:
        // gövde parmağın anında yanıt verir, temas pozu ile top teması aynı ana düşer. Vuruşta gövde parmağın yönüne döner (nisan).
        const float VURUS_GECIS = .05f, TAMPON_GECIS = .08f, GECIS = .11f, NISAN_K = .5f, NISAN_AZAMI = 18f, NISAN_HIZ = 30f;
        float gecisSure = GECIS, nisan; bool gecisGercek;
        // Kök kaydırması (2026-12-12, tur-2 B1): klip yüksekliğe göre harmanlansa da raket kafasının yatay yeri gövdeye göre sabit
        // (KlipTemas yan/ileri); Core'un duruşu da DURUS_AZAMI ile sınırlı. Kalan fark, temasa yaklaşırken (KAYMA_ON oyun sn) gövde
        // topa doğru kaydırılarak kapatılır: yatayda en çok KlipTemas.KAYMA_AZAMI, baş üstünde yukarı en çok SICRA_AZAMI (sıçrama).
        // Takipte (sw 1 → 0) söner. Ayaklar kilitli kaldığı için kaydırma adımla taşınır (AyakKilit); figür kaymaz, adım atar.
        // Yalnız görünüm: Core konumu, erişim ve fizik değişmez. Pürüzsüz: hedef gerçek zamanla (KAYMA_HIZ) izlenir, kare başı tahsisat yok.
        const float KAYMA_ON = .3f, KAYMA_HIZ = 22f;
        Vector3 kayma; float sonSw;
        // Temas anı (tur 5a, Core/VurusHis.cs): raket uzaktaysa vuruşun ilk karesinde topa ışınlanmaz; Ani.GirisSn içinde (en çok
        // 50 ms, 3 kare) eldeki pozdan temas pozuna savrulur, ses ve halka raketin vardığı karede gelir. Yalnız Ani bu sporcununken.
        [System.NonSerialized] public TemasAni Ani;
        string girisAd; float girisT, girisNisan, girisDon, temasDon; Vector3 girisKayma;
        // Raket kafasının verilen temas noktasına şu anki (son çizilen kare) uzaklığı, m. Yedek figürde 0: giriş uygulanmaz.
        public float RaketUzakligi(Vector3 temas)
        {
            return raketKafa == null || transform.parent == null || !gameObject.activeInHierarchy ? 0 : (raketKafa.position - transform.parent.TransformPoint(temas)).magnitude;
        }
        public void Ciz(Mac mac, int i, float dt, float gdt = -1)
        {
            if (gdt < 0) gdt = dt;
            var s = mac.s[i]; Vector3 kok0 = Kit.W(s.x, s.y, 0);
            if (yedek != null) { transform.localPosition = kok0; yedek.Ciz(s, dt); yedek.transform.localPosition = Vector3.zero; return; }
            if (anim == null) { transform.localPosition = kok0; return; }
            float kalan = s.hazirT > 0 ? s.hazirT - mac.saat : -1;
            bool hazirlik = kalan > 0 && mac.alan == i && mac.faz == Faz.Ralli;
            bool tampon = s.insan && mac.TamponVar && s.sw <= 0 && mac.faz == Faz.Ralli;   // erken kaydırma vuruşu bekliyor
            // Gövde dönüşü vuruşta 0, hazırlıkta temasa kalan süreyle söner: vuruş klipleri fileye bakarak çizildi (temas pozu değişmez).
            float k = s.sw > 0 || tampon ? 0 : hazirlik ? Smooth((kalan - DON_TEMAS0) / (DON_TEMAS1 - DON_TEMAS0)) : 1;
            bool ustten = mac.alan == i && (s.hazir == Vurus.Bandeja || s.hazir == Vurus.Vibora || s.hazir == Vurus.Remate);
            AyakIsi(s, dt, k, ustten);
            // Sayı sevinci (2026-12-13, yasin: "gerçekçilik korunsun ama arcade eğlenceli de olsun"): sayıyı kendi vuruşuyla kazanan
            // sporcu (Core Mac.SonVuran, kazanan çiftte) sayı arasının başında bir kez "jump" oynar; gerçek padelde de kazanan vuruştan
            // sonra kısa sevinç olur. Rakibin hatasıyla gelen sayıda sevinen yok (vuran kaybeden çiftte). Yerinde klip olduğu için
            // yürürken oynamaz (ayak kaymasın); oyun mantığına dokunmaz, yalnız görünüm.
            if (!svArandi) ServisNokta();
            if (mac.sayiNo != sevincNo)
            {
                sevincNo = mac.sayiNo;
                sevincT = (mac.faz == Faz.Ara || mac.faz == Faz.Bitti) && mac.sonKazanan == s.taraf && !FilmModu && mac.SonVuran == i && durum.ContainsKey("jump") ? 0 : -1;
            }
            else if (FilmModu) sevincT = -1;
            else if (sevincT >= 0) { sevincT += dt; if (sevincT > SEVINC_SN || (mac.faz != Faz.Ara && mac.faz != Faz.Bitti)) sevincT = -1; }
            // Nişan: vuruşta (ve tamponda bekleyen vuruşun hazırlığında) gövde istenen hedefe doğru döner; açı kısılır ve sınırlanır
            // ki temas pozu topun yanından kopmasın. Takipte söner. Kendi çerçevede (+ sağ), donus ile aynı işaret.
            float nh = 0;
            if (s.sw > 0 && s.vurus != Vurus.Servis) nh = NisanAci(s, s.hedefX, s.hedefY) * Smooth(s.sw * 1.6f);
            else if (tampon) { var tp = mac.TamponPlani; nh = NisanAci(s, tp.tx, tp.ty); }
            bool vurusBasi = s.sw > sonSw + .05f;   // Core bu adımda vurdu (temas karesi; aşağıda poz, kaydırma ve nişan temasa oturur)
            bool ani = Ani != null && Ani.Kim == i && s.sw > 0, giris = ani && !Ani.Vardi; float girisU = ani ? Ani.Oran : 1;
            if (vurusBasi) { girisAd = simdi; girisT = simdiT; girisNisan = nisan; girisDon = temasDon; girisKayma = kayma; }
            if (giris) nisan = Mathf.Lerp(girisNisan, nh, girisU);
            else if (vurusBasi && s.vurus != Vurus.Servis || ani && Ani.TemasKare) nisan = nh;
            else if (gdt > 0) nisan += (nh - nisan) * (1 - Mathf.Exp(-gdt * NISAN_HIZ));
            yon.localRotation = Quaternion.Euler(0, yonTaban + donus + nisan, 0);
            // Hangi klip, hangi an? es: yükseklik harmanının eş klibi (aynı temas karesine göre oynar), esM payı.
            string ad, es = null; float t, esM = 0; bool altIzin = false, ayakAna = false;
            Vurus kv = Vurus.Yok; bool kTers = false, kDuvar = false; float cx = 0, cy = 0, cz = 0, kaymaW = 0;   // kök kaydırması için temas
            if (s.sw > 0)
            {   // temas anı sw = 1; Core sw'yi 3,2/sn ile düşürür: takip klibin temas karesinden ileri oynar
                KlipSec(s.vurus, s.ters, s.duvarCikisi, s.temasZ, out ad, out es, out esM); t = TemasS(ad) + (1 - s.sw) / 3.2f;
                if (ani)
                {   // girişte: aynı klipteyse eldeki andan, değilse temasın GirisSn gerisinden temas karesine; sonra temas karesinden akar
                    float tm = TemasS(ad);
                    t = giris ? (ad == girisAd ? Mathf.Lerp(Mathf.Min(girisT, tm), tm, girisU) : Mathf.Max(0, tm - Ani.GirisSn * (1 - girisU))) : Mathf.Max(tm, t - Ani.KlipGeri);
                }
                altIzin = s.vurus != Vurus.Servis;   // servisin bacakları servisin kendisi
                if (s.vurus != Vurus.Servis) { kv = s.vurus; kTers = s.ters; kDuvar = s.duvarCikisi; cx = s.temasX; cy = s.temasY; cz = s.temasZ; kaymaW = Smooth(s.sw * 1.6f); }
            }
            else if (tampon)
            {   // kaydırılan vuruşun hazırlığı: temasa kalan tahmini oyun süresi kadar temas pozunun gerisinden (plan yoksa tamponun kalanı)
                var tp = mac.TamponPlani; bool ters = (mac.top.x - s.x) * sagIsaret < -.05f; bool plan = mac.alan == i && mac.planYetisir;
                float pz = plan ? mac.planZ : mac.top.z;
                KlipSec(tp.tur, ters, mac.kural.duvarSonrasi, pz, out ad, out es, out esM);
                float kal = mac.TamponKalan > 0 ? mac.TamponKalan : Mathf.Max(0, (mac.TamponSure - mac.TamponYas) * mac.pencereK);
                t = Mathf.Max(0, TemasT(ad) - kal); altIzin = true;
                kv = tp.tur; kTers = ters; kDuvar = mac.kural.duvarSonrasi; cx = plan ? mac.planX : mac.top.x; cy = plan ? mac.planY : mac.top.y; cz = pz; kaymaW = Smooth(1 - kal / KAYMA_ON);
            }
            else
            {
                string hz = null, hz2 = null; float tt = 0, hm = 0; Vurus hv = Vurus.Drive; bool hters = false;
                if (hazirlik)
                {   // hazırlık: top gövdenin hangi yanında kalacak? (sağ el: top sağdaysa forehand); klip temas yüksekliğinden (planZ)
                    hters = (mac.planX - s.x) * sagIsaret < 0;
                    hv = s.hazir == Vurus.Bandeja ? Vurus.Bandeja : s.hazir == Vurus.Volea ? Vurus.Volea : Vurus.Drive;
                    KlipSec(hv, hters, mac.planDuvar, mac.planZ, out hz, out hz2, out hm); tt = TemasT(hz);
                }
                // Servis sekmesi (2026-12-12, Mac.ServisBirak): top bırakıldı, temasa ServisKalan oyun sn var. Servis klibi temas karesine
                // geri sayar; vuruşta sw = 1 aynı temas karesinden devam eder (klip atlamaz). Servisin bacakları klibin kendisi.
                if (mac.ServisDusuyor && i == mac.servisci)
                {
                    KlipSec(Vurus.Servis, false, false, Mac.SERVIS_VURUS_Z, out ad, out es, out esM);
                    t = Mathf.Max(0, TemasS(ad) - mac.ServisKalan);
                }
                else if (hz != null && kalan <= tt)
                {
                    ad = hz; es = hz2; esM = hm; t = tt - kalan; altIzin = true;
                    kv = hv; kTers = hters; kDuvar = mac.planDuvar; cx = mac.planX; cy = mac.planY; cz = mac.planZ; kaymaW = Smooth(1 - kalan / KAYMA_ON);
                }
                else if (sevincT >= 0 && vAn < SPLIT_V) { ad = "jump"; t = Mathf.Min(sevincT, Uzunluk("jump")); }
                // servis duruşu (yan dönük, top sol elde) yalnız dururken: yerine yürüyen servisçi eskiden bu donuk pozla kayıyordu
                else if (mac.faz == Faz.ServisBekle && i == mac.servisci && !yuru && durum.ContainsKey("p_servis")) { ad = "p_servis"; t = .12f * Uzunluk(ad); }
                // split yerinde sıçramadır: gövde SPLIT_V'den hızlı gidiyorsa adım atılır (eskiden 1,2 m/s'ye kadar split pozunda kayıyordu)
                else if (s.split > .05f && vAn < SPLIT_V) { ad = "split"; t = (1 - s.split) / 3.5f; }
                else if (yuru && ayakKlip != null) { ad = ayakKlip; t = faz * Uzunluk(ad); ayakAna = true; }
                else
                {   // bekleyiş: top bizim yarıya gelirken çiftin ayakları durmaz (padelin küçük ayar adımları); karşı çift ve sayı arası padel hazır duruşunda (dört sporcu birden tepinmesin)
                    ad = mac.faz == Faz.Ralli && mac.alan >= 0 && mac.s[mac.alan].taraf == s.taraf && durum.ContainsKey("p_ayar") ? "p_ayar" : durum.ContainsKey("p_hazir") ? "p_hazir" : "idle";
                    // ayar adımı 2,6 adım/sn (döngü 2 adım), hazır duruşun ağırlık salınımı 1,6 sn'de bir tur
                    float sure = ad == "p_ayar" ? .77f : ad == "p_hazir" ? 1.6f : Uzunluk("idle");
                    bosT = Mathf.Repeat(bosT + dt / sure, 1); t = bosT * Uzunluk(ad);
                }
            }
            if (!durum.ContainsKey(ad)) { ad = "idle"; ayakAna = false; es = null; }
            if (es != null && !durum.ContainsKey(es)) es = null;
            if (ad != simdi || es != simdiEs)
            {
                if (ad != simdi) { onceki = simdi; oncekiT = simdiT; oncekiEs = simdiEs; oncekiEsT = simdiEsT; oncekiEsM = simdiEsM; karisim = 0; }
                simdi = ad; simdiEs = es;
                gecisGercek = s.sw > 0 || tampon; gecisSure = s.sw > 0 ? VURUS_GECIS : tampon ? TAMPON_GECIS : GECIS;
            }
            simdiT = t; simdiEsM = esM; simdiEsT = es != null ? TemasT(es) + (t - TemasT(ad)) : 0;
            karisim = Mathf.Min(1, karisim + (gecisGercek ? gdt : dt) / gecisSure);
            // Temas karesi (2026-12-12, ekran turu r36 gerçek hızlı video, 60 kare/sn sabit adım): yeni vuruşun ilk karesinde raket kafası
            // topun Core temas yerinden oyuncuda ort 1,36 m, YZ'de 0,85 m uzaktaydı. Neden: VURUS_GECIS (50 ms) ve kök kaydırması
            // (KAYMA_HIZ) temas karesinde henüz %25-30'daydı; top raketten çıkıyor, raket 2-3 kare sonra geliyordu (top kendi kendine
            // kalkıyor gibi okunur). Vuruşun ilk karesinde poz ve kaydırma temasa oturur; takip klibi oradan akar.
            // 2026-12-28 (tur 5a): oyuncunun raketi uzaktayken bu, tek karelik bir ışınlanmaydı; o durumda geçiş girişin süresine yayılır.
            if (giris) { if (onceki != null && simdi != girisAd) karisim = girisU; }
            else if (vurusBasi || ani && Ani.TemasKare) karisim = 1;
            // ayak işinden ayak işine geçişte (chassé → kros, back → geri) sönen klip de aynı fazda yürür: bütün döngülerde faz 0 =
            // basış (karakter.py dongu), donuk eski poz ayağı sürüklemesin
            if (onceki != null && karisim < 1 && ayakEksen.ContainsKey(onceki)) oncekiT = faz * Uzunluk(onceki);
            float w = karisim * karisim * (3 - 2 * karisim);
            // Alt beden katmanı ağırlığı: koşarken hazırlık/vuruş klibinde bacaklar ayak işinden. Ayak işi klibi gösterilirken de
            // hedefi izler ki ayak işi → vuruş geçişinde bacaklar adımını kesmesin (Birdie Match.AltGecis karşılığı); üstel, pop yok.
            float hedefAlt = (altIzin || ayakAna) && yuru && ayakKlip != null ? Smooth((vAn - ALT_V0) / (ALT_V1 - ALT_V0)) : 0;
            if (ayakKlip != null) altKlip = ayakKlip;
            if (dt > 0) altW += (hedefAlt - altW) * (1 - Mathf.Exp(-dt * ALT_HIZ));
            if (altW < .01f && hedefAlt == 0) altW = 0;
            // Kök kaydırması: harmanlanan klibin raket noktası (gövde çerçevesi → yon dönüşü) ile temas noktası arasındaki fark.
            Vector3 hedefK = Vector3.zero;
            if (kaymaW > 0 && kv != Vurus.Yok)
            {
                float kz, ky, ki; KlipTemas.Nokta(kv, kTers, kDuvar, cz, out kz, out ky, out ki);
                // Temas dönüşü (tur 5a): gövde topun yanına döner ki raket topa yetişsin (geç vuruşta top yanda/arkadadır).
                Vector3 n = Quaternion.Inverse(yon.localRotation) * (Kit.W(cx, cy, 0) - kok0);
                DonIzle(VurusHis.TemasDonus(ky, ki, n.x, n.z) * kaymaW, giris, girisU, vurusBasi || ani && Ani.TemasKare, gdt);
                yon.localRotation = Quaternion.Euler(0, yonTaban + donus + nisan + temasDon, 0);
                Vector3 fark = Kit.W(cx, cy, cz) - (kok0 + yon.localRotation * new Vector3(ky, kz, ki));
                Vector3 yat = new Vector3(fark.x, 0, fark.z); float yl = yat.magnitude; if (yl > KlipTemas.KAYMA_AZAMI) yat *= KlipTemas.KAYMA_AZAMI / yl;
                float yuk = KlipTemas.SicrarMi(kv, cz) ? Mathf.Clamp(fark.y, 0, KlipTemas.SICRA_AZAMI) : 0;
                hedefK = (yat + new Vector3(0, yuk, 0)) * kaymaW;
            }
            else { DonIzle(0, false, 1, false, gdt); yon.localRotation = Quaternion.Euler(0, yonTaban + donus + nisan + temasDon, 0); }
            Vector3 svH = Vector3.zero; if (kv == Vurus.Yok && ServisKaymasi(mac, s, i, kok0, out svH)) { hedefK = svH; svKayma = true; }   // tur 5g
            else { if (kv != Vurus.Yok || kayma.sqrMagnitude < .0025f) svKayma = false; }
            if (giris) kayma = Vector3.Lerp(girisKayma, hedefK, girisU);
            else if ((vurusBasi || ani && Ani.TemasKare) && kv != Vurus.Yok) kayma = hedefK;
            else if (gdt > 0) kayma += svKayma ? Vector3.ClampMagnitude((hedefK - kayma) * (1 - Mathf.Exp(-gdt * SERVIS_KAYMA_HIZ)), SERVIS_KAYMA_V * gdt) : (hedefK - kayma) * (1 - Mathf.Exp(-gdt * KAYMA_HIZ));
            if (kayma.sqrMagnitude < 1e-8f && hedefK == Vector3.zero) kayma = Vector3.zero;
            transform.localPosition = kok0 + kayma;
            if (golge != null) golge.localPosition = new Vector3(0, .012f - kayma.y, 0);   // gölge yerde kalır (sıçramada gövde yükselir)
            Ornekle(simdi, simdiT, onceki, oncekiT, w, altKlip, altKlip != null ? faz * Uzunluk(altKlip) : 0, altW, simdiEs, simdiEsT, simdiEsM, oncekiEs, oncekiEsT, oncekiEsM);
            float bacakPay = ayakAna ? 1 : altW;   // bacakların ayak işinden gelen payı
            KalcaDon((donusAyak - donus) * bacakPay);
            AyakKilit(dt, bacakPay > .5f);
            // Tanı (ekran turu): yeni vuruşun ilk karesinde raket kafası ile topun Core vuruş anındaki yeri arasındaki uzaklık.
            if ((ani ? Ani.TemasKare : vurusBasi) && s.vurus != Vurus.Servis && raketKafa != null && transform.parent != null)
            {
                Vector3 fk = raketKafa.position - transform.parent.TransformPoint(Kit.W(s.temasX, s.temasY, s.temasZ));
                TemasKaydet(fk.magnitude, s.insan && !mac.ayar.insanBot);
                // Ayrıntı (2026-12-12, r37: kök kaydırması ve anlık poz sonrası hâlâ oyuncu 1,13 m / YZ 0,78 m): farkın gövde çerçevesinde
                // bileşenleri ve o karedeki klip, kaydırma, dönüş. Core ölçümü (dinamik) 0,09 m diyor; hangi katmanın ayırdığını gösterir.
                if (ayrN < AYR_N) { Vector3 l = yon.InverseTransformDirection(fk); var ci = System.Globalization.CultureInfo.InvariantCulture;
                    ayr[ayrN++] = s.vurus + " " + simdi + " yan " + l.x.ToString("0.00", ci) + " yuk " + l.y.ToString("0.00", ci) + " ileri " + l.z.ToString("0.00", ci)
                        + " kayma " + kayma.magnitude.ToString("0.00", ci) + " donus " + donus.ToString("0", ci) + " nisan " + nisan.ToString("0", ci) + " temasdon " + temasDon.ToString("0", ci)
                        + " temasZ " + s.temasZ.ToString("0.00", ci) + " govde_top " + Mathf.Sqrt((s.temasX - s.x) * (s.temasX - s.x) + (s.temasY - s.y) * (s.temasY - s.y)).ToString("0.00", ci)
                        + (s.insan && !mac.ayar.insanBot ? " oyuncu" : " yz"); }
            }
            BasTakip(mac, s, gdt >= 0 ? gdt : dt);
            sonSw = s.sw;
        }

        void DonIzle(float hedef, bool giris, float u, bool otur, float gdt)
        {
            if (giris) temasDon = Mathf.Lerp(girisDon, hedef, u);
            else if (otur) temasDon = hedef;
            else if (gdt > 0) { temasDon += (hedef - temasDon) * (1 - Mathf.Exp(-gdt * NISAN_HIZ * .5f)); if (hedef == 0 && Mathf.Abs(temasDon) < .05f) temasDon = 0; }
        }

        // Baş topu izler (2026-12-13, tenis SporcuView.BasTakip 2026-12-13'ün padel karşılığı; yasin: "hareketler ... tenis ve padele
        // uygun olmalı"). Klip baş kemiğini gövdeyle birlikte ileri bakar bırakıyordu; padelde top camdan döndüğünde oyuncu başını
        // çevirip izler. Ornekle her karede klibi yeniden örneklediği için ek dönüş birikmez. Fark klibin o anki baş yönünden ölçülür:
        // yatay ±BAS_YAW, dikey −BAS_ASAGI..+BAS_YUKARI, BAS_W ağırlık; top arkadaysa (|fark| > BAS_ARKA) ya da ölüyse bakış karşıdaki
        // oyuncuya döner. Üstel süzgeç (BAS_SUZ): titremez. Görünüm yalnız; Core değişmez.
        const float BAS_YAW = 55f, BAS_YUKARI = 45f, BAS_ASAGI = 30f, BAS_ARKA = 120f, BAS_W = .7f, BAS_SUZ = 10f;
        Transform basK; float basYaw, basPitch; Vector3 basEksen;
        void BasTakip(Mac mac, Sporcu s, float dt)
        {
            if (basK == null || transform.parent == null) return;
            Vector3 hedefK;
            if (mac.kural.canli || mac.faz == Faz.ServisBekle) hedefK = Kit.W(mac.top.x, mac.top.y, mac.top.z);
            else { var o = mac.s[(1 - s.taraf) * 2 + s.no]; hedefK = Kit.W(o.x, o.y, 1.6f); }
            Vector3 hedef = transform.parent.TransformPoint(hedefK);
            Vector3 up = yon.up, f = basK.rotation * basEksen, d = hedef - basK.position;
            Vector3 fy = Vector3.ProjectOnPlane(f, up), dy = Vector3.ProjectOnPlane(d, up);
            if (fy.sqrMagnitude < 1e-6f || dy.sqrMagnitude < 1e-6f) return;
            float yaw = Vector3.SignedAngle(fy, dy, up);
            float pitch = Mathf.Atan2(Vector3.Dot(d, up), dy.magnitude) * Mathf.Rad2Deg - Mathf.Atan2(Vector3.Dot(f, up), fy.magnitude) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > BAS_ARKA) { yaw = 0f; pitch = 0f; }
            yaw = Mathf.Clamp(yaw, -BAS_YAW, BAS_YAW); pitch = Mathf.Clamp(pitch, -BAS_ASAGI, BAS_YUKARI);
            float k = dt > 0f ? 1f - Mathf.Exp(-BAS_SUZ * dt) : 0f;
            basYaw += (yaw - basYaw) * k; basPitch += (pitch - basPitch) * k;
            Vector3 sag = Vector3.Cross(up, fy.normalized);
            basK.rotation = Quaternion.AngleAxis(basYaw * BAS_W, up) * Quaternion.AngleAxis(-basPitch * BAS_W, sag) * basK.rotation;
        }
        string simdiEs, oncekiEs; float simdiEsT, simdiEsM, oncekiEsT, oncekiEsM;

        // ---- Raket–top tanısı (2026-12-12, tur-2 B1; EkranTuru "temas_mesafe"): sabit dizi, kare başı tahsisat yok ----
        const int TEMAS_N = 2048;
        static readonly float[] temasOlc = new float[TEMAS_N]; static readonly bool[] temasOy = new bool[TEMAS_N]; static int temasN;
        static void TemasKaydet(float d, bool oyuncu) { if (temasN >= TEMAS_N) return; temasOlc[temasN] = d; temasOy[temasN] = oyuncu; temasN++; }
        public static void TemasSifirla() { temasN = 0; ayrN = 0; }
        const int AYR_N = 12; static readonly string[] ayr = new string[AYR_N]; static int ayrN;   // tanı: yalnız ilk vuruşlar (dize vuruş başına bir kez)
        public static string TemasAyrinti() { var sb = new System.Text.StringBuilder(); for (int j = 0; j < ayrN; j++) sb.AppendLine("temas_ayrinti " + ayr[j]); return sb.ToString(); }
        // "ort <m> p90 <m> n <k>"; oyuncu: null hepsi, true yalnız insan oyuncu, false yalnız YZ. Yalnız rapor anında (tahsisat serbest).
        public static string TemasTani(bool? oyuncu = null)
        {
            var l = new List<float>(); for (int j = 0; j < temasN; j++) if (oyuncu == null || temasOy[j] == oyuncu.Value) l.Add(temasOlc[j]);
            if (l.Count == 0) return "ort - p90 - n 0";
            l.Sort(); double top = 0; foreach (var v in l) top += v;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return "ort " + (top / l.Count).ToString("0.00", ci) + " p90 " + l[Mathf.Min(l.Count - 1, (int)(.9f * l.Count))].ToString("0.00", ci) + " n " + l.Count;
        }

        // =====================================================================================================================
        // Ayak işi (2026-12-10). yasin ilk TestFlight: "Hareketler zemine göre değil, kayıyor zeminde"; "zemin hissi çok kritik".
        // Ölçüm (tool/ayak_olc, Core bot maçı, eski seçim kuralı birebir kopya; yerdeki ayağın klibin taşıdığı yola göre kayması):
        // kalan nedenler BUYUT düzeltmesinden sonra şunlardı:
        //  1) Figür hep fileye bakıyordu, dört klip dört eksen: çapraz gidişte gidişin klip eksenine dik bileşeni olduğu gibi kayma
        //     (eksenler arası 45°'de hızın %70'i), faz da eksen bileşeni yerine TÜM hızla ilerliyordu.
        //  2) Geri ve yan klipler (back_*, p_geri_*, chasse_*) döngü başına ~0,75 m taşır: 4,8 m/s'de 6,5 döngü/sn (13 adım/sn);
        //     8 pozluk döngü 60 Hz'de karede bir poz atlıyor, ayak "pırpır" okunuyordu. Birdie'nin hız bandı klipleri FBX'te vardı
        //     (fwd, kros_*, geri_*) ama padel tarafı kullanmıyordu.
        //  3) Kök Core hızıyla giderken bacakları donuk klipler: hazırlık/vuruş (topa koşarken), split (1,2 m/s'ye kadar),
        //     yerine yürüyen servisçinin servis pozu, 0,45 m/s altındaki p_hazir.
        //  4) Hiçbir ayak kilidi yoktu: klip içi ayak kayması ve geçiş harmanlaması da zemine yansıyordu.
        // Çözüm (Birdie Match.AyakIsi + PlayerView.AyakKilit kalıbı, yalnız görünüm; kök, menzil, hız Core'da aynı):
        //  - Gövde gidişe döner (donus): öne |θ| ≤ DON_ON gidişe bakar (fwd/run), yan ve geri sektörde chassé/kros/geri ekseni
        //    gidişe hizalanır (saf yanda fileye bakan chassé, geride yan dönük geri_* sıçraması). Dönüş hızla açılır (DON_V0→V1),
        //    hazırlıkta temasa kalan süreyle söner; bacaklar (donusAyak) gidişte kalır, fark leğene verilir (KalcaDon).
        //  - Klip gövde çerçevesindeki gidişten ve hız bandından; faz klibin ÖLÇÜLMÜŞ eksenine düşen işaretli yolla, TUR_MAX tavanlı.
        //  - Eksen ve döngü boyu FBX'ten ölçülür (AyakOlc: yerdeki ayağın döngüdeki yer değiştirmesi, gövde çerçevesinde, ölçekli
        //    model): json adim × OLCEK × BUYUT çevirisine ve elle yazılmış eksenlere güvenmek gerekmez.
        //  - Basan ayak kilidi (AyakKilit), gerilince prosedürel adım.
        // Ölçülen (tool/ayak_olc, 12 maç, kilit öncesi): hareketli karede yerdeki ayağın ort. kayması 0,85 → 0,23 m/s, > 0,3 m/s
        // karelerin %52 → %21, ayak işinde 4,2 döngü/sn üstü %35 → %0, yerine yürüyen servisçinin donuk pozu %11 → %0. Kalan
        // (yavaş çaprazda dönüşsüz eksen, vuruş/takipte yavaş kök) kilidin eşikleri içinde: gerçek cihazda TaniKayma okunmalı.
        const float YURU_GIR = .45f, YURU_CIK = .25f, YURU_BEKLE = .12f, ISIN_V = 12f, SPLIT_V = .7f;
        // Hız bantları (m/s, ölçekli figürün döngü boylarıyla): fwd 1,17 m → run 1,91 m; chassé 0,74 m → kros 1,3–1,5 m. Eşikte
        // eski klip ~3,4 döngü/sn'de, yenisi ~2 döngü/sn'de; histerezis titremeyi keser.
        // 3. geçiş (2026-12-11, konsept oranı: bacak ~%30 uzun): döngüler ~1,27× uzadı (fwd ~1,50 m, run ~2,44 m, chassé ~0,97 m,
        // kros ~1,7–1,9 m; json adim). Eşikler hız olduğu için aynı bırakıldı; aynı hızda adım temposu ~%22 düşer (uzun bacak,
        // uzun adım). Cihazda TaniKayma ve tempo okunmadı: ayak kayarsa ya da koşu ağır görünürse önce bu eşiklere bakılır.
        const float KOSU_GIR = 3.0f, KOSU_CIK = 2.5f, KROS_GIR = 2.6f, KROS_CIK = 2.1f, GERI_GIR = .42f, GERI_CIK = .26f;
        const float TUR_MAX = 4.2f;   // döngü/sn: üstünde ayak pırpır okunur; aşan pay AyakKilit'e kalır
        const float DON_ON = 60, DON_PAY = 8, DON_ARKA = 35, DON_V0 = .9f, DON_V1 = 1.8f, DON_HIZ = 18, DON_AZAMI = 900, DON_TEMAS0 = .2f, DON_TEMAS1 = .45f, DON_KALCA = 60, TERS_V = 1.5f, AYAK_KALIS = .05f;
        const float ALT_V0 = .3f, ALT_V1 = .9f, ALT_HIZ = 14f;
        static readonly string[] AYAK_KLIP = { "run", "fwd", "chasse_r", "chasse_l", "kros_r", "kros_l", "geri_r", "geri_l", "back_r", "back_l", "p_geri_r", "p_geri_l", "p_cekil_r", "p_cekil_l" };
        // Klip → (gidiş x, döngü boyu m, gidiş z), gövde (yon) çerçevesinde: +x sağ, +z ileri. Model başına bir kez ölçülür.
        static readonly Dictionary<string, Vector3> ayakEksen = new Dictionary<string, Vector3>();
        static bool ayakOlculdu; static string ayakOlcTani = "";
        readonly Dictionary<string, AnimationState> altDurum = new Dictionary<string, AnimationState>();

        int sevincNo = -1; float sevincT = -1; const float SEVINC_SN = 1f;   // sayı arası 1,1 sn: sevinç biter, servise hazırlık başlar
        float qx = float.NaN, qy, svx, svy, vAn, yuruAltT, ayakSure, adayT, donus, donusAyak, altW; bool yuru, isin; int donSektor;
        string ayakKlip, adayAd, altKlip;

        static void KlipEkseni(string c, out float yan, out float ileri)
        {
            yan = ileri = 0;
            if (c == "chasse_r" || c == "kros_r" || c == "geri_r" || c == "p_cekil_r") yan = 1; else if (c == "chasse_l" || c == "kros_l" || c == "geri_l" || c == "p_cekil_l") yan = -1;
            else if (c == "fwd" || c == "run") ileri = 1; else ileri = -1;   // back_*, p_geri_*: düz geri (karakter.py eksen (0, −1))
        }
        static string Aile(string c) { return c == "run" ? "fwd" : c == "kros_r" || c == "geri_r" || c == "p_cekil_r" ? "chasse_r" : c == "kros_l" || c == "geri_l" || c == "p_cekil_l" ? "chasse_l" : c == "p_geri_r" ? "back_r" : c == "p_geri_l" ? "back_l" : c; }
        static string YonKlibi(float gy, float gi) { return Mathf.Abs(gy) > Mathf.Abs(gi) * 1.15f ? (gy > 0 ? "chasse_r" : "chasse_l") : gi > 0 ? "fwd" : (gy >= 0 ? "back_r" : "back_l"); }
        // Kendi çerçevedeki (yan, ileri) vektörün donus derece sağa dönük gövdenin çerçevesine dönüşü.
        static void GovdeCerceve(float yan, float ileri, float don, out float gy, out float gi)
        {
            float r = don * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r);
            gy = yan * c - ileri * sn; gi = yan * sn + ileri * c;
        }
        // Sektöre göre hedef dönüş (derece); th: kendi çerçevede gidiş açısı (0 file, +90 sağ, ±180 arka cam). Sektör hafızası histerezis.
        float DonusHedef(float th)
        {
            float a = Mathf.Abs(th); int sk = donSektor, yn = th > 0 ? 1 : -1;
            if (sk == 0) { if (a > DON_ON + DON_PAY) sk = yn; }
            else if (a < DON_ON - DON_PAY) sk = 0;
            else if (a < 180 - DON_ARKA) sk = yn;   // düz geri bandında son taraf kalır (±180'de sağ↔sol sıçraması yok)
            donSektor = sk;
            if (sk == 0) return th;
            float h = sk > 0 ? th - 90 : th + 90; if (h > 180) h -= 360; else if (h < -180) h += 360;
            return Mathf.Clamp(h, -90, 90);
        }

        // Hız gerçek yer değiştirmeden (Core'un vx/vy'si duvar sınırında sıfırlanmayabilir; görünen kök bu): faz kat edilen yolla.
        // Yön klibi ve dönüş 0,12 sn yumuşatılmış hızdan (yön titremesi), faz ve hız bandı anlık hızdan (Core ivmesi sınırlı, pürüzsüz).
        void AyakIsi(Sporcu s, float dt, float k, bool ustten)
        {
            isin = false;
            if (float.IsNaN(qx)) { qx = s.x; qy = s.y; }
            if (dt <= 0) return;
            float rx = (s.x - qx) / dt, ry = (s.y - qy) / dt; qx = s.x; qy = s.y;
            if (rx * rx + ry * ry > ISIN_V * ISIN_V)
            {   // servis dizilişi sporcuyu ışınlar: adım sayılmaz, kilitler bırakılır
                svx = svy = vAn = 0; yuru = false; ayakKlip = null; faz = 0; donus = donusAyak = 0; donSektor = 0; isin = true; return;
            }
            float a = 1 - Mathf.Exp(-dt / .12f); svx += (rx - svx) * a; svy += (ry - svy) * a;
            vAn = Mathf.Sqrt(rx * rx + ry * ry); float sp = Mathf.Sqrt(svx * svx + svy * svy);
            // yön değiştirirken hız sıfırdan geçer: yürüme YURU_CIK altında YURU_BEKLE sn kalınca biter (1–3 karelik boşta pozu yok)
            if (yuru && vAn <= YURU_CIK) yuruAltT += dt; else yuruAltT = 0;
            yuru = yuru ? yuruAltT < YURU_BEKLE : vAn > YURU_GIR;
            float yan = rx * sagIsaret, ileri = ry * sagIsaret, syan = svx * sagIsaret, sileri = svy * sagIsaret;
            float hedef = 0;
            if (yuru && sp > .05f) hedef = DonusHedef(Mathf.Atan2(syan, sileri) * Mathf.Rad2Deg) * Smooth((vAn - DON_V0) / (DON_V1 - DON_V0));
            else if (!yuru) donSektor = 0;
            float e = 1 - Mathf.Exp(-dt * DON_HIZ), dm = DON_AZAMI * dt;
            donus += Mathf.Clamp((hedef * k - donus) * e, -dm, dm);
            donusAyak += Mathf.Clamp((hedef - donusAyak) * e, -dm, dm);
            donusAyak = Mathf.Clamp(donusAyak, donus - DON_KALCA, donus + DON_KALCA);
            bool donuyor = Mathf.Abs(hedef - donusAyak) > 10;
            if (!yuru) { ayakKlip = null; faz = 0; ayakSure = 0; adayT = 0; return; }   // faz 0 = sağ (gidiş yönündeki) ayağın basışı: ilk adım temiz
            float gy, gi, sy, si; GovdeCerceve(yan, ileri, donusAyak, out gy, out gi); GovdeCerceve(syan, sileri, donusAyak, out sy, out si);
            Vector3 ek; float yol = ayakKlip != null && ayakEksen.TryGetValue(ayakKlip, out ek) ? gy * ek.x + gi * ek.z : vAn;
            string aday = YonKlibi(sy, si);
            // ters dönüş (fileden hemen geri çekilme): anlık hız şimdiki klibin eksenine karşıysa yön klibi beklemesiz, anlık hızdan
            bool ters = ayakKlip != null && yol < -.3f * vAn && vAn > TERS_V;
            if (ters) aday = YonKlibi(gy, gi);
            bool kosu = ayakKlip == "run", kros = ayakKlip == "kros_r" || ayakKlip == "kros_l", geri = ayakKlip == "geri_r" || ayakKlip == "geri_l" || ayakKlip == "p_cekil_r" || ayakKlip == "p_cekil_l";
            // geri çekilme: gövde yan dönmüş ve gidiş arka cama doğruysa yan klip geri_* (ayaklar çaprazlanmadan uzun yan sıçrama)
            bool geriYon = donSektor != 0 && sileri < -(geri ? GERI_CIK : GERI_GIR) * sp && vAn > DON_V0;
            if (aday == "chasse_r" || aday == "chasse_l")
            {
                // cama hızlı çekilme: baş üstü top (lob) gelmiyorsa raketi alçakta hazırlayan p_cekil_*, geliyorsa baş üstü hazırlıklı geri_*
                if (geriYon && !ustten && durum.ContainsKey("p_cekil_r")) aday = aday == "chasse_r" ? "p_cekil_r" : "p_cekil_l";
                else if (geriYon && durum.ContainsKey("geri_r")) aday = aday == "chasse_r" ? "geri_r" : "geri_l";
                else if (vAn > (kros ? KROS_CIK : KROS_GIR) && durum.ContainsKey("kros_r")) aday = aday == "chasse_r" ? "kros_r" : "kros_l";
            }
            else if (aday == "fwd") { if (vAn > (kosu ? KOSU_CIK : KOSU_GIR) || !durum.ContainsKey("fwd")) aday = "run"; }
            // yavaş geri adım: lob altına (bandeja/víbora/remate hazırlığı) baş üstü hazırlıklı back_*, cama raket alçakta p_geri_*
            else if (!ustten && durum.ContainsKey("p_geri_r")) aday = aday == "back_r" ? "p_geri_r" : "p_geri_l";
            if (!ayakEksen.ContainsKey(aday)) aday = "run";
            if (ayakKlip == null) ayakKlip = aday;
            // Aynı ailenin hız bandı değişimi beklemesiz (faz sürer); ters dönüşte ve gövde dönerken AYAK_KALIS sonra; kalan yön
            // değişimi aday 0,18 sn aynı kalınca (Birdie AnimOlc: 120 Hz'de eşik kekelemesi bununla kesildi).
            ayakSure += dt;
            if (aday != ayakKlip && (Aile(aday) == Aile(ayakKlip) || (ters || donuyor) && ayakSure >= AYAK_KALIS)) { ayakKlip = aday; adayT = 0; ayakSure = 0; }
            if (aday != ayakKlip) { adayT = (adayAd == aday ? adayT : 0) + dt; adayAd = aday; if (adayT > .18f) { ayakKlip = aday; adayT = 0; ayakSure = 0; } } else adayT = 0;
            if (ayakEksen.TryGetValue(ayakKlip, out ek)) { yol = gy * ek.x + gi * ek.z; faz = Mathf.Repeat(faz + Mathf.Clamp(yol / ek.y, -TUR_MAX, TUR_MAX) * dt, 1); }
        }

        // ---- Kemikler, alt beden katmanı, döngü ölçümü (Kur'un sonunda bir kez) ----
        Transform kalca, omurga1, omurga2; readonly Transform[] bacak = new Transform[6];   // [sol uyluk, baldır, ayak, sağ uyluk, baldır, ayak]
        readonly float[] bilek0 = new float[2], bacakBoy = new float[2]; bool ayakVar;
        string AyakKur()
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant(); if (n.Contains("__")) continue;
                if (n == "pelvis") kalca = t; else if (n == "spine_01") omurga1 = t; else if (n == "spine_02") omurga2 = t;
                else if (n == "thigh_l") bacak[0] = t; else if (n == "calf_l") bacak[1] = t; else if (n == "foot_l") bacak[2] = t;
                else if (n == "thigh_r") bacak[3] = t; else if (n == "calf_r") bacak[4] = t; else if (n == "foot_r") bacak[5] = t;
            }
            ayakVar = true; for (int j = 0; j < 6; j++) ayakVar &= bacak[j] != null;
            if (omurga1 != null && kalca != null && !omurga1.IsChildOf(kalca)) omurga1 = omurga2 = null;   // omurga leğenin altında değilse geri alınamaz
            AltKatmanKur();
            if (!ayakVar) { foreach (var c in AYAK_KLIP) EksenYedek(c); return "ayak kemikleri YOK (kilit kapalı)"; }
            Ornekle("idle", 0, null, 0, 1);
            for (int j = 0; j < 2; j++)
            {
                bilek0[j] = Mathf.Max(.02f, yon.InverseTransformPoint(bacak[j * 3 + 2].position).y);
                bacakBoy[j] = (bacak[j * 3 + 1].position - bacak[j * 3].position).magnitude + (bacak[j * 3 + 2].position - bacak[j * 3 + 1].position).magnitude;
            }
            AyakOlc();
            Ornekle("idle", 0, null, 0, 1);
            return ayakOlcTani + " · alt katman " + altDurum.Count;
        }

        // Alt beden katmanı (Birdie PlayerView.AltKatmanKur kalıbı): ayak işi klibinin "_alt" kopyası yalnız leğeni (özyinelemesiz)
        // ve uyluk zincirlerini sürer, katman 1'de; Legacy Animation katman 1'in ağırlığını yalnız onun sürdüğü kemiklerden düşer,
        // omurga/kollar/raket vuruş klibinde kalır. Kemikler bulunamazsa kurulmaz: eski davranış (bütün beden vuruş klibinden).
        void AltKatmanKur()
        {
            if (anim == null || kalca == null || bacak[0] == null || bacak[3] == null) return;
            foreach (var c in AYAK_KLIP)
            {
                AnimationState st; if (!durum.TryGetValue(c, out st) || st.clip == null) continue;
                string adA = c + "_alt"; anim.AddClip(st.clip, adA); var a = anim[adA]; if (a == null) continue;
                a.AddMixingTransform(kalca, false); a.AddMixingTransform(bacak[0], true); a.AddMixingTransform(bacak[3], true);
                a.layer = 1; a.enabled = false; a.wrapMode = WrapMode.ClampForever; altDurum[c] = a;
            }
            if (altDurum.Count == 0) return;
            var l = new List<AnimationState>(); foreach (AnimationState st in anim) { l.Add(st); st.enabled = false; }   // yeni durumlar da her örneklemede kapatılsın
            durumlar = l.ToArray();
        }

        // Döngü ölçümü (unity_fbx.py adim hesabının Unity'deki karşılığı, ama gidiş YÖNÜYLE ve ekrandaki ölçekli modelde):
        // döngü N parçada örneklenir; ardışık iki örnekte de yerde olan ayağın (bileği döngünün en alçağının ZEMIN_PAY içinde)
        // gövde çerçevesindeki yer değiştirmesi toplanır (yerinde döngüde basan ayak geriye gider, kök o kadar ileri). Uçuş evresi:
        // toplam basılı örnek oranına bölünür. Klip ölçülemezse karakter.py ekseni + json adim × OLCEK × BUYUT.
        const int OLC_N = 24; const float ZEMIN_PAY = .014f;
        void AyakOlc()
        {
            if (ayakOlculdu) return;
            ayakOlculdu = true; var pl = new Vector3[OLC_N + 1]; var pr = new Vector3[OLC_N + 1]; int olcu = 0; string tani = "";
            foreach (var c in AYAK_KLIP)
            {
                if (!durum.ContainsKey(c)) continue;
                float L = Uzunluk(c), min = 1e9f;
                for (int j = 0; j <= OLC_N; j++)
                {
                    Ornekle(c, L * j / OLC_N, null, 0, 1);
                    pl[j] = yon.InverseTransformPoint(bacak[2].position); pr[j] = yon.InverseTransformPoint(bacak[5].position);
                    min = Mathf.Min(min, Mathf.Min(pl[j].y, pr[j].y));
                }
                float zt = min + ZEMIN_PAY; Vector3 top = Vector3.zero; int bas = 0;
                for (int j = 0; j < OLC_N; j++)
                {
                    Vector3 d = Vector3.zero; int n = 0;
                    if (pl[j].y < zt && pl[j + 1].y < zt) { d += pl[j] - pl[j + 1]; n++; }
                    if (pr[j].y < zt && pr[j + 1].y < zt) { d += pr[j] - pr[j + 1]; n++; }
                    if (n > 0) { top += d / n; bas++; }
                }
                if (bas > 0) top *= OLC_N / (float)bas;
                top.y = 0; float boy = top.magnitude;
                if (boy > .1f) { ayakEksen[c] = new Vector3(top.x / boy, boy, top.z / boy); olcu++; if (c == "run" || c == "chasse_r" || c == "p_geri_r") tani += " " + c + " " + boy.ToString("0.00") + "m"; }
                else EksenYedek(c);
            }
            foreach (var c in AYAK_KLIP) if (!ayakEksen.ContainsKey(c)) EksenYedek(c);
            ayakOlcTani = "ayak işi ölçülen " + olcu + "/" + AYAK_KLIP.Length + tani;
        }
        void EksenYedek(string c)
        {
            if (!durum.ContainsKey(c)) return;
            Klip m; float yan, ileri; KlipEkseni(c, out yan, out ileri);
            float boy = klipler != null && klipler.TryGetValue(c, out m) && m.adim > 0 ? m.adim * OLCEK * BUYUT : 1.3f;
            ayakEksen[c] = new Vector3(yan, boy, ileri);
        }

        // Kalça–omuz ayrışması (Birdie KalcaDonus): hazırlıkta koşarken gövde fileye döner (donus), bacaklar gidişte kalır
        // (donusAyak; ayak işi klibi o çerçevede seçildi). Fark leğene verilir, omurganın ilk iki kemiğinde geri alınır: göğüs,
        // kollar ve raket vuruş klibinin pozunda, bacaklar gidiş yönünde. d zaten bacak payıyla çarpılmış gelir.
        void KalcaDon(float d)
        {
            if (kalca == null || omurga1 == null || Mathf.Abs(d) < .05f) return;
            Vector3 up = yon.up; kalca.rotation = Quaternion.AngleAxis(d, up) * kalca.rotation;
            if (omurga2 != null && omurga2.IsChildOf(omurga1)) { var q = Quaternion.AngleAxis(-d * .5f, up); omurga1.rotation = q * omurga1.rotation; omurga2.rotation = q * omurga2.rotation; }
            else omurga1.rotation = Quaternion.AngleAxis(-d, up) * omurga1.rotation;
        }

        // ---- Ayak kilidi (Birdie PlayerView.AyakKilit kalıbı, 2026-12-10) ----
        // Faz doğru eksende ilerlese de (1) TUR_MAX'ı aşan hızda, (2) dönüş sürerken eksen gidişe tam oturmadan, (3) klip
        // geçişlerinde harmanlama, (4) klip içi küçük ayak kayması ve (5) yerinde kliplerde (p_hazir, p_ayar, split) kök
        // giderken ayak yine kayar. Ayak yere değdiği karede dünya konumu kilitlenir, yerde kaldıkça iki kemik IK (uyluk–baldır)
        // bileği orada tutar; bileğin dünya dönüşü klipten (taban açısı). Bırakış:
        //  - klip ayağı kaldırınca (adım): fark KILIT_BIRAK hızıyla söner, ayak havada yetişir (pop yok);
        //  - kilit gerilince (fark esik'i aşar ya da bacak boyunun ERIM katına uzanır: diz kilitlenmesin): klip ayağı yerde
        //    tutuyorsa prosedürel ADIM: fark ADIM_SURE'de smoothstep ile kapanır, bilek ADIM_YUK yükselip iner. Aynı anda tek
        //    ayak adım atar (iki ayak birlikte zıplamasın), bacak boyu aşılmadıkça ikinci ayak bekler.
        // esik: bacaklar ayak işindeyse KILIT_MAX (klibin kendi adımı taşır), yerinde klipte ADIM_ESIK (küçük, sık adım: padelin
        // ayar adımları). Ölçüler Birdie'nin 1,75 ölçeğindeki değerlerin BUYUT katı. Yerde sayılma: bilek, boşta pozundaki
        // yüksekliğinin KILIT_Y kadar üstüne kadar (sıçrama, split havası kendiliğinden kapalı). Kemik yoksa hiçbir şey yapılmaz.
        const float KILIT_Y = .033f, KILIT_MAX = .36f, ADIM_ESIK = .17f, ISIN = .6f, KILIT_BIRAK = 18f, ADIM_SURE = .16f, ADIM_YUK = .06f, ERIM = .985f;
        readonly Vector3[] kilitP = new Vector3[2], kilitO = new Vector3[2], adimO = new Vector3[2], hamOnce = new Vector3[2], sonOnce = new Vector3[2];
        readonly bool[] kilitli = new bool[2], yerOnce = new bool[2]; readonly float[] adimU = { -1, -1 };
        // Tanı (ekran turu / log; oyunda okuyan yok): yerdeki ayağın dünya kayması, kilitten önce (klip + kök) ve sonra, cm/sn
        // ortalaması (yerde geçen süreye göre) ve prosedürel adım sayısı. TaniSifirla ile ölçüm penceresi başlar.
        double taniYerSure, taniHamYol, taniSonYol; public int TaniAdim;
        public float TaniHamKayma { get { return taniYerSure > 0 ? (float)(100 * taniHamYol / taniYerSure) : 0; } }
        public float TaniKayma { get { return taniYerSure > 0 ? (float)(100 * taniSonYol / taniYerSure) : 0; } }
        public int TaniKilit { get { return (kilitli[0] ? 1 : 0) + (kilitli[1] ? 2 : 0); } }
        public string TaniAyakKlip { get { return ayakKlip ?? simdi; } }
        public float TaniDonus { get { return donus; } }
        public void TaniSifirla() { taniYerSure = taniHamYol = taniSonYol = 0; TaniAdim = 0; }

        void AyakKilit(float dt, bool ayakIsi)
        {
            if (!ayakVar) return;
            float zemin = transform.position.y - kayma.y, esik = ayakIsi ? KILIT_MAX : ADIM_ESIK;   // sıçramada (kayma.y) zemin yerinde
            for (int j = 0; j < 2; j++)
            {
                Transform th = bacak[j * 3], kn = bacak[j * 3 + 1], ft = bacak[j * 3 + 2];
                Vector3 A = ft.position; float h = A.y - zemin; bool yerde = h < bilek0[j] + KILIT_Y;
                if (isin) { kilitli[j] = false; kilitO[j] = Vector3.zero; adimU[j] = -1; yerOnce[j] = false; }
                Vector3 O = Vector3.zero; bool adimda = adimU[j] >= 0;
                if (adimda)
                {
                    adimU[j] += dt / ADIM_SURE;
                    if (adimU[j] >= 1) { adimU[j] = -1; kilitO[j] = Vector3.zero; adimda = false; }
                    else
                    {
                        float u = adimU[j]; O = adimO[j] * (1 - u * u * (3 - 2 * u));
                        O.y = Mathf.Max(0, ADIM_YUK * Mathf.Sin(Mathf.PI * u) - (h - bilek0[j]));   // klip zaten kaldırıyorsa üstüne binmez
                    }
                }
                if (!adimda)
                {
                    if (yerde && !kilitli[j]) { kilitli[j] = true; kilitP[j] = A + kilitO[j]; }   // bırakılış sönmeden yeniden bastı: kaldığı yerden
                    if (kilitli[j])
                    {
                        O = new Vector3(kilitP[j].x - A.x, 0, kilitP[j].z - A.z); float om = O.magnitude;
                        float uz = (A + O - th.position).magnitude;
                        if (!yerde) { kilitli[j] = false; kilitO[j] = om > ISIN ? Vector3.zero : O; O = kilitO[j]; }
                        else if (om > ISIN) { kilitli[j] = false; kilitO[j] = Vector3.zero; O = Vector3.zero; }   // gövde ışınlandı: ayak hemen yerine
                        else if (uz > bacakBoy[j] * ERIM || (om > esik && adimU[1 - j] < 0))
                        { kilitli[j] = false; kilitO[j] = Vector3.zero; adimU[j] = 0; adimO[j] = O; TaniAdim++; }   // prosedürel adım bu karede başlar (O bu kare aynen)
                        else kilitO[j] = O;
                    }
                    else { kilitO[j] *= Mathf.Exp(-dt * KILIT_BIRAK); if (kilitO[j].sqrMagnitude < 1e-6f) kilitO[j] = Vector3.zero; O = kilitO[j]; }
                }
                if (O.sqrMagnitude > 1e-8f)
                {
                    var rot = ft.rotation; Vector3 kutup = kn.position - (th.position + A) * .5f;
                    IK(th, kn, ft, A + O, kutup.sqrMagnitude > 1e-6f ? kutup : yon.forward);
                    ft.rotation = rot;
                }
                // tanı: yerdeki ayağın kareler arası yatay hızı (prosedürel adımın kendisi kayma sayılmaz: ayak havada)
                Vector3 son = ft.position; bool yer = yerde && adimU[j] < 0;
                if (dt > 0 && yer && yerOnce[j])
                {
                    float ham = new Vector2(A.x - hamOnce[j].x, A.z - hamOnce[j].z).magnitude / dt, sk = new Vector2(son.x - sonOnce[j].x, son.z - sonOnce[j].z).magnitude / dt;
                    if (ham < 20) { taniYerSure += dt; taniHamYol += ham * dt; taniSonYol += sk * dt; }
                }
                hamOnce[j] = A; sonOnce[j] = son; yerOnce[j] = yer;
            }
        }

        // İki kemikli IK (Birdie PlayerView.IK): a (kalça) → b (diz) → c (bilek) zinciri c hedefe, b kutup yönüne bükülür; erim
        // bacak boyunun hemen altında kırpılır (bacak aşırı gerilmez; daha uzağı AyakKilit adımla çözer).
        static void IK(Transform a, Transform b, Transform c, Vector3 hedef, Vector3 kutup)
        {
            float la = (b.position - a.position).magnitude, lb = (c.position - b.position).magnitude; Vector3 d = hedef - a.position;
            if (la < 1e-4f || lb < 1e-4f || d.sqrMagnitude < 1e-8f) return;
            float L = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 1e-3f, (la + lb) * ERIM); Vector3 u = d.normalized;
            float ca = Mathf.Clamp((la * la + L * L - lb * lb) / (2 * la * L), -1, 1);
            Vector3 p = Vector3.ProjectOnPlane(kutup, u); if (p.sqrMagnitude < 1e-6f) p = Vector3.ProjectOnPlane(Vector3.up, u); p.Normalize();
            Vector3 diz = a.position + u * (la * ca) + p * (la * Mathf.Sqrt(1 - ca * ca));
            a.rotation = Quaternion.FromToRotation(b.position - a.position, diz - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + u * L - b.position) * b.rotation;
        }
    }
}
