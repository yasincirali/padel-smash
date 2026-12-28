// Menü sahnesi (2026-12-11; yasin cihazda menülere baktı: "menüler hiç profesyonel değil ... modern, profesyonel, ilgi çekici bir oyun
// olması lazım; içime tam sinen örnek Birdie Smash"; tur-1 fikir 8 "ana ekran sahne", fikir 11 "maç sonu sahnesi").
// Karar: ana ekran gerçek 3B sahnedir. İkinci sahne, ikinci kamera ya da RenderTexture yok: menünün arkasında zaten duran kort
// kullanılır, oyunun kamerası (Kamera.MenuPoz) oyuncunun kendi karakterine portre pozuna geçer. Kortun teması ve ışığı kariyer
// basamağının kortudur (GameRoot.MenuAc). Diğer üç sporcu, top ve göstergeler menüde gizlenir (SetActive; çizim ve güncelleme
// maliyeti yok); rakipleri uzakta göstermek kamera karakterin önünden arka cama baktığı için zaten kadraja girmezdi.
// Birdie'den alınan: oyuncu arayüzün arkasında, arayüzün bıraktığı boşlukta büyük durur (Birdie AnaEkran "oyna-sahne" afişi ve
// Dolap "sahne + çekmece"); kategoriye göre kamera yaklaşır (Dolap 19 Kas kalıbı); dokununca kısa bir hareket oynar (Birdie
// "Sevinci oynat"). Birdie'de sahne bir doku (RT) idi; burada gerçek sahne, çünkü kort zaten kurulu ve doku belleği gerekmiyor.
// Kadraj: MenuKok arayüzün üst şeridinin altını ve alt bloğun üstünü ekran oranı olarak verir (vUst, vAlt; 0 alt, 1 üst); burada
// karakterin iki yüksekliği (hAlt, hUst, metre) bu bant içine oturacak kamera uzaklığı ve bakış noktası çözülür. Böylece kadraj
// telefon boyundan, yazı ölçeğinden ve sayfadan bağımsız olarak karakteri boşluğa yerleştirir (küçük telefonda da, tablette de).
// Kamera kortun içinde kalır: fileye 1 m'den yakın olmaz (file kadrajı kesmesin); sınırda karakter bandı biraz taşar ve ayaklar
// cam panelin arkasında kalır (panel yarı saydam, figür sezilir).
// Animasyon: SporcuView maç kurallarıyla poz örnekler (Ciz); sahnede onun üstüne burada bir kez daha örneklenir: bekleyiş döngüsü
// (p_hazir, maç sonu yenilgide yorgun) + tek seferlik klip (yetenek seçimi, dokunuş, galibiyet) .12 sn girişli, .25 sn çıkışlı
// harmanla. SporcuView'a dokunulmadı (yalnız Animation bileşeni okunur). Kare başı ayırma yok: durumlar klip başlarken bir kez alınır.
// Performans: sahnede tek karakter canlı; poz çözümü yalnız sayfa/bant değişince; menü ışığı yalnız sahnede açık (tek yönlü,
// gölgesiz: karakterin yüzü maç ışığında arkadan aydınlanıyordu, ön dolgu yüzü ve formayı okutur).
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class GameRoot
    {
        public enum SahneTur { Oyna, Karakter, KarakterUst, KarakterAks, Yetenek, Sonuc, KarakterAlt, Market }

        // ---- Deneme giyimi (Karakter sayfası: satın alınmamış eşya seçilince karakterin üstünde görünür) ----
        // Birdie §7.7: deneme satın almadan ayrı ve açıkça "deneme" yazar (MenuSayfa). Sayfadan çıkınca ya da slot değişince geri
        // alınır (DenemeBitir). Kayda yazılmaz; yalnız görünüm. Karakter yalnız seçim değişince yeniden kurulur (FBX örneği birkaç ms).
        Slot denemeSlot; int denemeId = -1;
        // 2026-12-13 Market: set denemesi (birden çok yuva birlikte). Tek yuva denemesinin üstüne gelir; DenemeBitir ikisini de siler.
        int[] denemeSet;
        Esya Giyim(Slot s)
        {
            if (denemeSet != null && denemeSet[(int)s] >= 0) return Ilerleme.Katalog(s)[denemeSet[(int)s]];
            return denemeId >= 0 && s == denemeSlot ? Ilerleme.Katalog(s)[denemeId] : ilerleme.GiyiliEsya(s);
        }
        public bool DenemeVar { get { return denemeId >= 0 || denemeSet != null; } }
        public void DeneSet(int k)
        {
            if (k < 0 || k >= Ilerleme.SETLER.Length) return;
            var id = Ilerleme.SETLER[k].id; if (denemeSet == id && denemeId < 0) return;
            denemeId = -1; denemeSet = id; GorunumYenile();
        }
        public void Dene(Slot s, int id)
        {
            var kat = Ilerleme.Katalog(s); if (id < 0 || id >= kat.Length) return;
            int yeni = id == ilerleme.Giyili(s) ? -1 : id;
            if (denemeSet != null) { denemeSet = null; denemeSlot = s; denemeId = yeni; GorunumYenile(); return; }
            if (yeni == denemeId && (yeni < 0 || s == denemeSlot)) return;
            denemeSlot = s; denemeId = yeni; GorunumYenile();
        }
        public void DenemeBitir(bool yenile) { if (denemeId < 0 && denemeSet == null) return; denemeId = -1; denemeSet = null; if (yenile) GorunumYenile(); }

        // ---- Sahne durumu ----
        // Sahne noktası: kortun ortası, arka cama 1,5 m. Kamera karakterin önünden arka cama bakar: arkada cam, tel ve çevre derinleşir.
        const float SAHNE_X = 0f, SAHNE_Y = -8.5f, FILE_PAY = -1f;
        Light menuIsik; SahneTur sTur = SahneTur.Oyna; float sUst = .88f, sAlt = .42f; float sGovdeYaw;
        bool sahneAcik;

        void SahneKur()
        {
            var g = new GameObject("menu_isik"); g.transform.SetParent(transform, false);
            menuIsik = g.AddComponent<Light>(); menuIsik.type = LightType.Directional; menuIsik.shadows = LightShadows.None;
            menuIsik.intensity = .5f; menuIsik.color = new Color(1f, .97f, .92f); menuIsik.enabled = false;
            // önemsiz ışık (köşe/küresel harmonik): built-in ileri işlemede ikinci yönlü ışık her nesneye ek geçiş getirirdi; dolgu
            // ışığı için yumuşak SH yeterli ve maliyetsiz
            menuIsik.renderMode = LightRenderMode.ForceVertex;
        }

        // Menüye giriş (açılış, maçtan dönüş): karakter sahne noktasına, diğerleri gizli, kamera kesmeyle portreye.
        void SahneGir(bool aninda)
        {
            sahneCift = false; sahneAcik = true; Aktorler(false); SahneNoktasi();
            sIdleAd = "p_hazir"; sIdlePeriyot = 1.6f; sAnim = null; sKlipVar = false;
            if (menuIsik != null) menuIsik.enabled = true;
            if (sTur == SahneTur.Sonuc) sTur = SahneTur.Oyna;
            SahnePozUygula(aninda);
        }

        // Maç sonu sahnesi: karakter sahne noktasına (kamera kesmeyle gelir, ışınlanma görünmez), galibiyette zıplama, yenilgide
        // yorgun duruş döngüsü. Sevinç klibi yok: "jump" (badminton sıçrayışı) ve "yorgun" mevcut kliplerden; padel sevinci klip
        // hattının işi (rapora yazıldı).
        void SahneSonuc(bool kazandi)
        {
            if (sahneCift)
            {   // tur 5b: film aynı çekimden karta akar; çift yerinde, kamera kesmesiz
                sahneAcik = true; sKlipVar = false; sAnim = null; sIdleAd = "p_hazir"; if (topV != null) topV.gameObject.SetActive(false); if (gosterge != null) gosterge.gameObject.SetActive(false);
                for (int i = 0; i < 4; i++) sporcuV[i].gameObject.SetActive(i < 2);
                sTur = SahneTur.Sonuc; SahnePozUygula(sahneKes); return;
            }
            sahneAcik = true; Aktorler(false); SahneNoktasi();
            sIdleAd = kazandi ? "p_hazir" : "yorgun"; sIdlePeriyot = kazandi ? 1.6f : 2.2f; sAnim = null; sKlipVar = false;
            if (menuIsik != null) menuIsik.enabled = true;
            sTur = SahneTur.Sonuc; SahnePozUygula(true);
            if (kazandi) SahneKlip("jump", .35f);
        }

        void SahneCik()
        {
            sahneCift = false; sahneAcik = false; Aktorler(true); sKlipVar = false;
            if (menuIsik != null) menuIsik.enabled = false;
            if (kamera != null) kamera.MenuBitir();
            if (sporcuV[0] != null) sporcuV[0].transform.localRotation = Quaternion.identity;
        }

        void Aktorler(bool gor)
        {
            for (int i = 1; i < 4; i++) if (sporcuV[i] != null && sporcuV[i].gameObject.activeSelf != gor) sporcuV[i].gameObject.SetActive(gor);
            if (topV != null && topV.gameObject.activeSelf != gor) topV.gameObject.SetActive(gor);
            if (gosterge != null && gosterge.gameObject.activeSelf != gor) gosterge.gameObject.SetActive(gor);
        }

        // Duran menü maçında (benzetim çalışmaz) oyuncu sahne noktasına alınır; maç sonunda biten maçın sporcusu (maç bitti, iz yok).
        void SahneNoktasi()
        {
            if (mac == null) return; var s = mac.s[0];
            s.x = s.tx = SAHNE_X; s.y = s.ty = SAHNE_Y; s.vx = s.vy = 0;
        }

        // MenuKok: sayfa ya da bant değişince. vUst/vAlt ekran oranı (0 alt, 1 üst).
        public void SahnePoz(SahneTur t, float vUst, float vAlt, bool aninda)
        {
            if (!sahneAcik) return;
            if (sTur == SahneTur.Sonuc && t != SahneTur.Sonuc && Durum == EkranDurum.Sonuc) return;
            if (sahneCift) { aninda = sahneKes || Ayar.HareketAzalt; sahneKes = false; }   // tur 5b: filmden karta kesmesiz kayar
            sTur = t; sUst = Mathf.Clamp(vUst, .3f, .98f); sAlt = Mathf.Clamp(vAlt, .02f, sUst - .12f);
            SahnePozUygula(aninda);
        }

        // Sayfa başına kadraj: kamera yanlaması (derece, oyuncunun raket tarafından), eğim, açı, bant içine oturan iki yükseklik.
        // Karakter ~2,15 m (SporcuView OLCEK × BUYUT); baş üstü vuruşta raket 2,8 m'ye çıkar (Yetenekler bandı ona göre).
        // 3. geçiş (2026-12-11, konsept oranı) ölçüsü, p_hazir: saç tepesi 2,53 → 2,06 m (dikenli saç gitti, baş alçaldı), omuz
        // 1,30 → 1,33, kalça .82 → .81, diz .56 → .50 m. Baş tepesine bakan üst sınırlar ~.10–.12 m indi ki karakter boşlukta
        // küçülmesin; alt sınırlar ve baş üstü vuruş bandı (temas yüksekliği değişmedi) aynı. Cihazda bakılmadı.
        static void PozAyar(SahneTur t, out float yaw, out float egim, out float fov, out float hAlt, out float hUst)
        {
            switch (t)
            {
                case SahneTur.Karakter: yaw = 20; egim = 6; fov = 34; hAlt = .40f; hUst = 2.15f; return;      // kıyafet, raket: dizden yukarı
                case SahneTur.KarakterUst: yaw = 22; egim = 4; fov = 28; hAlt = 1.30f; hUst = 2.18f; return;  // saç: göğüsten yukarı
                case SahneTur.KarakterAks: yaw = 24; egim = 5; fov = 30; hAlt = .85f; hUst = 2.18f; return;   // bant ve bileklik: belden yukarı
                case SahneTur.KarakterAlt: yaw = 26; egim = 12; fov = 32; hAlt = -.04f; hUst = 1.20f; return;  // 2026-12-13 şort, ayakkabı: belden aşağı
                case SahneTur.Market: yaw = 22; egim = 7; fov = 40; hAlt = -.02f; hUst = 2.15f; return;        // set: tam boy
                case SahneTur.Yetenek: yaw = 34; egim = 6; fov = 45; hAlt = .45f; hUst = 2.80f; return;       // vuruş yandan okunur
                case SahneTur.Sonuc: yaw = 12; egim = 7; fov = 40; hAlt = -.02f; hUst = 2.50f; return;
                default: yaw = 16; egim = 7; fov = 40; hAlt = -.02f; hUst = 2.15f; return;                    // Oyna: tam boy
            }
        }

        void SahnePozUygula(bool aninda)
        {
            if (kamera == null || mac == null) return;
            float yaw, egim, fov, hA, hU; PozAyar(sTur, out yaw, out egim, out fov, out hA, out hU);
            if (sahneCift) { yaw = 8; fov = 56; hU = 2.35f; }   // çift: daha geniş açı, ortadan
            Vector3 P = sahneCift ? new Vector3(filmCx, 0, filmCz) : Kit.W(mac.s[0].x, mac.s[0].y, 0);
            float t = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), vU = sUst, vA = sAlt;
            float a = 2 * vU - 1, b = 2 * vA - 1; if (a - b < .2f) b = a - .2f;
            float yr = yaw * Mathf.Deg2Rad, er = egim * Mathf.Deg2Rad;
            Vector3 B = new Vector3(Mathf.Sin(yr) * Mathf.Cos(er), Mathf.Sin(er), Mathf.Cos(yr) * Mathf.Cos(er));   // hedeften kameraya
            // ilk tahmin (küçük eğim yaklaşımı), sonra gerçek izdüşümle düzeltme
            float d = (hU - hA) / (t * (a - b)), hT = 0;
            float dL = Mathf.Min(14f, B.z > .05f ? (FILE_PAY - P.z) / B.z : 14f);   // kamera fileye 1 m'den yaklaşmaz (dünya z = kort y)
            // Çift enine de sığsın (r76: kartta eşin omzu ekrandan taşıyordu): kamera en az 2,75 m eni gören uzaklıkta durur.
            float dK = sahneCift ? Mathf.Clamp(2.75f / (2 * t * Screen.width / Mathf.Max(1, Screen.height)), 2.2f, dL) : 2.2f;
            Quaternion rot = Quaternion.LookRotation(-B, Vector3.up), ters = Quaternion.Inverse(rot); bool sinir = false;
            for (int i = 0; i < 6; i++)
            {
                d = Mathf.Clamp(d, dK, dL); if (i == 0) hT = hU - a * d * t;
                Vector3 T = P + Vector3.up * hT, C = T + B * d;
                float pu = Izd(P + Vector3.up * hU, C, ters, t), pa = Izd(P + Vector3.up * hA, C, ters, t), oran = (pu - pa) / (vU - vA);
                // Bant dar (kısa telefon, büyük yazı) ve kamera sınırda: karakter banda sığmaz, düzeltme sürerse bakış noktası her
                // adımda yükselir ve kamera kortun 50 m üstüne kaçardı (2026-12-26, menünün arkası bomboş kalıyordu).
                if (d >= dL && oran >= 1) { sinir = true; break; }
                if (oran > .05f) d *= oran;
                hT += ((pu + pa) - (vU + vA)) * d * t;
            }
            d = Mathf.Clamp(d, dK, dL);
            if (sinir) for (int i = 0; i < 3; i++) hT += (Izd(P + Vector3.up * hU, P + Vector3.up * hT + B * d, ters, t) - vU) * 2 * d * t;   // baş bantta kalır, ayaklar kartların arkasına iner
            Vector3 hedef = P + Vector3.up * hT, kam = hedef + B * d;
            kamera.MenuPoz(kam, hedef, fov, aninda, MenuKok.HareketAzalt);
            // Gövde kameraya ile file arasına döner (yanlamanın %40'ı): yüz ve raket yüzü birlikte görünür, poz donuk "vesikalık" olmaz.
            sGovdeYaw = yaw * .4f;
            if (menuIsik != null) menuIsik.transform.rotation = Quaternion.LookRotation((hedef - (kam + Vector3.up * 2.5f)).normalized, Vector3.up);
        }

        static float Izd(Vector3 w, Vector3 c, Quaternion ters, float t)
        {
            Vector3 l = ters * (w - c); if (l.z < .1f) l.z = .1f;
            return .5f + .5f * (l.y / l.z) / t;
        }

        // ---- Sahne animasyonu ----
        Animation sAnim; SporcuView sIcin; AnimationState sIdle, sKlip; string sIdleAd = "p_hazir"; float sIdlePeriyot = 1.6f, sIdleT;
        bool sKlipVar; float sKlipT, sKlipBekle;
        const float KLIP_GIR = .12f, KLIP_CIK = .25f;

        // Oyuncunun karakteri tek seferlik bir klip oynar (gecikme sn sonra). Klip yoksa sessizce geçer.
        public void SahneKlip(string ad, float gecikme = 0f)
        {
            if (!sahneAcik || sporcuV[0] == null) return;
            if (sAnim == null || sIcin != sporcuV[0]) AnimBul();
            if (sAnim == null) return;
            var st = sAnim[ad]; if (st == null) return;
            sKlip = st; sKlipVar = true; sKlipT = 0; sKlipBekle = Mathf.Max(0, gecikme);
        }
        public bool SahneKlipOynuyor { get { return sKlipVar; } }

        void AnimBul()
        {
            sIcin = sporcuV[0]; sAnim = sIcin != null ? sIcin.GetComponentInChildren<Animation>() : null;
            sIdle = sAnim != null ? (sAnim[sIdleAd] ?? sAnim["idle"]) : null;
            if (sKlipVar && sAnim != null && sKlip != null) { var k = sAnim[sKlip.name]; sKlip = k; sKlipVar = k != null; }
        }

        void SahneGuncelle(float dt)
        {
            if (mac == null || sporcuV[0] == null) return;
            if (sahneCift) { fSahneSure += dt; FilmCift(dt, filmPlanT + fSahneSure, 1); return; }   // film pozu kart arkasında sürer (kollar kendi süresinde iner)
            if (sAnim == null || sIcin != sporcuV[0]) AnimBul();
            sporcuV[0].Ciz(mac, 0, 0, 0);   // konum ve yön (maç kuralı); poz aşağıda yeniden örneklenir
            sporcuV[0].transform.localRotation = Quaternion.Euler(0, sGovdeYaw, 0);
            if (sAnim == null || sIdle == null) return;
            sIdleT = Mathf.Repeat(sIdleT + dt / sIdlePeriyot, 1f);
            float w = 0;
            if (sKlipVar)
            {
                if (sKlipBekle > 0) sKlipBekle -= dt;
                else
                {
                    sKlipT += dt; float L = sKlip.length;
                    w = Mathf.Min(1f, sKlipT / KLIP_GIR) * Mathf.Clamp01((L + KLIP_CIK - sKlipT) / KLIP_CIK);
                    if (sKlipT >= L + KLIP_CIK) { sKlipVar = false; w = 0; }
                }
            }
            sIdle.enabled = true; sIdle.weight = 1f - w; sIdle.time = sIdleT * sIdle.length;
            if (w > 0) { sKlip.enabled = true; sKlip.weight = w; sKlip.time = Mathf.Min(sKlipT, sKlip.length); }
            sAnim.Sample();
            sIdle.enabled = false; if (sKlip != null) sKlip.enabled = false;
        }
    }
}
