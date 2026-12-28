// His yönetmeni (2026-12-10, yasin TestFlight 1: "Vuruş hissi çok önemli; kesme, backhand, drop, slice, smash vuruşları ayırt
// edebilmeliyiz", "Arcade olabilmeli", "Zemin ve top hissi çok kritik"). Her temas üç kanalda birden: ses (Sfx) + titreşim
// (Titresim) + görsel (halka, parlama, toz, iz, cam dalgası, tel parıltısı, topun ez-uzatı). Vuruşun üç kanalı da tek satırdan:
// VurusImza tablosu. Yalnız sunum: topun yörüngesine dokunulmaz; tek etkisi ZamanOlcegi'dir (vuruş duraklaması), GameRoot onu
// simülasyon dt'siyle çarpar. Duraklama Core'un zamanını durdurur, fiziği değiştirmez (aynı adımlar, sonra).
// Kurallar (yasin): performans/takılma yok, karede bellek ayırma yok, her şey kodda. Build tüm klipleri, havuzları, dokuları
// hazırlar ve alanlarda tutar (UnloadUnusedAssets düşürmesin); temas anında yalnız havuzdaki nesne açılır, MaterialPropertyBlock
// ile renk atanır. Havuzlar sabit dizi, en eski parça üstüne yazılır (aynı anda yaşayan parça sayısı küçük).
// Hareketi azalt (PlayerPrefs padel_hareket_azalt = 1): vuruş duraklaması, kamera sarsıntısı, genişleyen halkalar ve ışınlar yok;
// parlamalar küçük, ez-uzat yarım. Ses ve titreşim aynen kalır (Birdie 10 Kas: hareketi azalt görsel hareket içindir).
// Titreşim temas başına en çok bir çağrı: bir karede gelen istekler toplanır, en güçlüsü Guncelle'de bir kez çalınır
// (aynı karede zemin + cam iki darbe olmaz). İnsan vuruşu tam desen; rakip/ortak vuruşunda yalnız smaç hafif bir tık
// (oyuncu kendi vuruşunu elinde hisseder, rakibinkini duyar).
using UnityEngine;
using PadelSmash.Core;
using VT = PadelSmash.Core.Vurus;

namespace PadelSmash.Game
{
    public class His : MonoBehaviour
    {
        // ---- ayar sabitleri ----
        const float RAKIP_DURAK = .5f;            // rakip/ortak vuruşunda duraklama oranı (okunur ama oyuncunun ritmini bölmez)
        const float RAKIP_GORSEL = .72f;          // rakip/ortak vuruş halkası oranı (kendi vuruşun öne çıksın)
        const float SARS_SN = .18f;               // kamera sarsıntısı süresi
        const float HALKA_SN = .28f, PARLAMA_SN = .09f;
        // Boylar oyun kamerasına göre (2026-12-28): kamera kortun 40 m uzağında, 1 m ekran eninin ~%7'si. Eskiden halka 0,5 m'ye açılıp
        // karesel sönüyor, sekme izi 0,2 m kalıyordu; ekran turunda (r74–r84) ikisi de hiç seçilmiyordu. Halka boştur, vuranı örtmez.
        const float HALKA_BAS = .45f, HALKA_K = 2.5f, HALKA_CIFT_K = 3.2f;
        const float TOZ_SN = .5f, IZ_SN = 1.4f;   // zemin tozu ve sekme izi ömrü
        const float CAM_SN = .35f, TEL_SN = .4f;
        // Zayıf vuruş (tur 5a): kısık ve pes (boğuk), yumuşak titreşim, küçük halka; parlama ve tutuş yok.
        const float ZAYIF_SES = .62f, ZAYIF_PERDE = .88f, ZAYIF_HALKA = .6f;
        const float PERDE_ISABET = .06f;          // tam isabette vuruş sesine eklenen perde (×1,06)
        const float EZ_VURUS = .3f, EZ_ZEMIN = .38f, EZ_CAM = .32f, EZ_TEL = .18f;   // ez-uzat genliği (hız 30 m/sn'de)
        const float ZEMIN_HAP_HIZ = 8f, CAM_HAP_HIZ = 10f;   // altında zemin/cam titreşmez
        // 2026-12-10 tema turu: zemin tozu ve sekme izi rengi Tema.Aktif.Toz / .Iz (toz zemine uysun; tema 0 eski değerler).
        static readonly Color CAM_RENK = new Color(.8f, .94f, 1f),
            ALTIN = new Color(1f, .84f, .3f);

        Sfx sfx; Camera cam; TopView top;
        bool azalt;
        public float ZamanOlcegi { get; private set; } = 1f;
        float durakT;
        float sarsT, sarsGuc; Vector3 sarsOfset, sonYazilan; bool kameraYazildi;
        uint rnd = 88172645u;

        // titreşim birikimi (kare başına bir çağrı)
        Hap bekHap = Hap.Yok, bekHap2 = Hap.Yok; float bekSid, bekPuan; int bekMs;
        // Bekleyen temas (tur 5a): olay geldiğinde yazılır, raket topa vardığı karede TemasIlerle oynatır. Tek alan yeter: aynı
        // anda iki temas olmaz, yenisi gelirse eskisi hemen oynanır.
        struct Bekleyen { public bool ses, gorsel; public VT v; public bool ters, duvar, insan, guc; public float hiz, kalite; public Vector3 yer, cikis; public VurusSinif sinif; }
        Bekleyen bek; bool mukemmelTop;   // mukemmelTop: son vuruş mükemmeldi, ilk sekmesinde altın iniş halkası

        // ---- havuz ----
        enum Kip : byte { Bos, Halka, Parlama, Toz, Iz, CamDalga, Tel, Isin }
        class Parca
        {
            public Transform t; public Renderer r; public Kip kip; public float yas, sure, gecikme, b0, b1, a0; public Color renk; public Vector3 yer, yon;
        }
        Parca[] halkaH, radyalH, telH, isinH; int halkaI, radyalI, telI, isinI;
        Material halkaM, radyalM, telM, isinM; Texture2D halkaTex, radyalTex, telTex, isinTex;
        MaterialPropertyBlock mpb; static readonly int RENK = Shader.PropertyToID("_Color");

        public static His Build(Transform kok, Sfx sfx, Camera cam, TopView top = null)
        {
            var g = new GameObject("his"); g.transform.SetParent(kok, false); var h = g.AddComponent<His>();
            h.sfx = sfx; h.cam = cam; h.top = top != null ? top : kok.GetComponentInChildren<TopView>();
            h.mpb = new MaterialPropertyBlock();
            h.halkaTex = HalkaTex(); h.radyalTex = Kit.RadialTex(); h.telTex = Kit.TelTex(); h.isinTex = IsinTex();
            h.halkaM = Kit.Clear(Color.white, h.halkaTex); h.radyalM = Kit.Clear(Color.white, h.radyalTex);
            h.telM = Kit.Clear(Color.white, h.telTex); h.telM.mainTextureScale = new Vector2(5, 5); h.isinM = Kit.Clear(Color.white, h.isinTex);
            h.halkaH = h.Havuz("halka", 12, h.halkaM); h.radyalH = h.Havuz("radyal", 18, h.radyalM);
            h.telH = h.Havuz("tel", 4, h.telM); h.isinH = h.Havuz("isin", 16, h.isinM);
            h.AyarOku(); Titresim.Hazirla(); h.TikHazirla(); h.KuralSesleriHazirla();
            return h;
        }

        Parca[] Havuz(string ad, int n, Material m)
        {
            var dizi = new Parca[n];
            for (int i = 0; i < n; i++)
            {
                var g = Kit.Prim(PrimitiveType.Quad, ad, transform, Vector3.zero, Vector3.one, m);
                var r = g.GetComponent<Renderer>(); r.enabled = false; r.receiveShadows = false;
                dizi[i] = new Parca { t = g.transform, r = r };
            }
            return dizi;
        }

        // Ayarlar Build'de ve uygulamaya dönüşte okunur (temas anında PlayerPrefs çağrısı yok). Ayar ekranı değiştirirse çağırsın.
        public void AyarOku()
        {
            azalt = Ayar.HareketAzalt; Titresim.AyarOku();
            if (top != null) top.Azalt = azalt;
            if (azalt) { durakT = 0; ZamanOlcegi = 1; sarsT = 0; }
        }
        void OnApplicationFocus(bool f) { if (f) AyarOku(); }

        // ================= Olaylar =================

        // Vuruş. yer Unity dünyası (Kit.W(e.x, e.y, e.z)), cikis topun yeni hızı. Uzak (z > 0, rakip yarısı) ses süzgeçli çalar.
        // Burada yalnız kaydedilir; oynatma TemasIlerle'de, raketin topa vardığı karede (tur 5a, Core/VurusHis.cs).
        public void Vurus(VT v, bool ters, bool duvarCikisi, float hiz, Vector3 yer, Vector3 cikis, bool insan, VurusSinif sinif, float kalite, bool guc)
        {
            TemasOynat();
            bek = new Bekleyen { ses = true, gorsel = true, v = v, ters = ters, duvar = duvarCikisi, hiz = hiz, yer = yer, cikis = cikis, insan = insan, sinif = sinif, kalite = kalite, guc = guc };
        }
        public void TemasBirak() { bek = default; mukemmelTop = false; }
        void TemasOynat() { if (bek.ses) TemasSes(); if (bek.gorsel) TemasGoster(); }
        // Karede bir kez, TemasAni.Ilerle'den sonra. Ses bir kare önce başlar (telefonun ses yolu gecikir), gerisi görünen temasta.
        public void TemasIlerle(TemasAni ani)
        {
            if (bek.ses && ani.SesKare) TemasSes();
            if (bek.gorsel && ani.TemasKare) TemasGoster();
        }

        void TemasSes()
        {
            bek.ses = false; bool zayif = bek.sinif == VurusSinif.Zayif, tam = bek.sinif == VurusSinif.Mukemmel;
            sfx.Vurus(bek.v, bek.ters, bek.hiz, zayif ? ZAYIF_PERDE : tam ? 1f + PERDE_ISABET * bek.kalite : 1f, bek.yer.z > 0, zayif ? ZAYIF_SES : 1f);
            if (tam) sfx.Isabet(bek.kalite);
        }

        void TemasGoster()
        {
            bek.gorsel = false; var im = Imza.Al(bek.v, bek.ters); bool insan = bek.insan, zayif = bek.sinif == VurusSinif.Zayif, tam = bek.sinif == VurusSinif.Mukemmel; Vector3 yer = bek.yer;

            // Tutuş (vuruş duraklaması): oyuncuda sınıfa göre (VurusHis.TutusMs), rakip/ortakta tablonun yarısı. Tablonun ms'i hızla
            // ölçeklenir (yavaş giden smaç kısa durur). Çıkışta rampa YOK (tur 5a): eskiden smaçtan sonra zaman 90 ms ,35'ten
            // açılıyordu, en sert vuruş ekranda en yavaş çıkan toptu.
            float refHiz = Atis.Tanim(bek.v).hiz; if (refHiz <= 0) refHiz = 14f;
            float tablo = im.durakMs * Mathf.Clamp(bek.hiz / refHiz, .6f, 1.15f), ms = insan ? VurusHis.TutusMs(bek.sinif, Mathf.RoundToInt(tablo)) : tablo * RAKIP_DURAK;
            if (!azalt && ms > 0 && ms / 1000f > durakT) { durakT = ms / 1000f; ZamanOlcegi = 0; }
            if (!azalt && im.sarsinti > 0 && !zayif) Sars(im.sarsinti * (insan ? 1f : .5f));

            if (insan && zayif) HapIste(Hap.Yumusak, .4f, Hap.Yok, 0);
            else if (insan) HapIste(im.hap, im.hapSiddet * (tam ? 1.15f : 1f), im.hap2, im.hap2Ms);
            else if (bek.v == VT.Remate) HapIste(Hap.Hafif, .35f, Hap.Yok, 0);

            // Görsel: TEK halka (vuruşun rengi, mükemmelde altın) + küçük parlama; cam sonrası vuruşta halka %15 büyük (duvardan
            // çıkış ödülü). Halka raketi ve gövdeyi örtmeyecek boyda kalır; ışınlar yalnız topun gittiği yöne.
            float k = (insan ? 1f : RAKIP_GORSEL) * (bek.duvar ? 1.15f : 1f) * (zayif ? ZAYIF_HALKA : 1f);
            if (!azalt)
            {
                Halka(yer, tam ? ALTIN : im.renk, HALKA_BAS * k, (tam ? Mathf.Max(im.halka, .62f) : im.halka) * HALKA_K * k, tam ? 1f : .9f, tam ? HALKA_SN * 1.25f : HALKA_SN, 0);
                if (im.cift && !zayif) Halka(yer, im.renk, HALKA_BAS * k, im.halka * HALKA_CIFT_K * k, .6f, HALKA_SN * 1.3f, .05f);
                if (tam) Isinlar(yer, bek.cikis);
            }
            if (!zayif && (im.durakMs > 0 || insan)) Parlama(yer, tam ? ALTIN : im.renk, im.halka * (azalt ? .5f : .7f) * k, im.durakMs > 0 ? .7f : .45f);
            if (top != null)
            {
                top.IzAyarla(im.renk, im.izGenislik, im.izSure);
                if (bek.guc) top.GucIz(); else if (tam) top.KalinIz();   // altın iz yalnız güç vuruşunun (yazısıyla birlikte)
                top.Darbe(Vector3.zero, Mathf.Clamp01(bek.hiz / 30f) * EZ_VURUS);
            }
            mukemmelTop = tam && insan;
        }

        public void Zemin(Vector3 yer, float hiz)
        {
            bool uzak = yer.z > 0; float h = Mathf.Clamp01(hiz / 22f);
            sfx.Zemin(hiz, uzak);
            var z = new Vector3(yer.x, .008f, yer.z);
            // Kum savrulur: açık kum rengi yumuşak leke genişleyip söner; altında çimin fırçalandığı koyu iz daha uzun kalır.
            if (!azalt) Duz(radyalH, ref radyalI, Kip.Toz, z, Tema.Aktif.Toz, .45f + .2f * h, .8f + .8f * h, .35f + .3f * h, TOZ_SN, Vector3.up);
            Duz(radyalH, ref radyalI, Kip.Iz, z + Vector3.up * .001f, Tema.Aktif.Iz, .32f + .12f * h, .38f + .16f * h, .3f + .25f * h, IZ_SN, Vector3.up);
            if (top != null) top.Darbe(Vector3.up, Mathf.Clamp01(hiz / 25f) * EZ_ZEMIN);
            if (mukemmelTop)
            {   // mükemmel vuruşun ödülü rakip yarıda da okunur: ilk sekmede bir kez yerde altın halka (hareketi azalt: genişlemez)
                mukemmelTop = false; Duz(halkaH, ref halkaI, Kip.CamDalga, z + Vector3.up * .012f, ALTIN, azalt ? 1.1f : .5f, azalt ? 1.1f : 1.7f, .95f, .5f, Vector3.up);
            }
            if (!uzak && hiz > ZEMIN_HAP_HIZ) HapIste(Hap.Yumusak, .25f + .4f * h, Hap.Yok, 0);
        }

        // normal: duvardan korta bakan birim vektör (Unity). Olay akışında yok (Core Temas'ında normal tutulmuyor); verilmezse
        // konumdan çıkarılır: hangi duvar düzlemine yakınsa o.
        public void Cam(Vector3 yer, Vector3 normal = default, float hiz = 10f)
        {
            if (normal.sqrMagnitude < 1e-6f) normal = DuvarNormali(yer);
            bool uzak = yer.z > 0; float h = Mathf.Clamp01(hiz / 20f);
            sfx.Cam(hiz, uzak);
            var p = yer + normal * .015f;
            if (!azalt) Duz(halkaH, ref halkaI, Kip.CamDalga, p, CAM_RENK, .4f, 1.3f + .7f * h, .55f + .3f * h, CAM_SN, normal);
            Duz(radyalH, ref radyalI, Kip.Parlama, p, Color.white, 1f + .6f * h, 1.2f + .8f * h, .22f + .2f * h, .12f, normal);
            if (top != null) top.Darbe(normal, Mathf.Clamp01(hiz / 25f) * EZ_CAM);
            if (!uzak && hiz > CAM_HAP_HIZ) HapIste(Hap.Hafif, .3f + .35f * h, Hap.Yok, 0);
        }
        public void Cam(Vector3 yer, float hiz) { Cam(yer, Vector3.zero, hiz); }

        public void Tel(Vector3 yer, float hiz)
        {
            var normal = DuvarNormali(yer); bool uzak = yer.z > 0; float h = Mathf.Clamp01(hiz / 20f);
            sfx.Tel(hiz, uzak);
            // Tel örgü parıltısı: örgü dokulu kare titreyerek söner, normal boyunca hafif sallanır (tel esner).
            Duz(telH, ref telI, Kip.Tel, yer + normal * .02f, new Color(.92f, .96f, 1f), .7f + .3f * h, .9f + .3f * h, .5f + .4f * h, TEL_SN, normal);
            if (top != null) top.Darbe(normal, Mathf.Clamp01(hiz / 25f) * EZ_TEL);
            if (!uzak) HapIste(Hap.Yumusak, .2f + .25f * h, Hap.Yok, 0);
        }

        public void File(Vector3 yer)
        {
            sfx.File();
            var n = yer.z > 0 ? Vector3.forward : Vector3.back;   // topun geldiği yana bakan yüz (iki yüzlü malzeme, yön yalnız ofset)
            if (!azalt) Duz(halkaH, ref halkaI, Kip.CamDalga, yer - n * .02f, new Color(1, 1, 1), .1f, .45f, .5f, .25f, n);
            if (top != null) top.Darbe(n, .12f);
        }
        public void File() { sfx.File(); }

        // Zamanlama tıkı (2026-12-10, yasin "tam ne zaman vurmalıyım"; Birdie GameRoot: pencere açılınca sfx.Tik() + Yerel.Hap("tick")).
        // Gösterge, oyuncunun tam orta aralığı açıldığı anda bir kez çağırır: kısa, tiz, kısık bir tık (vuruş ve zemin seslerinden
        // ayrı perde) + hafif titreşim. Sfx'e dokunmamak için klip burada bir kez sentezlenir, kendi kaynağından çalar.
        // Hareketi azalt sesi ve titreşimi kesmez (H12); titreşim padel_titresim anahtarına uyar (Titresim.Acik).
        AudioSource tikKaynak; AudioClip tikKlip;
        void TikHazirla()
        {   // Build'de bir kez (ralli sırasında tahsisat olmasın)
            const int HZ = 44100; int n = (int)(.028f * HZ); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)HZ; d[i] = Mathf.Sin(2 * Mathf.PI * 2350f * t) * Mathf.Exp(-t * 160f) * Mathf.Min(1, i / 40f) * .9f; }
            tikKlip = AudioClip.Create("zaman_tik", n, 1, HZ, false); tikKlip.SetData(d, 0);
            tikKaynak = gameObject.AddComponent<AudioSource>(); tikKaynak.playOnAwake = false; tikKaynak.spatialBlend = 0; tikKaynak.volume = .32f;
        }
        public void ZamanTik()
        {
            if (tikKlip != null) tikKaynak.PlayOneShot(tikKlip);
            HapIste(Hap.Hafif, .3f, Hap.Yok, 0);
        }
        // Kaydırma alındı tıkı (2026-12-11, girdi gecikmesi turu): kaydırma eşiği geçtiği anda Core'a gider; top henüz erişimde değilse
        // tampondadır ve vuruş birkaç kare (≤ 120 ms) sonra temasta gelir. Parmak o arada "anlaşıldı"yı hissetsin diye çok hafif
        // yumuşak darbe; ses yok (vuruş sesi temasın kendisidir, iki "tok" yanlış okunur). Birdie'de tampon sessizdir; padelde
        // vuruşun görünür hazırlığı (SporcuView) ile birlikte tık, eşik anını elde de işaretler. Hareketi azalt titreşimi kesmez.
        // Temas aynı karede gelirse (HapIste karede en güçlüsünü seçer) bu tık vuruş darbesinin içinde kaybolur: çift darbe olmaz.
        public void Komit() { HapIste(Hap.Yumusak, .22f, Hap.Yok, 0); }
        // Gösterge için: hareketi azalt açık mı (genişleyen/nabız atan süs kapanır, bilgi taşıyan halka kalır).
        public bool Azalt { get { return azalt; } }

        // ---- Kural turu (2026-12-12, yasin "kuralları da okuyup buna göre davranmanı istiyorum"): her olay üç kanal ----
        // Sesler TikHazirla gibi burada bir kez sentezlenir (Sfx'e dokunulmaz, ralli sırasında tahsisat yok).
        // Govde: top bir sporcunun gövdesine değdi. Raket/zemin/cam seslerinden ayrı, kumaşa çarpan topun boğuk "tok"u (150 Hz,
        // kısa gürültü); titreşim oyuncuya değdiyse Orta (sayı kaybını elde de okur), başkasına değdiyse hafif. Görsel: küçük parlama
        // (hareketi azalt: aynı, büyümeyen); yazı Sayi'nin neden yazısında.
        // ServisSekme: servisçinin bıraktığı topun tek sekmesi; Zemin'in sesi ve izi (çarpma 5 m/s, ZEMIN_HAP_HIZ altında kalır),
        // oyuncu servis atıyorsa ayrıca hafif titreşim: servisin ritmi elde de "bırak, sek, vur" diye okunsun.
        // TarafDegis: tek oyun sonu taraf değişimi; iki notalı yumuşak çan + Hafif-Hafif titreşim. Görsel bant GameRoot'ta (hareketsiz
        // yazı, hareketi azalt'ta da aynı). Ses ve titreşim hareketi azalt'ta kesilmez (H12).
        AudioClip govdeKlip, tarafKlip;
        void KuralSesleriHazirla()
        {
            const int HZ = 44100; uint r = 22u;
            int n = (int)(.09f * HZ); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)HZ; r ^= r << 13; r ^= r >> 17; r ^= r << 5; float g = ((r & 0xFFFF) / 32768f - 1f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * 150f * t) * .8f + g * .35f * Mathf.Exp(-t * 90f)) * Mathf.Exp(-t * 38f) * Mathf.Min(1, i / 30f);
            }
            govdeKlip = AudioClip.Create("govde_tok", n, 1, HZ, false); govdeKlip.SetData(d, 0);
            n = (int)(.42f * HZ); d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)HZ, f = t < .14f ? 660f : 880f, t0 = t < .14f ? t : t - .14f;
                d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t0 * 9f) * Mathf.Min(1, (t < .14f ? i : i - (int)(.14f * HZ)) / 60f) * .5f;
            }
            tarafKlip = AudioClip.Create("taraf_can", n, 1, HZ, false); tarafKlip.SetData(d, 0);
        }
        public void Govde(Vector3 yer, float hiz, bool insan)
        {
            if (govdeKlip != null) tikKaynak.PlayOneShot(govdeKlip, Mathf.Lerp(1.4f, 2.4f, Mathf.Clamp01(hiz / 25f)));
            Parlama(yer, Color.white, azalt ? .3f : .45f, .4f);
            if (insan) HapIste(Hap.Orta, .7f, Hap.Yok, 0); else if (yer.z < 0) HapIste(Hap.Hafif, .3f, Hap.Yok, 0);
        }
        public void ServisSekme(Vector3 yer, float hiz, bool insan)
        {
            Zemin(yer, hiz);
            if (insan) HapIste(Hap.Hafif, .25f, Hap.Yok, 0);
        }
        public void TarafDegis()
        {
            if (tarafKlip != null) tikKaynak.PlayOneShot(tarafKlip, 1.6f);
            HapIste(Hap.Hafif, .4f, Hap.Hafif, 140);
        }

        // Kalp atışı (tur 5e, kritik sayı öncesi): iki hafif darbe, ses ve görsel yok. Titreşim anahtarı kapalıysa hiç gelmez.
        public void Alkis(int boy, float duzey) { sfx.Alkis(boy, duzey); }
        public void Mirilti(float d) { sfx.Mirilti(d); }
        public void Kalp() { HapIste(Hap.Yumusak, .5f, Hap.Yumusak, 170); }
        // Raket tokuşturma (tur 5b, maç sonu sahnesi): iki raketin hafif tıkı + kısa titreşim. Görseli sahnenin kendisi.
        public void Tokus() { sfx.Vurus(VT.Blok, false, 9f, 1.12f, false, .9f); HapIste(Hap.Orta, .6f, Hap.Yok, 0); }

        public void Sayi(bool benim)
        {
            sfx.Sayi(benim);
            if (benim) HapIste(Hap.Orta, .8f, Hap.Hafif, 90); else HapIste(Hap.Yumusak, .35f, Hap.Yok, 0);
        }

        // ================= Kare =================

        // Gerçek (ölçeksiz) dt ile çağrılır, tercihen Update'in sonunda (o karedeki olaylardan sonra): titreşim aynı karede çalar,
        // ZamanOlcegi sonraki karenin simülasyonuna uygulanır.
        public void Guncelle(float dt)
        {
            // ---- duraklama ----
            if (durakT > 0)
            {
                durakT -= dt; ZamanOlcegi = 0;
                if (durakT <= 0) { durakT = 0; ZamanOlcegi = 1f; }
            }
            else ZamanOlcegi = 1f;
            if (top != null) top.ZamanOlcegi = ZamanOlcegi;

            // ---- titreşim ----
            if (bekHap != Hap.Yok) { Titresim.Cal(bekHap, bekSid, bekHap2, bekMs); bekHap = Hap.Yok; bekHap2 = Hap.Yok; bekPuan = 0; }

            // ---- kamera sarsıntısı ----
            // GameRoot kamerayı başka bir yerde konumlarsa (kadraj) o konum taban kabul edilir: son yazdığımız değer duruyorsa
            // ofseti geri alıp yenisini ekleriz, değişmişse yeni değer tabandır. Böylece sarsıntı kadrajı kaydırmaz.
            if (cam != null && (sarsT > 0 || kameraYazildi))
            {
                var ct = cam.transform; Vector3 simdi = ct.localPosition;
                Vector3 taban = kameraYazildi && simdi == sonYazilan ? simdi - sarsOfset : simdi;
                if (sarsT > 0)
                {
                    sarsT -= dt; float p = Mathf.Clamp01(sarsT / SARS_SN); float a = sarsGuc * p * p; float tt = Zaman.Simdi;
                    sarsOfset = new Vector3(Mathf.Sin(tt * 91f) * a, Mathf.Sin(tt * 77f + 1.3f) * a * .8f, 0);
                    sarsOfset = ct.localRotation * sarsOfset;
                    sonYazilan = taban + sarsOfset; ct.localPosition = sonYazilan; kameraYazildi = true;
                }
                else { ct.localPosition = taban; sarsOfset = Vector3.zero; kameraYazildi = false; }
            }

            // ---- parçalar ----
            Quaternion bb = cam != null ? cam.transform.rotation : Quaternion.identity;
            Akit(halkaH, dt, bb); Akit(radyalH, dt, bb); Akit(telH, dt, bb); Akit(isinH, dt, bb);
        }

        void Akit(Parca[] h, float dt, Quaternion bb)
        {
            for (int i = 0; i < h.Length; i++)
            {
                var p = h[i]; if (p.kip == Kip.Bos) continue;
                if (p.gecikme > 0) { p.gecikme -= dt; if (p.gecikme > 0) continue; p.r.enabled = true; }
                p.yas += dt; float u = p.yas / p.sure;
                if (u >= 1f) { p.kip = Kip.Bos; p.r.enabled = false; continue; }
                float cikis = 1f - (1f - u) * (1f - u) * (1f - u);   // ease-out cubic: hızlı açılır, yavaşlar
                float s = Mathf.Lerp(p.b0, p.b1, cikis), a;
                switch (p.kip)
                {
                    case Kip.Halka: case Kip.CamDalga: a = p.a0 * (1f - u); break;
                    case Kip.Parlama: a = p.a0 * (1f - u); break;
                    case Kip.Toz: a = p.a0 * (1f - u) * Mathf.Min(1f, u * 8f); break;
                    case Kip.Iz: a = p.a0 * (1f - u * u); s = p.b0 + (p.b1 - p.b0) * Mathf.Min(1f, u * 6f); break;
                    case Kip.Tel:
                        a = p.a0 * (1f - u) * (.6f + .4f * Mathf.Sin(p.yas * 70f));
                        p.t.localPosition = p.yer + p.yon * (Mathf.Sin(p.yas * 45f) * .03f * (1f - u)); break;
                    case Kip.Isin:
                        a = p.a0 * (1f - u);
                        p.t.localPosition = p.yer + p.yon * Mathf.Lerp(.12f, .7f, cikis);
                        p.t.localScale = new Vector3(.06f * (1f - u * .5f), Mathf.Lerp(.35f, .12f, u), 1); break;
                    default: a = 0; break;
                }
                if (p.kip == Kip.Halka || (p.kip == Kip.Parlama && p.yon == Vector3.zero)) p.t.rotation = bb;   // kameraya dönük olanlar
                if (p.kip != Kip.Isin) p.t.localScale = new Vector3(s, s, 1);
                var c = p.renk; c.a = a; mpb.SetColor(RENK, c); p.r.SetPropertyBlock(mpb);
            }
        }

        // ================= Parça üretimi =================

        Parca Al(Parca[] h, ref int i) { var p = h[i]; i = (i + 1) % h.Length; return p; }

        void Baslat(Parca p, Kip kip, Vector3 yer, Color renk, float b0, float b1, float a0, float sure, float gecikme, Vector3 yon)
        {
            p.kip = kip; p.yer = yer; p.renk = renk; p.b0 = b0; p.b1 = b1; p.a0 = a0; p.sure = sure; p.yas = 0; p.gecikme = gecikme; p.yon = yon;
            p.t.localPosition = yer; p.t.localScale = new Vector3(b0, b0, 1);
            p.r.enabled = gecikme <= 0;
            var c = renk; c.a = gecikme > 0 ? 0 : a0; mpb.SetColor(RENK, c); p.r.SetPropertyBlock(mpb);
        }

        // Kameraya dönük genişleyen halka (vuruş).
        void Halka(Vector3 yer, Color renk, float b0, float b1, float a0, float sure, float gecikme)
        {
            var p = Al(halkaH, ref halkaI); Baslat(p, Kip.Halka, yer, renk, b0, b1, a0, sure, gecikme, Vector3.zero);
            if (cam != null) p.t.rotation = cam.transform.rotation;
        }

        // Kameraya dönük kısa parlama (vuruş).
        void Parlama(Vector3 yer, Color renk, float boy, float a0)
        {
            var p = Al(radyalH, ref radyalI); var c = Color.Lerp(renk, Color.white, .5f);
            Baslat(p, Kip.Parlama, yer, c, boy * .6f, boy, a0, PARLAMA_SN, 0, Vector3.zero);
            if (cam != null) p.t.rotation = cam.transform.rotation;
        }

        // Yüzeye yatık parça (zemin tozu/izi, cam dalgası, tel parıltısı): quad'ın yüzü normal'e bakar.
        void Duz(Parca[] h, ref int i, Kip kip, Vector3 yer, Color renk, float b0, float b1, float a0, float sure, Vector3 normal)
        {
            var p = Al(h, ref i); Baslat(p, kip, yer, renk, b0, b1, a0, sure, 0, normal);
            p.t.rotation = Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > .9f ? Vector3.forward : Vector3.up);
        }

        // Mükemmel vuruş: topun gittiği yöne üç kısa altın çizgi. Eskiden sekiz ışın raketin çevresine saçılıyor, temas karesini ve
        // vuruş kolunu örtüyordu; yön artık bilgi de taşır (top nereye çıktı).
        void Isinlar(Vector3 yer, Vector3 cikis)
        {
            Quaternion r = cam != null ? cam.transform.rotation : Quaternion.identity; Vector3 l = Quaternion.Inverse(r) * cikis; l.z = 0;
            if (l.sqrMagnitude < 1e-4f) return;
            float ana = Mathf.Atan2(-l.x, l.y) * Mathf.Rad2Deg;
            for (int j = -1; j <= 1; j++)
            {
                var p = Al(isinH, ref isinI); var rot = r * Quaternion.Euler(0, 0, ana + j * 26f);
                Baslat(p, Kip.Isin, yer, ALTIN, 1, 1, .9f, .2f, 0, rot * Vector3.up);
                p.t.rotation = rot; p.t.localScale = new Vector3(.06f, .35f, 1);
            }
        }

        void Sars(float guc) { if (guc > sarsGuc * (sarsT / SARS_SN)) { sarsGuc = guc; sarsT = SARS_SN; } }

        void HapIste(Hap a, float siddet, Hap b, int ms)
        {
            float puan = (int)a == 3 || (int)a == 4 ? siddet * 1.5f : (int)a == 2 ? siddet * 1.2f : siddet;
            if (b != Hap.Yok) puan += .3f;
            if (puan > bekPuan) { bekPuan = puan; bekHap = a; bekSid = siddet; bekHap2 = b; bekMs = ms; }
        }

        // Unity dünyasında: yan duvar x = ±YARI_EN, arka duvar z = ±YARI_BOY. Hangisine yakınsa normal ona dik, korta doğru.
        static Vector3 DuvarNormali(Vector3 p)
        {
            float dx = Kort.YARI_EN - Mathf.Abs(p.x), dz = Kort.YARI_BOY - Mathf.Abs(p.z);
            return dx < dz ? new Vector3(-Mathf.Sign(p.x), 0, 0) : new Vector3(0, 0, -Mathf.Sign(p.z));
        }

        // ================= Dokular =================
        static Texture2D HalkaTex(int n = 64)
        {   // yumuşak kenarlı ince halka (yarıçap 0,82, kalınlık ~0,15)
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - n / 2f + .5f) * (x - n / 2f + .5f) + (y - n / 2f + .5f) * (y - n / 2f + .5f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - .82f) / .15f); a *= Mathf.Sqrt(a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
        static Texture2D IsinTex(int w = 16, int h = 64)
        {   // dikey uzun yumuşak çizgi: ortası parlak, uçlara söner
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float ex = 1f - Mathf.Abs((x + .5f) / w * 2 - 1), ey = 1f - Mathf.Abs((y + .5f) / h * 2 - 1);
                float a = Mathf.Clamp01(ex * ex * 1.4f) * Mathf.Clamp01(ey * 1.6f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
