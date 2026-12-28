// Dinamik maç kamerası (2026-12-10; yasin ilk TestFlight sonrası: "Dinamik kamera açıları olmalı").
// Karar: kamera TABAN kadrajın (GameRoot.KadrajKur: tüm kort dikey ekrana sığar) etrafında küçük, sönümlü ofsetlerle gezer.
// Oyuncu topa göre kaydırdığı için yönelim bozulmaz: yaw/kayma birkaç derece/yarım metre, eğim servis dışında sabit.
// Düz perspektif; kaydırılmış izdüşüm matrisi YOK (kortu çarpıtır, Birdie tuzağı).
// Güvenlik: her kare hedef ofsetler, "zorunlu noktalar" (kortun yakın köşeleri, uzak taban köşeleri, insan çifti) kadraja
// sığana kadar ORANTILI küçültülür; sarsıntı hariç taban kadraj küçük bir payın ötesinde asla bozulmaz.
// Düz C# sınıfı (MonoBehaviour değil): GameRoot.Update zaten her kare Guncelle çağırır; kendi Update'i olsa sıra belirsizleşirdi.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class Kamera
    {
        // ---- Ayar (hepsi metre / derece / saniye; kamera yerel ekseninde: x sağ, y yukarı, z ileri) ----
        const float TAKIP_KAYMA = .55f;       // top x'i başına yanal kayma (m / m), tavan KAYMA_MAX; top 5 m yandayken ~.7 m sınırında
        const float KAYMA_MAX = .7f;
        const float TAKIP_YAW = .30f;         // top x'i başına yaw (derece / m); kayma ile aynı yöne bakar, ±YAW_MAX
        const float YAW_MAX = 2.2f;
        const float YAKLAS_INSAN = .7f;       // top insan tarafındayken ileri (öne) yaklaşma, y = -10'da tam
        const float GERI_LOB = 2.2f;          // yüksek lobda geri çekilme üst sınırı (top yükseldikçe, LOB_ALT'tan LOB_TAM'a)
        const float LOB_ALT = 3.0f, LOB_TAM = 8.0f;   // m: bundan alçakta geri çekilme yok, LOB_TAM'da tam
        const float KORUMA_GERI_MAX = 3.0f;   // top çerçeveden çıkarsa ek geri çekilme tavanı (güvenlik ağı)
        const float KORUMA_ADIM = .4f;
        const float SERVIS_YAKLAS = .9f;      // insan servisinde yaklaşma
        const float SERVIS_EGIM = -4.5f;      // derece; eksi = kamera daha yatay bakar ("alçak açı")
        const float SERVIS_ALCAK = -.6f;      // kamera yerel y (aşağı)
        const float SERVIS_KAYMA = .12f;      // servis atanın x'i başına yanal kayma
        const float SAYI_SURE = 1.15f;        // sn; sayı sonrası yaklaşma süresi, sonra taban kadraja dönüş
        const float SAYI_YAKLAS = .8f;        // kazanan insan tarafındaysa yaklaşma
        const float SAYI_EGIM = 3.0f;         // kazanan rakip tarafındaysa kamera uzağa (üst) bakar
        const float SAYI_YAKLAS_RAKIP = .5f;
        const float YUMUS_TAKIP = .22f;       // SmoothDamp süreleri (sn); büyük = ağır
        const float YUMUS_SERVIS = .55f;
        const float YUMUS_SAYI = .35f;
        const float SARS_MAX = .16f;          // en büyük vuruş sarsıntı genliği (m)
        const float SARS_HIZ_ALT = 14f, SARS_HIZ_UST = 34f;   // m/s: bu aralıkta genlik 0 → SARS_MAX
        const float SARS_SONUM = 11f;         // 1/sn; kick *= exp(-SONUM·dt), ~0,1 sn yarı ömür civarı
        const float SARS_BITIS = .002f;       // bunun altında sarsıntı sıfırlanır
        const float SARS_FREKANS = 47f;       // Hz benzeri; üç eksen farklı faz/çarpanla
        // Zorunlu nokta payları: izdüşüm oranı |x|/z ve |y|/z, taban kadrajın tx/ty'sine göre.
        // Taban zaten yakın köşeleri tx*.97, ty*.9'a oturtur; küçük aşım (1.05) pay bırakır, ofsetler bu pay içinde kalır.
        const float PAY_YAKIN_X = 1.05f, PAY_YAKIN_Y = 1.0f;
        const float PAY_UZAK_X = 1.0f, PAY_UZAK_Y = .98f;
        const float PAY_INSAN = .92f;
        const float PAY_TOP = .94f;

        readonly Camera cam;
        Vector3 tabanPos; Quaternion tabanRot = Quaternion.identity; float tabanFov = 40f; bool tabanVar;
        bool azalt;

        // Yumuşatılan kanallar (hedef, değer, hız)
        float kayma, kaymaV, yaw, yawV, ileri, ileriV, egim, egimV, alcak, alcakV, koruma, korumaV;
        float kick;                  // sarsıntı genliği (m)
        float sayiT, sayiTaraf = -1; // kalan sayı sonrası süresi, kazanan taraf
        float saatSars;              // sarsıntı fazı (unscaled birikim)
        Mac macR;                    // zorunlu nokta denetimi için (insan çifti)
        float servisW, servisWV;
        float tKayma, tYaw, tIleri, tEgim, tAlcak;       // son hedefler (Tani için)
        float sonOlcek = 1f;

        Vector3 pozP; Quaternion rotP;                    // aday poz (ölçek denemesi), ayırma yok

        Kamera(Camera c) { cam = c; }

        public static Kamera Build(Camera cam)
        {
            var k = new Kamera(cam);
            k.azalt = Ayar.HareketAzalt;
            return k;
        }

        public void HareketAzalt(bool v) { azalt = v; if (v) { kick = 0; sayiT = 0; } }

        // GameRoot her ekran boyutu değişiminde (KadrajKur sonunda) çağırır. fov kadraj çözümünün kullandığı açıdır.
        public void Taban(Vector3 pos, Quaternion rot, float fov)
        {
            tabanPos = pos; tabanRot = rot; tabanFov = fov; tabanVar = true;
            cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(pos, rot);
        }

        // Vuruş/cam/tel gücü: guc = top hızı (m/s; Olgu.a). Aralık dışı 0..SARS_MAX'a doğrusal.
        public void Sars(float guc)
        {
            if (azalt) return;
            float g = Mathf.Clamp01((guc - SARS_HIZ_ALT) / (SARS_HIZ_UST - SARS_HIZ_ALT));
            kick = Mathf.Min(SARS_MAX * 1.4f, Mathf.Max(kick, g * SARS_MAX) + g * SARS_MAX * .25f);   // ardışık darbe biraz birikir, tavanlı
        }

        public void SayiBitti(int kazananTaraf) { if (azalt) return; sayiT = SAYI_SURE; sayiTaraf = kazananTaraf; }

        // Sim adımından SONRA, her karede (duraklatma / hit-stop dahil): dtGercek unscaled. Sarsıntı sönümü burada, simülasyondan bağımsız.
        public void Guncelle(Mac mac, float dtGercek)
        {
            if (menuMod) { MenuGuncelle(Mathf.Clamp(dtGercek, 0f, .05f)); return; }   // menü sahnesi: maç kanalları hiç çalışmaz
            if (!tabanVar) return;
            macR = mac;
            float dt = Mathf.Clamp(dtGercek, 0f, .05f);
            // Sönüm sim durumuna bakmaz (başka oyunda duraklatmada sarsıntı donup kalmıştı).
            if (kick > 0) { kick *= Mathf.Exp(-SARS_SONUM * dt); if (kick < SARS_BITIS) kick = 0; saatSars += dt; }
            if (sayiT > 0) sayiT -= dt;
            if (dt <= 0f) { Uygula(); return; }

            float hKayma = 0, hYaw = 0, hIleri = 0, hEgim = 0, hAlcak = 0, hServis = 0;
            if (!azalt && mac != null)
            {
                var top = mac.top;
                bool servisim = mac.faz == Faz.ServisBekle && mac.s[mac.servisci].taraf == 0;
                hServis = servisim ? 1f : 0f;
                if (sayiT > 0 && mac.faz != Faz.ServisBekle)
                {
                    // Sayı sonrası: kazanan tarafa kısa yaklaşma, sonra (sayiT bitince) tabana dönüş.
                    if (sayiTaraf == 0) hIleri = SAYI_YAKLAS; else { hIleri = SAYI_YAKLAS_RAKIP; hEgim = -SAYI_EGIM; }
                }
                else if (mac.faz == Faz.Ralli)
                {
                    hKayma = Mathf.Clamp(top.x * TAKIP_KAYMA, -KAYMA_MAX, KAYMA_MAX);
                    hYaw = Mathf.Clamp(top.x * TAKIP_YAW, -YAW_MAX, YAW_MAX);
                    hIleri = YAKLAS_INSAN * Mathf.Clamp01(-top.y / Kort.YARI_BOY);
                    hIleri -= GERI_LOB * Mathf.Clamp01((top.z - LOB_ALT) / (LOB_TAM - LOB_ALT));
                }
                if (servisim)
                {
                    hIleri = SERVIS_YAKLAS; hEgim = SERVIS_EGIM; hAlcak = SERVIS_ALCAK;
                    hKayma = Mathf.Clamp(mac.s[mac.servisci].x * SERVIS_KAYMA, -KAYMA_MAX, KAYMA_MAX);
                }
            }
            // Servis geçişi: ağırlık yumuşak (gri alan: servis ile sayı sonrası aynı kanalları kullanır, SmoothDamp birleştirir).
            servisW = Mathf.SmoothDamp(servisW, hServis, ref servisWV, YUMUS_SERVIS, Mathf.Infinity, dt);

            float yum = hServis > 0 || servisW > .05f ? YUMUS_SERVIS : (sayiT > 0 ? YUMUS_SAYI : YUMUS_TAKIP);
            tKayma = hKayma; tYaw = hYaw; tIleri = hIleri; tEgim = hEgim; tAlcak = hAlcak;

            // Hedefi kadraj payına sığdır: tüm ofsetler ortak ölçekle küçülür (1 → 0), 5 deneme; tabana yakın kalırsa 0.
            float olcek = 1f;
            if (!azalt && (hKayma != 0 || hYaw != 0 || hIleri != 0 || hEgim != 0 || hAlcak != 0))
            {
                for (int i = 0; i < 6; i++)
                {
                    Kur(hKayma * olcek, hYaw * olcek, hIleri * olcek, hEgim * olcek, hAlcak * olcek, 0f);
                    if (ZorunluSigar()) break;
                    olcek = i == 5 ? 0f : olcek - .2f;
                    if (olcek < 0) olcek = 0;
                }
            }
            sonOlcek = olcek;
            kayma = Mathf.SmoothDamp(kayma, hKayma * olcek, ref kaymaV, yum, Mathf.Infinity, dt);
            yaw = Mathf.SmoothDamp(yaw, hYaw * olcek, ref yawV, yum, Mathf.Infinity, dt);
            ileri = Mathf.SmoothDamp(ileri, hIleri * olcek, ref ileriV, yum, Mathf.Infinity, dt);
            egim = Mathf.SmoothDamp(egim, hEgim * olcek, ref egimV, yum, Mathf.Infinity, dt);
            alcak = Mathf.SmoothDamp(alcak, hAlcak * olcek, ref alcakV, yum, Mathf.Infinity, dt);

            // Top koruması: yalnız GERİ çekilir (kadrajı genişletir, zorunlu noktaları bozmaz). Top çerçeveden çıkıyorsa hedef büyür.
            float hKoruma = 0;
            if (!azalt && mac != null && mac.faz == Faz.Ralli)
            {
                for (float g = 0; g <= KORUMA_GERI_MAX; g += KORUMA_ADIM)
                {
                    Kur(kayma, yaw, ileri - g, egim, alcak, 0f);
                    if (NoktaSigar(Kit.W(mac.top.x, mac.top.y, mac.top.z), PAY_TOP, PAY_TOP)) { hKoruma = g; break; }
                    hKoruma = g;
                }
            }
            koruma = Mathf.SmoothDamp(koruma, hKoruma, ref korumaV, YUMUS_TAKIP * .7f, Mathf.Infinity, dt);
            Uygula();
        }

        // Aday pozu (pozP, rotP) kurar: taban + yerel ofset; sarsıntı = ekstra yerel ofset.
        void Kur(float k, float y, float il, float eg, float al, float sars)
        {
            Quaternion r = Quaternion.AngleAxis(y, Vector3.up) * tabanRot * Quaternion.AngleAxis(eg, Vector3.right);
            rotP = r;
            // Yerel eksenler taban rotasyonundan: yaw dünya yukarı ekseninde, ofset yaw sonrası yönde (kayma tabana göre sağ).
            Vector3 sag = tabanRot * Vector3.right, yuk = tabanRot * Vector3.up, onu = tabanRot * Vector3.forward;
            pozP = tabanPos + sag * k + yuk * al + onu * il;
            if (sars > 0)
            {
                float t = saatSars * SARS_FREKANS;
                pozP += sag * (Mathf.Sin(t) * sars * .55f) + yuk * (Mathf.Sin(t * 1.31f + 1.7f) * sars * .55f) + onu * (Mathf.Sin(t * .83f + .6f) * sars);
            }
        }

        void Uygula()
        {
            Kur(kayma, yaw, ileri - koruma, egim, alcak, kick);
            cam.transform.SetPositionAndRotation(pozP, rotP);
        }

        // Zorunlu noktalar aday pozda (pozP/rotP) kadrajda mı?
        bool ZorunluSigar()
        {
            float xs = Kort.YARI_EN + .4f, yn = -Kort.YARI_BOY - .6f;
            if (macR != null)
                for (int i = 0; i < 2; i++)   // insan çifti (kullanıcı topa göre kaydırır; asla kadraj dışı kalmaz), baş hizası 1,8 m
                    if (!NoktaSigar(Kit.W(macR.s[i].x, macR.s[i].y, 0), PAY_INSAN, PAY_INSAN) || !NoktaSigar(Kit.W(macR.s[i].x, macR.s[i].y, 1.8f), PAY_INSAN, PAY_INSAN)) return false;
            return NoktaSigar(Kit.W(xs, yn, 0), PAY_YAKIN_X, PAY_YAKIN_Y) && NoktaSigar(Kit.W(-xs, yn, 0), PAY_YAKIN_X, PAY_YAKIN_Y)
                && NoktaSigar(Kit.W(Kort.YARI_EN, Kort.YARI_BOY, 0), PAY_UZAK_X, PAY_UZAK_Y) && NoktaSigar(Kit.W(-Kort.YARI_EN, Kort.YARI_BOY, 0), PAY_UZAK_X, PAY_UZAK_Y);
        }

        bool NoktaSigar(Vector3 w, float payX, float payY)
        {
            float ty = Mathf.Tan(tabanFov * .5f * Mathf.Deg2Rad), tx = ty * Mathf.Max(.3f, cam.aspect);
            Vector3 k = Quaternion.Inverse(rotP) * (w - pozP);
            return k.z > .5f && Mathf.Abs(k.x) / k.z <= tx * payX && Mathf.Abs(k.y) / k.z <= ty * payY;
        }

        // ---- Menü sahnesi (2026-12-11, yasin: "menüler hiç profesyonel değil"; fikir 8 "ana ekran sahne") ----
        // Menüde gerçek sahne ana ekrandır: kamera oyuncunun karakterine yakın bir portre pozuna geçer (poz GameRoot.SahnePoz'da
        // arayüzün bıraktığı boşluğa göre çözülür). Maç kanalları (kayma, yaw, sarsıntı) menüde hiç çalışmaz; MenuBitir hepsini
        // sıfırlayıp taban kadraja anında döner, yani maç kamerasının davranışı bu moddan etkilenmez. Sayfa değişince poz yumuşak
        // kayar (.35 sn SmoothDamp); hareketi azaltta anında. Hafif soluk (kamerada ±6 cm yanal, ±3 cm dikey, 9 ve 12 sn'lik iki
        // sinüs) sahnenin donuk bir resim gibi durmaması için; hedef noktası sabit olduğu için yalnız paralaks verir, karakter
        // kadrajdan kaymaz. Hareketi azaltta soluk yok. Ayırma yok: yalnız Vector3/float alanları.
        const float MENU_YUMUS = .35f, MENU_SOLUK_X = .06f, MENU_SOLUK_Y = .03f;
        bool menuMod, mAzalt; Vector3 mPos, mBak, mPosH, mBakH, mPosV, mBakV; float mFov = 32f, mFovH = 32f, mFovV, mSaat;
        // Sahne girişi (tur 5c): kamera kortun üstünden (açılış) ya da birkaç adım geriden (maçtan dönüş) süzülüp o anki menü pozuna
        // oturur. Hedef sürerken değişebilir (arayüz ölçüsü sonradan gelir): yol her karede güncel hedefe göredir. Hareketi azaltta yok.
        float gT, gS = -1; bool gGoreli; Vector3 gP, gB; float gF; public bool GirisBekle;
        public bool GirisGoreli { get { return gGoreli; } }
        public bool GirisSuruyor { get { return gS > 0; } }
        public float GirisOran { get { return gS > 0 ? Mathf.Clamp01(gT / gS) : 1f; } }
        public void MenuGiris(Vector3 pos, Vector3 bak, float fov, float sure, bool goreli)
        {
            if (azalt) return;
            gP = pos; gB = bak; gF = fov; gS = sure; gT = 0; gGoreli = goreli; GirisUygula();
        }
        void GirisUygula()
        {
            float s = Mathf.Clamp01(gT / gS); s = s * s * s * (s * (s * 6 - 15) + 10);
            Vector3 p0 = gGoreli ? mPosH + gP : gP, b0 = gGoreli ? mBakH + gB : gB; float f0 = gGoreli ? mFovH + gF : gF;
            mPos = Vector3.LerpUnclamped(p0, mPosH, s); mBak = Vector3.LerpUnclamped(b0, mBakH, s); mFov = Mathf.Lerp(f0, mFovH, s); mPosV = mBakV = Vector3.zero; mFovV = 0;
        }
        // Film yükselişi: dünya pozu ile oyun kadrajı (taban) arasında; u = 1 tam taban pozudur, MenuBitir'de sıçrama olmaz.
        public void InisPoz(Vector3 p0, Quaternion r0, float f0, float yuk, float geri, float bak)
        {
            menuMod = true; inis = true; gS = -1;
            inisP = new Vector3(Mathf.Lerp(p0.x, tabanPos.x, geri), Mathf.Lerp(p0.y, tabanPos.y, yuk), Mathf.Lerp(p0.z, tabanPos.z, geri));
            inisR = Quaternion.Slerp(r0, tabanRot, bak); inisF = Mathf.Lerp(f0, tabanFov, bak); InisUygula();
        }
        void InisUygula() { cam.fieldOfView = inisF; cam.transform.SetPositionAndRotation(inisP, inisR); }
        bool inis; Vector3 inisP; Quaternion inisR; float inisF;

        public bool MenuModu { get { return menuMod; } }

        // pos/bak dünya koordinatı; aninda: kesme (maçtan menüye dönüş, ilk açılış), değilse sayfa geçişi gibi yumuşak.
        public void MenuPoz(Vector3 pos, Vector3 bak, float fov, bool aninda, bool azaltV)
        {
            mPosH = pos; mBakH = bak; mFovH = fov; mAzalt = azaltV;
            inis = false; if (gS > 0 && !azaltV) { menuMod = true; GirisUygula(); MenuUygula(); return; }   // giriş sürerken yalnız hedef değişir
            if (!menuMod || aninda || azaltV) { mPos = pos; mBak = bak; mFov = fov; mPosV = mBakV = Vector3.zero; mFovV = 0; }
            menuMod = true; MenuUygula();
        }

        // Maça dönüş: bütün kanallar sıfır, taban kadraj ve maç açısı (tabanFov) anında.
        public void MenuBitir()
        {
            gS = -1; inis = false; if (!menuMod) return;
            menuMod = false;
            kayma = kaymaV = yaw = yawV = ileri = ileriV = egim = egimV = alcak = alcakV = koruma = korumaV = 0;
            servisW = servisWV = 0; kick = 0; sayiT = 0;
            if (tabanVar) { cam.fieldOfView = tabanFov; Uygula(); }
        }

        void MenuGuncelle(float dt)
        {
            if (inis) { InisUygula(); return; }
            if (gS > 0)
            {
                if (!GirisBekle) gT += dt; GirisUygula(); mSaat += dt; if (gT >= gS) gS = -1;
            }
            else if (dt > 0)
            {
                mSaat += dt;
                mPos = Vector3.SmoothDamp(mPos, mPosH, ref mPosV, MENU_YUMUS, Mathf.Infinity, dt);
                mBak = Vector3.SmoothDamp(mBak, mBakH, ref mBakV, MENU_YUMUS, Mathf.Infinity, dt);
                mFov = Mathf.SmoothDamp(mFov, mFovH, ref mFovV, MENU_YUMUS, Mathf.Infinity, dt);
            }
            MenuUygula();
        }

        void MenuUygula()
        {
            Vector3 p = mPos, ileriY = mBak - mPos; if (ileriY.sqrMagnitude < 1e-6f) ileriY = Vector3.forward;
            if (!mAzalt)
            {
                Vector3 sag = Vector3.Cross(Vector3.up, ileriY).normalized;
                p += sag * (Mathf.Sin(mSaat * .70f) * MENU_SOLUK_X) + Vector3.up * (Mathf.Sin(mSaat * .52f + 1.3f) * MENU_SOLUK_Y);
            }
            cam.fieldOfView = mFov;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(mBak - p, Vector3.up));
        }

        // CI ekran turu günlüğü için kısa durum satırı (yalnız teşhis; ayırma yapar).
        public string Tani()
        {
            if (menuMod) return "kamera menu fov " + mFov.ToString("0") + " poz " + mPos.ToString("F2") + (mAzalt ? " azalt" : "");
            return "kamera kayma " + kayma.ToString("0.00") + " yaw " + yaw.ToString("0.0") + " ileri " + (ileri - koruma).ToString("0.00")
                + " egim " + egim.ToString("0.0") + " alcak " + alcak.ToString("0.00") + " sars " + kick.ToString("0.000")
                + " olcek " + sonOlcek.ToString("0.0") + (azalt ? " azalt" : "");
        }
    }
}
