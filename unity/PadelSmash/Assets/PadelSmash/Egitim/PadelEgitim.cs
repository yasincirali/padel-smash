// ML-Agents eğitim ortamı (2026-12-13, yasin "ml-agents ekleyelim ve rapor çıkarttıralım"; rapor
// /mnt/project-files/padel/arge/ml-agents.md). Yalnız PADEL_ML tanımıyla derlenir: tanımı ve com.unity.ml-agents paketini
// .github/workflows/ml-egitim.yml derleme anında ekler. Mağaza build'i ve ekran turu bu kodu görmez, paketi taşımaz.
//
// Ne öğrenilir: YZ'nin vuruş kararı (tür + hedef nokta), Mac.IBeyin kancasından. Konumlanma, zamanlama, hata payı, fizik ve
// kural Core'da aynen kalır; ajan hile yapamaz, yalnız daha iyi seçmeyi öğrenir. Dört sporcunun dördü de ajandır; iki takım
// (TeamId 0/1) POCA + self-play ile birbirine karşı oynar (SoccerTwos kalıbı). Ödül sayı başına: kazanan takım +1, kaybeden −1;
// her sayı bir grup bölümüdür (kredi ataması kısa kalsın).
//
// Adımlama elle: Academy.AutomaticSteppingEnabled = false. Bir YZ vurmak üzereyken Mac beyne sorar; o an ajan karar ister ve
// Academy.EnvironmentStep() Python'dan eylemi eşzamanlı alır (OnActionReceived), Sec aynı çağrıda döner. Böylece karar topun o
// anki durumuyla verilir, bir kare gecikmez. Maç saati Update'te kare başına çok adım ilerler (görüntü yok, -nographics).
#if PADEL_ML
using System;
using PadelSmash.Core;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace PadelSmash.Egitim
{
    public class PadelEgitim : MonoBehaviour, Mac.IBeyin
    {
        // Ajanın seçebildiği türler (Mac.YzSec'in kullandığı küme; Servis ve Blok kural yolunda kalır).
        public static readonly Vurus[] TURLER = { Vurus.Drive, Vurus.Sert, Vurus.Chiquita, Vurus.Globo, Vurus.Volea, Vurus.Dejada, Vurus.Bandeja, Vurus.Vibora, Vurus.Remate, Vurus.Bajada };
        public const int GOZLEM = 19;
        const float DT = 1f / 240, KARE_BUTCE = .025f;   // kare başına en çok 25 ms simülasyon (gerçek saat)

        Mac mac; readonly PadelAjan[] ajan = new PadelAjan[4]; readonly SimpleMultiAgentGroup[] grup = { new SimpleMultiAgentGroup(), new SimpleMultiAgentGroup() };
        uint tohum = 1; int sayi, mac_n; float t0;

        static bool Arg(string ad) { foreach (var a in Environment.GetCommandLineArgs()) if (a == ad) return true; return false; }
        public static bool Kipte { get { return Arg("-padelegitim") || Arg("-padelolcum"); } }

        // Ölçüm kipi (-padelolcum, 2026-12-13): Python yok. Eğitilmiş model (Resources/ml/Padel, iş derlemeden önce kopyalar) bir
        // takımı oynar, öbür takım kural YZ'si (beyin false döner). Taraf yanlılığı kalmasın diye maçların yarısında model taraf 0,
        // yarısında taraf 1. Sonuç günlüğe "PadelOlcum" satırlarıyla ve Application.persistentDataPath/olcum.txt'ye yazılır.
        bool olcum; int modelTaraf, sonVurus = -1; readonly int[] sayiK = new int[2]; int olcumMac, camSayi, ralliTop, olcumSayi; const int OLCUM_MAC = 200;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Kipte) new GameObject("PadelEgitim").AddComponent<PadelEgitim>(); }

        void Awake()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            Academy.Instance.AutomaticSteppingEnabled = false;
            olcum = Arg("-padelolcum"); Unity.InferenceEngine.ModelAsset model = null;
            if (olcum) { model = Resources.Load<Unity.InferenceEngine.ModelAsset>("ml/Padel"); Debug.Log("PadelOlcum: model " + (model != null ? "yüklendi" : "YOK")); }
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("ajan" + i); go.SetActive(false); go.transform.SetParent(transform, false);
                var bp = go.AddComponent<BehaviorParameters>();
                bp.BehaviorName = "Padel"; bp.TeamId = i < 2 ? 0 : 1;
                bp.BrainParameters.VectorObservationSize = GOZLEM;
                bp.BrainParameters.ActionSpec = new ActionSpec(2, new[] { TURLER.Length });
                if (olcum) { bp.Model = model; bp.BehaviorType = BehaviorType.InferenceOnly; }
                var a = go.AddComponent<PadelAjan>(); a.MaxStep = 0; a.kok = this; a.no = i; ajan[i] = a;
                go.SetActive(true);
                grup[bp.TeamId].RegisterAgent(a);
            }
            YeniMac();
            Debug.Log("PadelEgitim: hazır, iletişim " + Academy.Instance.IsCommunicatorOn);
        }

        void YeniMac()
        {
            mac = new Mac(new MacAyar { tohum = tohum++, insanBot = true, insanBeceri = .6f, ortakBeceri = .6f, rakipBeceri = .6f });
            mac.beyin = this; mac_n++;
        }

        void Update()
        {
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < KARE_BUTCE)
            {
                mac.Guncelle(DT);
                for (int e = 0; e < mac.olguN; e++)
                {
                    var o = mac.olgu[e];
                    if (olcum && o.tur == Ev.Cam) camSayi++;
                    if (olcum && o.tur == Ev.Vurus) sonVurus = mac.s[o.kim].taraf == modelTaraf ? Array.IndexOf(TURLER, o.vurus) : -1;
                    if (o.tur != Ev.Sayi || o.kim < 0 || o.kim > 1) continue;
                    if (olcum && o.kim == modelTaraf && sonVurus >= 0) bitiren[sonVurus]++;
                    if (olcum && o.kim == modelTaraf) neden[(int)o.neden]++;
                    if (olcum) { sayiK[o.kim == modelTaraf ? 0 : 1]++; ralliTop += (int)o.a; olcumSayi++; }
                    grup[o.kim].AddGroupReward(1f); grup[1 - o.kim].AddGroupReward(-1f);
                    grup[0].EndGroupEpisode(); grup[1].EndGroupEpisode();
                    sayi++;
                }
                mac.OlaylariBosalt();
                if (mac.faz == Faz.Bitti && olcum) { OlcumMacBitti(); if (olcumMac >= OLCUM_MAC) return; }
                if (mac.faz == Faz.Bitti) { YeniMac(); if (mac_n % 20 == 0) Debug.Log("PadelEgitim: maç " + mac_n + ", sayı " + sayi); }
            }
        }

        public bool Sec(Mac m, int i, bool saldir, out Vurus tur, out float tx, out float ty)
        {
            if (olcum && m.s[i].taraf != modelTaraf) { tur = Vurus.Yok; tx = ty = 0; return false; }   // kural YZ'si
            var a = ajan[i]; a.saldir = saldir; a.karar = false;
            a.RequestDecision(); Academy.Instance.EnvironmentStep();
            tur = Vurus.Yok; tx = ty = 0;
            if (!a.karar) return false;   // eylem gelmediyse (iletişim yok ve sezgisel kapalı) kural YZ'si seçer
            // Ajanın bakışı: kendi yarısı y < 0, sağ x > 0. Taraf 1 için 180° döndürülür.
            float don = m.s[i].taraf == 0 ? 1f : -1f;
            tur = TURLER[a.tur]; if (olcum) { secim[a.tur]++; hedefX += Mathf.Abs(Mathf.Clamp(a.cx, -1f, 1f)) * 4.5f; hedefY += 1.5f + (Mathf.Clamp(a.cy, -1f, 1f) + 1f) * .5f * 8.3f; hedefN++; }
            tx = don * Mathf.Clamp(a.cx, -1f, 1f) * 4.5f;
            ty = don * (1.5f + (Mathf.Clamp(a.cy, -1f, 1f) + 1f) * .5f * 8.3f);   // karşı yarıda fileden 1,5–9,8 m
            return true;
        }

        int macKazanModel; float hedefX, hedefY; int hedefN; readonly int[] neden = new int[32]; readonly int[] secim = new int[TURLER.Length], bitiren = new int[TURLER.Length];
        void OlcumMacBitti()
        {
            olcumMac++; if (mac.skor.MacKazanan == modelTaraf) macKazanModel++;
            if (olcumMac == OLCUM_MAC / 2) modelTaraf = 1;
            if (olcumMac % 20 == 0 || olcumMac >= OLCUM_MAC)
            {
                int top = sayiK[0] + sayiK[1];
                string r = "PadelOlcum: maç " + olcumMac + ", model maç kazandı %" + (100 * macKazanModel / olcumMac) + ", sayı %" + (top > 0 ? 100 * sayiK[0] / top : 0)
                    + " (" + sayiK[0] + "/" + top + "), sayı başı vuruş " + (olcumSayi > 0 ? (ralliTop / (float)olcumSayi).ToString("0.0") : "-")
                    + ", sayı başı cam " + (olcumSayi > 0 ? (camSayi / (float)olcumSayi).ToString("0.00") : "-");
                if (olcumMac >= OLCUM_MAC)
                {   // modelin tür seçimi ve sayıyı kazandıran son vuruşu (rakip hatası dahil): hangi açığı kullandığı buradan okunur
                    r += "\nPadelOlcum: seçim"; for (int k = 0; k < TURLER.Length; k++) r += " " + TURLER[k] + " " + secim[k];
                    r += "\nPadelOlcum: hedef ort |x| " + (hedefX / Mathf.Max(1, hedefN)).ToString("0.00") + " m, fileden derinlik " + (hedefY / Mathf.Max(1, hedefN)).ToString("0.00") + " m";
                    r += "\nPadelOlcum: modelin kazandığı sayının nedeni"; for (int k = 0; k < 16; k++) if (neden[k] > 0) r += " " + (Neden)k + " " + neden[k];
                    r += "\nPadelOlcum: kazandıran son vuruş"; for (int k = 0; k < TURLER.Length; k++) r += " " + TURLER[k] + " " + bitiren[k];
                }
                Debug.Log(r);
                if (olcumMac >= OLCUM_MAC) { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "olcum.txt"), r); Application.Quit(); }
            }
        }

        public bool Gecerli(Vurus t) { return mac.BolgedeGecerli(t); }

        public void Gozle(int i, bool saldir, VectorSensor v)
        {
            var m = mac; var b = m.s[i]; float d = b.taraf == 0 ? 1f : -1f; var t = m.top;
            v.AddObservation(d * t.x / 5f); v.AddObservation(d * t.y / 10f); v.AddObservation(t.z / 4f);
            v.AddObservation(d * t.vx / 20f); v.AddObservation(d * t.vy / 20f); v.AddObservation(t.vz / 20f);
            v.AddObservation(Mathf.Min(m.kural.sek, 2) * .5f); v.AddObservation(m.kural.duvarSonrasi ? 1f : 0f); v.AddObservation(saldir ? 1f : 0f);
            v.AddObservation(d * b.x / 5f); v.AddObservation(d * b.y / 10f);
            int o = i ^ 1; v.AddObservation(d * m.s[o].x / 5f); v.AddObservation(d * m.s[o].y / 10f);   // ortak (0↔1, 2↔3)
            int r0 = b.taraf == 0 ? 2 : 0;
            v.AddObservation(d * m.s[r0].x / 5f); v.AddObservation(d * m.s[r0].y / 10f);
            v.AddObservation(d * m.s[r0 + 1].x / 5f); v.AddObservation(d * m.s[r0 + 1].y / 10f);
            v.AddObservation(m.filede[b.taraf] ? 1f : 0f); v.AddObservation(m.filede[1 - b.taraf] ? 1f : 0f);
        }
    }

    public class PadelAjan : Agent
    {
        [NonSerialized] public PadelEgitim kok; [NonSerialized] public int no;
        [NonSerialized] public bool saldir, karar; [NonSerialized] public int tur; [NonSerialized] public float cx, cy;

        public override void CollectObservations(VectorSensor sensor) { kok.Gozle(no, saldir, sensor); }

        // Yalnız topun o anki yerinde vurulabilen türler seçilebilir (Mac.BolgedeGecerli; e4 eğitimi alçak topa smaç açığını buldu).
        public override void WriteDiscreteActionMask(IDiscreteActionMask m)
        {
            for (int k = 0; k < PadelEgitim.TURLER.Length; k++) m.SetActionEnabled(0, k, kok.Gecerli(PadelEgitim.TURLER[k]));
        }

        public override void OnActionReceived(ActionBuffers a)
        {
            tur = Mathf.Clamp(a.DiscreteActions[0], 0, PadelEgitim.TURLER.Length - 1);
            cx = a.ContinuousActions[0]; cy = a.ContinuousActions[1]; karar = true;
        }

        // Python bağlı değilken (yerel deneme): rastgele seçim. Eğitimde çağrılmaz.
        public override void Heuristic(in ActionBuffers a)
        {
            var d = a.DiscreteActions; d[0] = UnityEngine.Random.Range(0, PadelEgitim.TURLER.Length);
            var c = a.ContinuousActions; c[0] = UnityEngine.Random.Range(-1f, 1f); c[1] = UnityEngine.Random.Range(-1f, 1f);
        }
    }
}
#endif
