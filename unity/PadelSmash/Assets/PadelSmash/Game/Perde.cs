// Geçiş perdesi (tur 5c): menüden maça ve maçtan menüye geçişte ekran lacivertte kısa bir an kararır; kort, dört sporcu ve kamera o
// karede kurulur. Eskiden kurulumun takılması (onlarca ms) ve kesme çıplak görünüyordu. Kapanma .13 sn, açılma .3 sn; hareketi azaltta
// aynı (kararma hareket değildir). Sürerken ikinci istek yok sayılır: düğmeye iki kez basmak iki maç kurmaz.
using UnityEngine;

namespace PadelSmash.Game
{
    public class Perde : MonoBehaviour
    {
        const float KAPAN = .13f, AC = .3f;
        static readonly Color RENK = new Color(.043f, .086f, .188f);
        System.Action is_; float t = -1; bool yapildi;
        public bool Suruyor { get { return t >= 0; } }

        public void Gec(System.Action a) { if (t >= 0) return; is_ = a; t = 0; yapildi = false; }

        void Update()
        {
            if (t < 0) return;
            if (!yapildi)
            {
                t += Zaman.Dt; if (t < KAPAN + .02f) return;   // tam kararmış en az bir kare çizilsin
                yapildi = true; t = KAPAN; var a = is_; is_ = null; if (a != null) a(); return;
            }
            t += Mathf.Min(Zaman.Dt, .034f);   // kurulum karesi uzun sürse de açılma atlanmasın
            if (t >= KAPAN + AC) t = -1;
        }
        void OnGUI()
        {
            if (t < 0 || Event.current.type != EventType.Repaint) return;
            GUI.depth = -50; float u = yapildi ? 1 - (t - KAPAN) / AC : t / KAPAN; u = Mathf.Clamp01(u);
            GUI.color = new Color(RENK.r, RENK.g, RENK.b, u * u * (3 - 2 * u)); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        }
    }
}
