// Anında tekrar (tur 5e): maçın son saniyelerini sabit dizilere kaydeder ve kazanılan gösterişli sayıyı yakından, ağırlaştırarak oynatır.
// Kayıt GÖRÜNENİ kaydeder (çizilmiş kemik pozları ve top), benzetimi yeniden koşmaz: tekrar, oyuncunun gördüğünün aynısıdır.
// Maliyet: oyun sn'de 30 örnek, 4 sporcu × kemik dönüşü; diziler maç başında bir kez ayrılır, karede tahsisat yok. Benzetim tekrarda
// durur (Core yürümez), sayı arası sonra kaldığı yerden sürer. Hareketi azaltta tekrar yok.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class SporcuView
    {
        Transform[] tkKemik;
        void KemikBul()
        {
            var l = new System.Collections.Generic.List<Transform>();
            if (model != null) foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t != model && !t.name.Contains("__") && t.name != "padel_raket" && t.name != "raket_kafa_merkez") l.Add(t);
            tkKemik = l.ToArray();
        }
        public int KemikSayisi { get { if (tkKemik == null) KemikBul(); return tkKemik.Length; } }
        // [0] yon dönüşü, [1..] kemik dönüşleri; kok: gövdenin yeri, kalcaP: leğenin yerel yeri (zıplama ve çömelme orada).
        public void PozYaz(Quaternion[] q, int o, out Vector3 kok, out Vector3 kalcaP)
        {
            kok = transform.localPosition; kalcaP = kalca != null ? kalca.localPosition : Vector3.zero; if (yon == null) return;
            q[o] = yon.localRotation; for (int i = 0; i < tkKemik.Length; i++) q[o + 1 + i] = tkKemik[i].localRotation;
        }
        public void PozOku(Quaternion[] q, int a, int b, float u, Vector3 kok, Vector3 kalcaP)
        {
            transform.localPosition = kok; if (kalca != null) kalca.localPosition = kalcaP; if (yon == null) return;
            yon.localRotation = Quaternion.Slerp(q[a], q[b], u); for (int i = 0; i < tkKemik.Length; i++) tkKemik[i].localRotation = Quaternion.Slerp(q[a + 1 + i], q[b + 1 + i], u);
        }
    }

    public partial class GameRoot
    {
        const int TK_N = 128; const float TK_DT = 1f / 30f;
        readonly float[] tkSaat = new float[TK_N]; readonly Vector3[] tkTop = new Vector3[TK_N], tkTopV = new Vector3[TK_N], tkDonus = new Vector3[TK_N]; readonly bool[] tkDisari = new bool[TK_N];
        readonly Vector3[,] tkKok = new Vector3[4, TK_N], tkKalca = new Vector3[4, TK_N]; readonly Quaternion[][] tkPoz = new Quaternion[4][]; readonly int[] tkBoy = new int[4];
        readonly Top tkCiz = new Top(); int tkSon = -1, tkDolu, tkGosterilen; float tkGecen, tkBekle = -1, tkTemas, tkSimdi, tkBit, tkGercek; bool tekrarAcik; Vector3 tkBak, tkKam; string tkYazi = "";
        float kritikT = -1; int baskiNo = -1, baskiSimdi; float kalpT;
        public bool TekrarAcik { get { return tekrarAcik; } }
        float KritikZaman { get { return kritikT >= 0 && !Ayar.HareketAzalt ? TekrarKurgu.KritikHiz(kritikT) : 1f; } }

        void TekrarSifirla()
        {
            tkSon = -1; tkDolu = 0; tkGosterilen = 0; tkBekle = -1; tekrarAcik = false; kritikT = -1; baskiNo = -1; baskiSimdi = 0; kalpT = 0; tkGecen = 0;
            for (int i = 0; i < 4; i++) { tkBoy[i] = sporcuV[i].KemikSayisi + 1; if (tkPoz[i] == null || tkPoz[i].Length != tkBoy[i] * TK_N) tkPoz[i] = new Quaternion[tkBoy[i] * TK_N]; }
        }

        // Karede bir kez, sporcular çizildikten sonra.
        void TekrarKaydet(float sdt)
        {
            if (sdt <= 0 || mac.ayar.insanBot && !Tur || OgreticiAcik) return;
            tkGecen += sdt; if (tkGecen < TK_DT && tkSon >= 0) return; tkGecen = 0;
            int k = tkSon = (tkSon + 1) % TK_N; if (tkDolu < TK_N) tkDolu++;
            tkSaat[k] = mac.saat; Vector3 y = topV.Yer - Vector3.up * (Top.R * (TopView.OLCEK - 1f)); var t = mac.CizTop;
            tkTop[k] = new Vector3(y.x, y.z, y.y); tkTopV[k] = new Vector3(t.vx, t.vy, t.vz); tkDonus[k] = new Vector3(t.wx, t.wy, t.wz); tkDisari[k] = t.disarda;
            for (int i = 0; i < 4; i++) sporcuV[i].PozYaz(tkPoz[i], k * tkBoy[i], out tkKok[i, k], out tkKalca[i, k]);
        }

        // Sayı olayı: tekrar hak edildiyse sıraya koyar (son sekme de kaydolsun diye biraz bekler); kritik sayıda zaman ağırlaşır.
        void TekrarSayi(Olgu e)
        {
            if (mac.ayar.insanBot || OgreticiAcik) return;
            if (baskiSimdi >= 1 && baskiSimdi <= 6 && !mac.skor.MacBitti) kritikT = 0;   // maçın son sayısını film ağırlaştırır
            if (!Ayar.HareketAzalt && TekrarKurgu.Uygun(tkGosterilen, e.kim, mac.SonVuran, mac.s[0].vurus, e.odul, (int)e.a, mac.skor.MacBitti))
            { tkBekle = TekrarKurgu.SON; tkTemas = mac.saat - (1 - mac.s[0].sw) / 3.2f; tkYazi = e.odul != Odul.Yok ? "Tekrar · " + OdulYazi(e.odul) : mac.s[0].vurus == Vurus.Bajada ? "Tekrar · Bajada" : "Tekrar · " + Sayi((int)e.a) + " vuruşluk ralli"; if (mac.s[0].sw <= 0) tkTemas = mac.saat - .6f; }
        }

        // Kritik sayı öncesi: baskı rozeti görünürken servisi oyuncu atacaksa elde kalp atışı (iki hafif vuruş). Ses yok, zamanla sınır yok.
        void KritikGuncelle(float dt)
        {
            if (kritikT >= 0) { kritikT += dt; if (kritikT > TekrarKurgu.AGIR_SN) kritikT = -1; }
            if (mac.ayar.insanBot || OgreticiAcik) return;
            if (mac.faz == Faz.ServisBekle && baskiNo != mac.sayiNo) { baskiNo = mac.sayiNo; baskiSimdi = BaskiKod(); kalpT = .3f; kalpN = 0; }
            if (mac.faz != Faz.ServisBekle || baskiSimdi < 1 || baskiSimdi > 4 || kalpN >= 4) return;
            kalpT -= dt; if (kalpT <= 0) { kalpT = .95f; kalpN++; his.Kalp(); }
        }
        int kalpN;

        // true: bu karede tekrar çizildi, benzetim yürümedi.
        bool TekrarGuncelle(float dt)
        {
            if (!tekrarAcik)
            {
                if (tkBekle < 0 || FilmAcik) return false;
                tkBekle -= dt; if (tkBekle > 0) return false;
                tkBekle = -1; if (tkDolu < 30 || perde != null && perde.Suruyor) return false;
                float ilk = tkSaat[(tkSon - tkDolu + 1 + TK_N) % TK_N]; tkSimdi = Mathf.Max(ilk + .02f, tkTemas - TekrarKurgu.ONCE); tkBit = tkSaat[tkSon] - .01f; if (tkBit - tkSimdi < .5f) return false;
                if (perde != null) perde.Gec(TekrarBasla); else TekrarBasla();
                return false;
            }
            bool dokun = false; if (tkGercek > .3f) { dokun = Input.GetMouseButtonDown(0); for (int i = 0; i < Input.touchCount; i++) dokun |= Input.GetTouch(i).phase == TouchPhase.Began; }
            tkGercek += dt; tkSimdi += dt * TekrarKurgu.Hiz(tkSimdi - tkTemas);
            if (!tkKapaniyor && (dokun || tkSimdi >= tkBit || tkGercek > TekrarKurgu.EN_UZUN)) { tkKapaniyor = true; if (perde != null) perde.Gec(TekrarBitir); else { TekrarBitir(); return true; } }
            TekrarCiz(dt); return true;
        }
        bool tkKapaniyor;
        void TekrarBasla()
        {
            if (Durum != EkranDurum.Mac || FilmAcik) return;
            tekrarAcik = true; tkKapaniyor = false; tkGercek = 0; tkGosterilen++; his.TemasBirak(); temasAni.Bitir(); mesajT = 0; basili = false; iz.Clear(); izBitT = -1; if (gosterge.gameObject.activeSelf) gosterge.gameObject.SetActive(false);
            int k; float u; TekrarBul(tkTemas, out k, out u); Vector3 h = tkKok[0, k]; float x, y, z; TekrarKurgu.Kamera(h.x, h.z, out x, out y, out z); tkKam = new Vector3(x, y, z);
            TekrarBul(tkSimdi, out k, out u); tkBak = TekrarBakis(k, u); TekrarCiz(0);
        }
        void TekrarBitir()
        {
            tekrarAcik = false; if (Durum != EkranDurum.Mac) return;
            gosterge.gameObject.SetActive(true); kamera.MenuBitir(); mac.araT = Mathf.Max(mac.araT, .45f);   // servise dönmeden önce kort bir an okunsun
        }
        // Zamanın düştüğü örnek çifti: k ve k+1 (halka dizide), u ara pay.
        void TekrarBul(float s, out int k, out float u)
        {
            int ilk = (tkSon - tkDolu + 1 + TK_N) % TK_N; k = ilk; u = 0;
            for (int i = 0; i < tkDolu - 1; i++)
            {
                int a = (ilk + i) % TK_N, b = (a + 1) % TK_N; k = a;
                if (tkSaat[b] >= s) { u = Mathf.Clamp01((s - tkSaat[a]) / Mathf.Max(1e-4f, tkSaat[b] - tkSaat[a])); return; }
            }
            u = 1;
        }
        Vector3 TekrarBakis(int k, float u)
        {   // temasa kadar vuran ile top arası, sonra top; bakış yüksekliği sınırlı ki yüksek topta kort kaybolmasın
            Vector3 t = Vector3.Lerp(tkTop[k], tkTop[(k + 1) % TK_N], u), top = new Vector3(t.x, Mathf.Clamp(t.z, .4f, 3.2f), t.y); Vector3 h = tkKok[0, k] + Vector3.up * 1.5f;
            float w = Mathf.Clamp01((tkSimdi - tkTemas + .1f) / .35f); return Vector3.Lerp(Vector3.Lerp(top, h, .6f), Vector3.Lerp(top, h, .12f), w);
        }
        void TekrarCiz(float dt)
        {
            int k; float u; TekrarBul(tkSimdi, out k, out u); int b = (k + 1) % TK_N;
            for (int i = 0; i < 4; i++) sporcuV[i].PozOku(tkPoz[i], k * tkBoy[i], b * tkBoy[i], u, Vector3.Lerp(tkKok[i, k], tkKok[i, b], u), Vector3.Lerp(tkKalca[i, k], tkKalca[i, b], u));
            Vector3 t = Vector3.Lerp(tkTop[k], tkTop[b], u), v = tkTopV[k], w = tkDonus[k]; tkCiz.x = tkCiz.onX = t.x; tkCiz.y = tkCiz.onY = t.y; tkCiz.z = tkCiz.onZ = t.z; tkCiz.vx = v.x; tkCiz.vy = v.y; tkCiz.vz = v.z;
            tkCiz.wx = w.x; tkCiz.wy = w.y; tkCiz.wz = w.z; tkCiz.disarda = tkDisari[k]; tkCiz.zamanK = TekrarKurgu.Hiz(tkSimdi - tkTemas); topV.Ciz(tkCiz);
            tkBak = Vector3.Lerp(TekrarBakis(k, u), tkBak, Mathf.Exp(-dt * 7f));
            kamera.MenuPoz(tkKam, tkBak, 50f, true, true);
        }
        void TekrarYazi(float u) { Rect g = Screen.safeArea; Hap(Screen.height - g.yMax + 44 * u, tkYazi, hHap, u); }

        // Ekran turu: son 2 saniyeyi koşulsuz tekrar oynatır.
        public void TurTekrar() { tkTemas = mac.saat - .9f; tkSimdi = Mathf.Max(tkSaat[(tkSon - tkDolu + 1 + TK_N) % TK_N] + .02f, tkTemas - 1f); tkBit = tkSaat[tkSon] - .01f; tkYazi = "Tekrar"; TekrarBasla(); }
    }
}
