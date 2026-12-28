// Servis görünümü (tur 5g, 2026-12-28). Ekran turu: servis vuruşunda raket kafası topun 1,27 m önünde ve 0,4 m altındaydı; top servisçinin
// bacağının yanından kendi kendine kalkıyordu. İki düzeltme, yalnız görünüm (Core'un topu ve anı aynı):
//  1) Klip temas karesi: raketin top yüksekliğine yaklaştığı ana kayar (p_servis'in kendi temas pozu 0,53 m'de, top 0,9 m'de),
//     ama raket sağ yandayken: gövdenin önünden geçince top oyun kamerasında başın arkasında kalıyordu (r87).
//  2) Servisçi, raketi o anda topun üstüne gelecek kadar geride durur (gerçekte de çizginin gerisinde), vuruşla öne yürür.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class SporcuView
    {
        const float SERVIS_RAKET_Z = .92f, SERVIS_YAN_ENAZ = .5f, SERVIS_KAYMA_HIZ = 6f, SERVIS_KAYMA_V = 3f, SERVIS_TOP_YAN = .35f;   // Mac.ServisBirak: top gövdenin 0,35 m yanında
        bool svArandi, svKayma; float svDt; Vector2 svNokta;   // svNokta: o karede raket kafası (yan, ileri), gövde çerçevesi

        void ServisNokta()
        {
            svArandi = true; var n = KlipTemas.T[KlipTemas.T.Length - 1]; svNokta = new Vector2(n.yan, n.ileri); svDt = 0;
            if (anim == null || raketKafa == null || transform.parent == null || !durum.ContainsKey("p_servis")) return;
            float t0 = TemasT("p_servis");
            for (int k = 0; k <= 15; k++)
            {
                Ornekle("p_servis", t0 + k / 60f, null, 0, 1);
                Vector3 p = Quaternion.Inverse(yon.localRotation) * (transform.parent.InverseTransformPoint(raketKafa.position) - transform.localPosition);
                if (k > 0 && p.x < SERVIS_YAN_ENAZ) break;
                svDt = k / 60f; svNokta = new Vector2(p.x, p.z); if (p.y >= SERVIS_RAKET_Z) break;
            }
        }
        // Servis klibinin temas karesi (sn); öteki kliplerde ölçülen temas.
        float TemasS(string ad) { return TemasT(ad) + (ad == "p_servis" ? svDt : 0); }

        // Servisçinin gövdesinin topa göre kayması (dünya, yatay). Bekleyişte tam, vuruştan sonra takiple söner.
        bool ServisKaymasi(Mac mac, Sporcu s, int i, Vector3 kok0, out Vector3 h)
        {
            h = Vector3.zero; bool bekle = mac.faz == Faz.ServisBekle && i == mac.servisci, vur = s.sw > 0 && s.vurus == Vurus.Servis;
            if (!bekle && !vur) return false;
            float x = vur ? s.temasX : s.x + sagIsaret * SERVIS_TOP_YAN, y = vur ? s.temasY : s.y;
            h = Kit.W(x, y, 0) - (kok0 + yon.localRotation * new Vector3(svNokta.x, 0, svNokta.y)); h.y = 0;
            if (vur) h *= Smooth(s.sw * 1.6f);
            return true;
        }
    }
}
