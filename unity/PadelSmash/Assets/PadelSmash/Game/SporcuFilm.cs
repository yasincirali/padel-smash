// Film pozları (tur 5b, Core/MacFilm.cs): raket tokuşturma, kollar havada, baş önde. Klip hattında padel sevinci yok (yalnız "jump"
// ve "yorgun"); burada mevcut klibin üstüne iki kemikli kol IK'sı yazılır: omuz → dirsek → bilek, dirsek hep dışa ve hafif arkaya
// bükülür, kol boyu %96'da kırpılır (aşırı gerilmez), bilek rakete en çok BILEK_MAX döner. Yani poz hep insan sınırında.
// Ciz'den SONRA çağrılır; Ciz her karede klibi yeniden örneklediği için ek dönüşler birikmez. Karede tahsisat yok.
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class SporcuView
    {
        const float BILEK_MAX = 45f, KOL_ACIK = .3f;   // kollar havadayken yana açılma (kol boyu oranı)
        readonly Transform[] kol = new Transform[6]; bool kolArandi, kolVar;   // [sol üst kol, ön kol, el, sağ üst kol, ön kol, el]
        // Film sürerken maçın kendi sayı sevinci (tek kişilik "jump") oynamaz.
        [System.NonSerialized] public bool FilmModu;

        void KolBul()
        {
            kolArandi = true; if (model == null) return;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                switch (t.name.ToLowerInvariant())
                {
                    case "upperarm_l": kol[0] = t; break; case "lowerarm_l": kol[1] = t; break; case "hand_l": kol[2] = t; break;
                    case "upperarm_r": kol[3] = t; break; case "lowerarm_r": kol[4] = t; break; case "hand_r": kol[5] = t; break;
                }
            kolVar = true; for (int j = 0; j < 6; j++) kolVar &= kol[j] != null;
        }

        // yonW: gövdenin film dönüşünün payı (yürürken 0: gövdeyi ayak işi çevirir). tokus: raketlerin buluşacağı dünya noktası.
        public void FilmPoz(FilmSporcu p, float yonW, Vector3 tokusYer, float sure)
        {
            if (anim == null || yon == null) return;
            if (!kolArandi) KolBul();
            yon.localRotation = Quaternion.Euler(0, yonTaban + Mathf.LerpAngle(donus + nisan + temasDon, p.yon, yonW), 0);
            if (p.zipla > 0) { transform.localPosition += Vector3.up * p.zipla; if (golge != null) golge.localPosition = new Vector3(0, .012f - kayma.y - p.zipla, 0); }
            if (p.bas > .01f && durum.ContainsKey("yorgun")) Ornekle("yorgun", Mathf.Repeat(sure / 2.2f, 1f) * Uzunluk("yorgun"), null, 0, 1);
            if (!kolVar) return;
            if (p.kollar > .001f)
            {
                float pompa = Mathf.Sin(sure * 9f) * .05f;   // kollar donuk durmasın
                KolUzat(0, -1, p.kollar, pompa); KolUzat(3, 1, p.kollar, -pompa);
            }
            if (p.tokus > .001f && raketKafa != null)
            {
                Transform om = kol[3], di = kol[4], el = kol[5]; Vector3 el0 = el.position, u = (tokusYer - om.position).normalized;
                Vector3 hedef = tokusYer - u * (raketKafa.position - el0).magnitude, kutup = yon.right * .7f - Vector3.up - yon.forward * .2f;
                for (int k = 0; k < 2; k++)
                {   // iki tur: ikinci tur bileğin çevirdiği raketin kalan farkını kapatır
                    IK(om, di, el, Vector3.Lerp(el0, hedef, p.tokus), kutup); BilekDon(el, u, p.tokus);
                    hedef += tokusYer - raketKafa.position; if (p.tokus < .98f) break;
                }
            }
        }

        // j: kolun dizideki başı; yan: −1 sol, +1 sağ. Hedef: omuzun üstü ve biraz dışı.
        void KolUzat(int j, float yan, float w, float ek)
        {
            Transform om = kol[j], di = kol[j + 1], el = kol[j + 2]; float L = (di.position - om.position).magnitude + (el.position - di.position).magnitude;
            Vector3 yukari = Vector3.up * .9f + yon.right * (yan * KOL_ACIK) + yon.forward * .12f;
            Vector3 hedef = om.position + yukari.normalized * (L * (.94f + ek));
            // Yol gövdenin önünden ve dışından geçsin (el göğsün içinden kestirmesin): ara karelerde hedef dışa kabarır.
            Vector3 ara = Vector3.Lerp(el.position, hedef, w) + (yon.right * yan * .6f + yon.forward * .4f) * (L * .5f * Mathf.Sin(w * Mathf.PI));
            IK(om, di, el, ara, yon.right * yan - yon.forward * .35f);
            if (j == 3 && raketKafa != null) BilekDon(el, (Vector3.up + yon.right * .25f).normalized, w);
        }

        void BilekDon(Transform el, Vector3 hedefYon, float w)
        {
            Vector3 r = raketKafa.position - el.position; if (r.sqrMagnitude < 1e-6f) return;
            el.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(r, hedefYon), BILEK_MAX * w) * el.rotation;
        }
    }
}
