// Sporcu görünümü: gerçek karakter (yasin 2026-12-08: "kutularla değil, free karakterlerle ilerleyelim").
// Model Birdie'nin "oyuncak" figürü (kendi üretimimiz; taban ağ MakeHuman CC0, 37 klip tool/karakter ile bizim): Resources/karakter.
// Klipler: Birdie'nin 37 badminton klibi + 9 padel klibi (p_*, 2026-12-09: bandeja, víbora, vole, servis, lob, cam çıkışı).
// Ayak işi: koşu, chassé, split Birdie'nin; padel hazır duruşu (p_hazir), ayar adımları (p_ayar) ve cama çekilme (p_geri_*) kendi kliplerimiz.
//  - Raket: FBX'teki badminton raketi gizlenir; aynı tutuş ekseninde padel raketi (dolu kafa, kısa sap) ilkel şekillerle kurulur.
//  - Klip zamanı Core'dan: vuruş öncesi hazirT (maç saati) temas karesine geri sayar, vuruş sonrası sw (1 → 0) takibi oynatır.
//  - Klipler elle örneklenir (Animation.Sample; Birdie kalıbı): durum makinesi yok, iki klip arası kısa karışım var.
//  - FBX yüklenemezse SporcuYedek (ilkel figür) çizilir; oyun durmaz.
using System.Collections.Generic;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class SporcuView : MonoBehaviour
    {
        const float OLCEK = 1.75f;                 // model birimi → metre (Birdie ile aynı; figür ~1,65 m)
        const float BUYUT = 1.3f;                  // okunurluk: ilk gerçek karede (r5) 20 m'lik kortta figür telefonda ~30 px kaldı; top gibi figür de büyük çizilir (fizik ve erişim Core'da, değişmez)
        const float FPS = 30f;
        [System.Serializable] class Klip { public string name; public int first, last; public bool loop; public int poses; public int hitK; public float adim; }
        [System.Serializable] class Meta { public Klip[] clips; }
        static Dictionary<string, Klip> klipler;

        SporcuYedek yedek; Transform yon, model; Animation anim;
        readonly Dictionary<string, AnimationState> durum = new Dictionary<string, AnimationState>(); AnimationState[] durumlar;
        string simdi = "idle", onceki; float simdiT, oncekiT, karisim = 1, faz, bosT; int sagIsaret;
        public string Tani = "";

        static readonly string[] SAC = { "kisa", "atkuyrugu", "yan", "topuz" };
        static readonly string[] SAC_RENK = { "#2b1d14", "#5a3a1e", "#1a1a1e", "#8a5a2b" };

        public static SporcuView Build(Transform parent, Sporcu s, Color renk)
        {
            var g = new GameObject("sporcu" + s.taraf + s.no); g.transform.SetParent(parent, false); var v = g.AddComponent<SporcuView>();
            v.sagIsaret = s.taraf == 0 ? 1 : -1;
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
            v.Kur(s, renk);
            var golge = Kit.Prim(PrimitiveType.Quad, "golge", g.transform, new Vector3(0, .012f, 0), Vector3.one * 1.4f, Kit.Clear(new Color(0, 0, 0, .35f), Kit.RadialTex())).transform;
            golge.localRotation = Quaternion.Euler(90, 0, 0);
            return v;
        }

        static string Etiket(string ad) { int i = ad.LastIndexOf("__"); if (i < 0) return null; string e = ad.Substring(i + 2); int n = e.IndexOf('.'); return n >= 0 ? e.Substring(0, n) : e; }

        void Kur(Sporcu s, Color renk)
        {
            int kim = s.taraf * 2 + s.no; string sac = SAC[kim % SAC.Length];
            var atlas = Resources.Load<Texture2D>("karakter/oyuncak_govde"); var sacTx = Resources.Load<Texture2D>("karakter/oyuncak_sac");
            if (atlas != null) atlas.filterMode = FilterMode.Point;   // 8x8 düz renk hücresi: komşu hücreye sızmasın
            if (sacTx != null) sacTx.wrapMode = TextureWrapMode.Repeat;
            var govdeM = Kit.Lit(Color.white, .15f); if (atlas != null) govdeM.mainTexture = atlas;
            var formaM = Kit.Lit(renk, .15f); var bantM = Kit.Lit(Kit.Hex("#d7f23c"), .2f);
            var sacM = Kit.Lit(Kit.Hex(SAC_RENK[kim % SAC_RENK.Length]), .2f); if (sacTx != null) sacM.mainTexture = sacTx;
            Renderer kafaR = null, sapR = null; int acik = 0; bool sacBulundu = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string ad = r.gameObject.name, e = Etiket(ad); bool goster = true;
                if (e == "govde") r.sharedMaterial = govdeM;
                else if (e == "forma") r.sharedMaterial = formaM;
                else if (e == "bant" || e == "bilek") r.sharedMaterial = bantM;
                else if (e == "sac") { goster = ad.StartsWith("sac_" + sac + "__"); if (goster) { r.sharedMaterial = sacM; sacBulundu = true; } }
                else if (e == "ayakkabi") goster = ad.StartsWith("ayk_klasik__");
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
            RaketKur(pivot != null ? pivot : el, kafaR, sapR);
            Tani = "oyuncak · klip " + (durumlar != null ? durumlar.Length : 0) + " · açık parça " + acik + " · saç " + (sacBulundu ? sac : "YOK") + " · raket " + (kafaR != null && sapR != null ? "eksen ölçüldü" : "varsayılan eksen") + (bas == null || sol == null || sag == null ? " · ÖN YÖNÜ ÖLÇÜLEMEDİ" : "");
        }

        // Padel raketi: 45,5 cm, kafa 26 cm, kalınlık 3,8 cm (FIP sınırları), dolu ve delikli yüz. Eksen FBX'teki badminton
        // raketinden ölçülür (sap merkezi → kafa merkezi), yüz normali kafa ağının en ince ekseni; böylece klip pozlarındaki
        // tutuş ve yüz açısı korunur. Okunurluk için 1,15 kat çizilir.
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
            // r5: koyu raket mavi kortta kayboluyordu; açık çerçeve + mercan yüz, koyu sap
            var govde = Kit.Lit(Kit.Hex("#f2f4f7"), .45f); var yuz = Kit.Lit(Kit.Hex("#e4572e"), .35f); var sapM = Kit.Lit(Kit.Hex("#1c2230"), .1f);
            var sap = Kit.Prim(PrimitiveType.Cylinder, "sap", kok, new Vector3(0, 0, .10f * K), new Vector3(.034f, .10f, .034f) * K, sapM, true); sap.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Kit.Prim(PrimitiveType.Cylinder, "kafa", kok, new Vector3(0, 0, .325f * K), new Vector3(.26f * K, .019f * K, .27f * K), govde, true);
            Kit.Prim(PrimitiveType.Cylinder, "yuz", kok, new Vector3(0, 0, .325f * K), new Vector3(.215f * K, .0205f * K, .225f * K), yuz);
            Kit.Prim(PrimitiveType.Cube, "kopru", kok, new Vector3(0, 0, .2f * K), new Vector3(.07f, .03f, .06f) * K, govde, true);
            kok.SetParent(tut, true);
        }

        void Ornekle(string a, float ta, string b, float tb, float w)
        {
            if (anim == null) return;
            for (int i = 0; i < durumlar.Length; i++) durumlar[i].enabled = false;
            AnimationState A, B;
            if (!durum.TryGetValue(a, out A)) { if (!durum.TryGetValue("idle", out A)) return; }
            A.enabled = true; A.weight = w; A.time = Mathf.Clamp(ta, 0, A.length);
            if (b != null && w < .999f && durum.TryGetValue(b, out B) && B != A) { B.enabled = true; B.weight = 1 - w; B.time = Mathf.Clamp(tb, 0, B.length); }
            anim.Sample();
            for (int i = 0; i < durumlar.Length; i++) durumlar[i].enabled = false;
        }

        // Padel vuruşu → klip. p_* klipleri padel için yazıldı (tool/karakter/karakter.py "PADEL KLİPLERİ", 2026-12-09); kalanlar
        // hâlâ Birdie'nin badminton klibi (ters el baş üstü, sert smaç, alçak savunma, file önü bırakma): sıradaki klip turunun işi.
        // duvar: top camdan döndükten sonra alınıyorsa gövde cama dönük başlar (cam çıkışı).
        static string VurusKlibi(Vurus v, bool ters, bool duvar)
        {
            switch (v)
            {
                case Vurus.Servis: return "p_servis";
                case Vurus.Drive: case Vurus.Sert: return duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "bh_drive" : "drive";
                case Vurus.Globo: return duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "p_globo_bh" : "p_globo";
                case Vurus.Chiquita: return ters ? "bh_low" : "low";
                case Vurus.Volea: case Vurus.Blok: return ters ? "p_volea_bh" : "p_volea";
                case Vurus.Dejada: return ters ? "bh_net" : "net";
                case Vurus.Bandeja: return ters ? "bh_over" : "p_bandeja";
                case Vurus.Vibora: return ters ? "bh_over" : "p_vibora";
                case Vurus.Remate: return ters ? "bh_over" : "smash";
                case Vurus.Bajada: return ters ? "bh_kill" : "kill";
            }
            return ters ? "bh_drive" : "drive";
        }
        static float Uzunluk(string k) { Klip c; return klipler != null && klipler.TryGetValue(k, out c) ? (c.last - c.first) / FPS : .7f; }
        static float TemasT(string k) { Klip c; if (klipler == null || !klipler.TryGetValue(k, out c) || c.poses < 2) return .3f; return (c.last - c.first) / FPS * c.hitK / (c.poses - 1f); }
        static bool Dongu(string k) { Klip c; return klipler != null && klipler.TryGetValue(k, out c) && c.loop; }

        public void Ciz(Mac mac, int i, float dt)
        {
            var s = mac.s[i]; transform.localPosition = Kit.W(s.x, s.y, 0);
            if (yedek != null) { yedek.Ciz(s, dt); yedek.transform.localPosition = Vector3.zero; return; }
            if (anim == null) return;
            // Hangi klip, hangi an?
            string ad; float t; float hiz = Mathf.Sqrt(s.vx * s.vx + s.vy * s.vy);
            float kalan = s.hazirT > 0 ? s.hazirT - mac.saat : -1;
            if (s.sw > 0)
            {   // temas anı sw = 1; Core sw'yi 3,2/sn ile düşürür: takip klibin temas karesinden ileri oynar
                ad = VurusKlibi(s.vurus, s.ters, s.duvarCikisi); t = TemasT(ad) + (1 - s.sw) / 3.2f;
            }
            else
            {
                string hz = null; float tt = 0;
                if (kalan > 0 && mac.alan == i && mac.faz == Faz.Ralli)
                {   // hazırlık: top gövdenin hangi yanında kalacak? (sağ el: top sağdaysa forehand)
                    bool ters = (mac.planX - s.x) * sagIsaret < 0;
                    hz = VurusKlibi(s.hazir == Vurus.Bandeja ? Vurus.Bandeja : s.hazir == Vurus.Volea ? Vurus.Volea : Vurus.Drive, ters, mac.planDuvar); tt = TemasT(hz);
                }
                if (hz != null && kalan <= tt) { ad = hz; t = tt - kalan; }
                else if (mac.faz == Faz.ServisBekle && i == mac.servisci && durum.ContainsKey("p_servis")) { ad = "p_servis"; t = .12f * Uzunluk(ad); }   // servis duruşu: yan dönük, top sol elde
                else if (s.split > .05f && hiz < 1.2f) { ad = "split"; t = (1 - s.split) / 3.5f; }
                else if (hiz > .45f)
                {   // ayak işi: bakış yönüne göre ileri koşu, yan adım (chassé) ya da geri adım; faz kat edilen yolla ilerler (ayak kaymasın)
                    float yx = s.vx * sagIsaret, yy = s.vy * sagIsaret;
                    // geri çekilme: lob altına (bandeja hazırlığı) baş üstü hazırlıklı back_*, cama giderken raketi alçakta hazırlayan p_geri_*
                    bool ustten = mac.alan == i && (s.hazir == Vurus.Bandeja || s.hazir == Vurus.Vibora || s.hazir == Vurus.Remate);
                    string geri = !ustten && durum.ContainsKey("p_geri_r") ? "p_geri_" : "back_";
                    ad = Mathf.Abs(yx) > Mathf.Abs(yy) * 1.2f ? (yx > 0 ? "chasse_r" : "chasse_l") : yy > 0 ? "run" : geri + (yx > 0 ? "r" : "l");
                    // adım boyu figürle birlikte büyür (BUYUT): 2026-12-09'a kadar yalnız OLCEK çarpılıyordu, evre 1,3 kat hızlı dönüp ayak yerde geriye kayıyordu
                    Klip c; float adim = klipler.TryGetValue(ad, out c) && c.adim > 0 ? c.adim * OLCEK * BUYUT : 1.3f;
                    faz = Mathf.Repeat(faz + hiz * dt / adim, 1); t = faz * Uzunluk(ad);
                }
                else
                {   // bekleyiş: top bizim yarıya gelirken çiftin ayakları durmaz (padelin küçük ayar adımları); karşı çift ve sayı arası padel hazır duruşunda (dört sporcu birden tepinmesin)
                    ad = mac.faz == Faz.Ralli && mac.alan >= 0 && mac.s[mac.alan].taraf == s.taraf && durum.ContainsKey("p_ayar") ? "p_ayar" : durum.ContainsKey("p_hazir") ? "p_hazir" : "idle";
                    // ayar adımı 2,6 adım/sn (döngü 2 adım), hazır duruşun ağırlık salınımı 1,6 sn'de bir tur
                    float sure = ad == "p_ayar" ? .77f : ad == "p_hazir" ? 1.6f : Uzunluk("idle");
                    bosT = Mathf.Repeat(bosT + dt / sure, 1); t = bosT * Uzunluk(ad);
                }
            }
            if (!durum.ContainsKey(ad)) ad = "idle";
            if (ad != simdi) { onceki = simdi; oncekiT = simdiT; simdi = ad; karisim = 0; }
            simdiT = t; karisim = Mathf.Min(1, karisim + dt / .11f);
            float w = karisim * karisim * (3 - 2 * karisim);
            Ornekle(simdi, simdiT, onceki, oncekiT, w);
        }
    }
}
