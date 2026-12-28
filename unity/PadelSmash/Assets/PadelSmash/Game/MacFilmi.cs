// Maç sonu sahnesi (tur 5b): Core/MacFilm.cs'in kurgusunu gerçek sahnede oynatır. İkinci sahne, ikinci kamera, doku yok: maçın
// kendi sporcuları ve kamerası. Akış: Ev.Sayi maçı bitirdiyse FilmBaslat → GameRoot.Update her karede FilmGuncelle → süre dolunca ya
// da dokununca MacSonu (ödül, kayıt) → SahneSonuc kartı AYNI çekimden, kesmesiz açar (iki sporcu yerinde kalır).
// Benzetim film boyunca yürür (Faz.Ara → Bitti, son topun sekmesi); sporcuların yeri her karede filmden yazılır (yalnız sunum).
// Bot maçında, öğreticide ve ekran turunun eski akışında film yok: orada kart eskisi gibi doğrudan gelir.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class GameRoot
    {
        FilmTur filmTur = FilmTur.Yok; float filmT, filmPlanT, filmCx, filmCz, fSahneSure; FilmPlan filmPlan; bool filmTokus, sahneCift, sahneKes, filmKazandi; int rakipNo, sonTanitim = -1;
        readonly float[] fx0 = new float[4], fy0 = new float[4], ftx = new float[4], fty = new float[4];
        public bool FilmAcik { get { return filmTur != FilmTur.Yok; } }
        // Benzetimin film hızı: son top ağırlaşarak biter.
        float FilmZaman { get { return MacFilm.GirisMi(filmTur) ? 0f : filmTur != FilmTur.Yok && filmT < MacFilm.KES && !Ayar.HareketAzalt ? MacFilm.AGIR : 1f; } }

        void FilmBaslat(bool kazandi)
        {
            filmTur = kazandi ? FilmTur.Kazan : FilmTur.Kaybet; filmT = filmPlanT = 0; filmPlan = FilmPlan.Genel; filmTokus = false; filmKazandi = sonKazandi = kazandi;
            for (int i = 0; i < 4; i++) { var s = mac.s[i]; fx0[i] = s.x; fy0[i] = s.y; ftx[i] = s.tx; fty[i] = s.ty; }
            basili = false; komit = false; iz.Clear(); izBitT = -1; kocT = 0;
        }
        // Maça giriş (tur 5c): rakip çift değiştiyse tanıtım + yükseliş, aynı çiftle yeniden oynanıyorsa yalnız yükseliş. Benzetim beklenir
        // (FilmZaman 0): servis hazırlığı film bitince başlar. Hareketi azaltta tanıtım kalır (kesmeler), yükseliş kesmeye döner.
        void GirisBaslat()
        {
            bool yeni = rakipNo != sonTanitim; sonTanitim = rakipNo;
            if (!yeni && Ayar.HareketAzalt) return;
            filmTur = yeni ? FilmTur.Giris : FilmTur.GirisKisa; filmT = filmPlanT = 0; filmPlan = FilmPlan.Genel; filmTokus = false;
            for (int i = 0; i < 4; i++) { var s = mac.s[i]; fx0[i] = s.x; fy0[i] = s.y; ftx[i] = s.tx; fty[i] = s.ty; }
            FilmGuncelle(0);
        }
        void GirisBitir()
        {
            if (filmPlan == FilmPlan.Tanit) SporcuGeri();
            FilmKapat(); Aktorler(true); if (menuIsik != null) menuIsik.enabled = false; kamera.MenuBitir();
        }
        void SporcuGeri() { for (int i = 0; i < 4; i++) { var s = mac.s[i]; s.x = fx0[i]; s.y = fy0[i]; s.tx = ftx[i]; s.ty = fty[i]; s.vx = s.vy = 0; } }
        bool GirisGuncelle(float dt)
        {
            var p = MacFilm.Plan(filmTur, filmT);
            if (p == FilmPlan.Inis && Ayar.HareketAzalt) { GirisBitir(); return false; }
            if (p != filmPlan)
            {
                if (p == FilmPlan.Tanit) FilmPlanKur(p);
                else { if (filmPlan == FilmPlan.Tanit) SporcuGeri(); filmPlan = p; filmPlanT = 0; Aktorler(true); if (menuIsik != null) menuIsik.enabled = false; }
            }
            if (p == FilmPlan.Tanit)
            {
                if (!filmTokus && filmPlanT >= MacFilm.TANIT_TOKUS) { filmTokus = true; his.Tokus(); }
                FilmCift(dt, filmPlanT, 1); FilmKameraKur(true); return true;
            }
            float yuk, geri, bak; MacFilm.Inis(filmPlanT / MacFilm.INIS_SN, out yuk, out geri, out bak);
            Vector3 p0 = new Vector3(MacFilm.INIS_X, MacFilm.INIS_Y, MacFilm.INIS_Z);
            kamera.InisPoz(p0, Quaternion.LookRotation(new Vector3(MacFilm.INIS_X, MacFilm.INIS_BY, MacFilm.INIS_BZ) - p0, Vector3.up), MacFilm.INIS_FOV, yuk, geri, bak);
            topV.Ciz(mac.CizTop); gosterge.Ciz(mac); for (int i = 0; i < 4; i++) sporcuV[i].Ciz(mac, i, dt, dt);
            return true;
        }

        void FilmKapat() { filmTur = FilmTur.Yok; for (int i = 0; i < 4; i++) if (sporcuV[i] != null) sporcuV[i].FilmModu = false; }
        void FilmBitir()
        {
            if (filmTur == FilmTur.Yok) return;
            // Kart hangi planda gelirse gelsin arkasında bizim çift durur (kaybedince dokunup rakip planında geçilirse de).
            sahneKes = filmPlan == FilmPlan.Genel || filmPlan == FilmPlan.Rakip;   // kamera başka yerdeyse karta kesmeyle gelinir
            if (sahneKes) { FilmPlanKur(filmTur == FilmTur.Kazan ? FilmPlan.Cift : FilmPlan.Teselli); filmPlanT = 0; }
            FilmKapat(); sahneCift = true; fSahneSure = 0; mesajT = 0; mesaj2T = 0; MacSonu();
        }

        void FilmPlanKur(FilmPlan p)
        {
            filmPlan = p; filmPlanT = 0; int f = MacFilm.Yari(p), b = f > 0 ? 0 : 2;
            MacFilm.Orta(fx0[b], fy0[b], fx0[b + 1], fy0[b + 1], f, out filmCx, out filmCz);
            for (int i = 0; i < 4; i++)
            {
                bool gor = i / 2 == b / 2; sporcuV[i].FilmModu = true;
                if (sporcuV[i].gameObject.activeSelf != gor) sporcuV[i].gameObject.SetActive(gor);
            }
            if (topV.gameObject.activeSelf) topV.gameObject.SetActive(false);
            if (gosterge.gameObject.activeSelf) gosterge.gameObject.SetActive(false);
            if (menuIsik != null) menuIsik.enabled = true;   // yüzler: maç ışığı arkadan geliyor
        }

        // Karede bir kez, benzetimden ve olaylardan sonra. Dönen: sporcuları film çizdi (maçın kendi çizimi atlanır).
        bool FilmGuncelle(float dt)
        {
            bool dokun = false; if (filmT > .35f) { dokun = Input.GetMouseButtonDown(0); for (int i = 0; i < Input.touchCount; i++) dokun |= Input.GetTouch(i).phase == TouchPhase.Began; }
            filmT += dt; filmPlanT += dt;
            if (MacFilm.GirisMi(filmTur)) { if (dokun || filmT >= MacFilm.Sure(filmTur)) { GirisBitir(); return false; } return GirisGuncelle(dt); }
            if (dokun || filmT >= MacFilm.Sure(filmTur)) { FilmBitir(); return true; }
            var p = MacFilm.Plan(filmTur, filmT); if (p == FilmPlan.Genel) return false;
            if (p != filmPlan) FilmPlanKur(p);
            if (p == FilmPlan.Cift && !filmTokus && filmPlanT >= MacFilm.TOKUS_AN) { filmTokus = true; his.Tokus(); }
            FilmCift(dt, filmPlanT, 1); FilmKameraKur(true);
            return true;
        }

        // Çifti çizer. t: planın zamanı. Kartta (SahneGuncelle) da aynı işlev sürer: poz kesilmez.
        void FilmCift(float dt, float t, float kollarW)
        {
            int f = MacFilm.Yari(filmPlan), b = f > 0 ? 0 : 2; bool azalt = Ayar.HareketAzalt; float tx, ty, tz;
            bool ilkSolda = (fx0[b] - fx0[b + 1]) * f <= 0;   // kendi yönünde solda biten solda kalır (kesmede yer değiştirmesinler)
            for (int j = 0; j < 2; j++)
            {
                bool solda = (j == 0) == ilkSolda; var p = MacFilm.Sporcu(filmPlan, t, solda, filmCx, filmCz, azalt); p.kollar *= kollarW; MacFilm.Tokus(filmPlan, solda, filmCx, filmCz, out tx, out ty, out tz);
                var s = mac.s[b + j]; s.x = s.tx = p.x; s.y = s.ty = p.z; s.vx = s.vy = 0; s.sw = 0; s.split = 0;
                sporcuV[b + j].Ciz(mac, b + j, dt, dt);
                sporcuV[b + j].FilmPoz(p, filmPlan == FilmPlan.Cift ? Mathf.Clamp01((t - .25f) / .45f) : 1, new Vector3(tx, ty, tz), t + j * .37f);
            }
        }

        void FilmKameraKur(bool aninda)
        {
            var k = MacFilm.Kamera(filmPlan, filmPlanT, filmCx, filmCz, (float)Screen.width / Mathf.Max(1, Screen.height), Ayar.HareketAzalt);
            Vector3 p = new Vector3(k.px, k.py, k.pz), b = new Vector3(k.bx, k.by, k.bz); kamera.MenuPoz(p, b, k.fov, aninda, Ayar.HareketAzalt);
            if (menuIsik != null) menuIsik.transform.rotation = Quaternion.LookRotation((b - (p + Vector3.up * 2.5f)).normalized, Vector3.up);
        }

        // Filmde ekranda yalnız sonuç yazısı kalır: skor şeridi, rozetler ve ipuçları kalkar (üstte boş bırakılan bant, MacFilm).
        void FilmYazi(float u)
        {
            if (filmPlan == FilmPlan.Inis && RakipGecmis.Kolaylik(gecmis.UstUste(rakipNo)) > 0) { Hap(Screen.height - Screen.safeArea.yMax + 44 * u, "Rakip bu maçta biraz daha sakin", hHap, u); return; }   // yardım gizli değil
            if (filmPlan == FilmPlan.Genel || filmPlan == FilmPlan.Inis) return;
            Rect g = Screen.safeArea; float ust = Screen.height - g.yMax;
            if (filmPlan == FilmPlan.Tanit) { TanitKart(u, g); return; }
            Hap(ust + 44 * u, filmKazandi ? "Maçı kazandınız" : filmPlan == FilmPlan.Rakip ? "Maç rakibin" : "Bu sefer olmadı", hMesaj, u);
        }

        // Tanıtım kartı: çiftin adı ve basamak, ayakların altındaki boş bantta. Metin ve ölçü kart başına bir kez.
        string tanAd, tanAlt; float tanW; int tanNo = -1, tanEkran; GUIStyle tanSt;
        void TanitKart(float u, Rect g)
        {
            if (tanNo != rakipNo || tanEkran != hEkran || tanSt == null)
            {
                tanNo = rakipNo; tanEkran = hEkran; tanSt = Yazi(24 * u, TextAnchor.MiddleCenter, FontStyle.Bold); tanAd = Rakipler.Ad(rakipNo);
                int tg = gecmis.Galibiyet(rakipNo), tk = gecmis.Yenilgi(rakipNo);
                tanAlt = Ilerleme.BasamakAd(ilerleme.basamak) + (tg + tk > 0 ? " · aranızda " + tg + "-" + tk : " · ilk karşılaşma");
                hIcerik.text = tanAd; tanW = tanSt.CalcSize(hIcerik).x; hIcerik.text = tanAlt; tanW = Mathf.Min(Mathf.Max(tanW, hHap.CalcSize(hIcerik).x) + 48 * u, g.width - 32 * u);
            }
            float a = Mathf.Clamp01((filmPlanT - .15f) / .2f), h = 72 * u; Rect r = new Rect((Screen.width - tanW) / 2, Screen.height - g.yMin - 28 * u - h + (Ayar.HareketAzalt ? 0 : 12 * u * (1 - a)), tanW, h);
            Kutu(r, new Color(H_ZEMIN.r, H_ZEMIN.g, H_ZEMIN.b, H_ZEMIN.a * a));
            Yaz(new Rect(r.x, r.y + 10 * u, r.width, 20 * u), tanAlt, hHap, new Color(H_LIME.r, H_LIME.g, H_LIME.b, a)); Yaz(new Rect(r.x, r.y + 32 * u, r.width, 30 * u), tanAd, tanSt, new Color(H_YAZI.r, H_YAZI.g, H_YAZI.b, a));
        }

        // Ekran turu: maça girişi başlatır (tanıtım + yükseliş).
        public void TurGiris() { sonTanitim = -1; GirisBaslat(); }
        // Ekran turu: filmi verilen sonuçla başlatır (duran bir maçın üstünde; ödül ve kayıt yazılmaz).
        public void TurFilm(bool kazandi) { mac.faz = Faz.Ara; mac.araT = 99; FilmBaslat(kazandi); }
        public string FilmTani { get { return filmTur + " " + filmPlan + " t " + filmT.ToString("0.00"); } }
    }
}
