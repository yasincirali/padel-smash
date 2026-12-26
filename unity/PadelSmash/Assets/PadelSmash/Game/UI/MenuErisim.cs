// Ekran okuyucu etiketleri (2026-12-26, tasarım şartnamesi; rehber E6 "erişim etiketi her basılabilir öğede"). UI Toolkit öğeleri
// VoiceOver ve TalkBack'e kendiliğinden görünmez; Unity 6'nın AccessibilityHierarchy'si elle doldurulur.
//  - Ekran okuyucu kapalıyken hiçbir iş yapılmaz (kare başı tek bool).
//  - Açıkken görünen katman yarım saniyede bir taranır; öğe listesi ya da yerleri değiştiyse ağaç yeniden kurulur.
//  - Basılabilir öğe (pk-bas) tek düğüm: adı + içindeki yazılar. Çift dokunuş öğenin kendi işini çalıştırır (Bagla ile aynı).
//  - Basılmayan yazılar metin düğümü. Maç sırasında yalnız Duraklat düğmesi ve duraklatma katmanı okunur.
#if UNITY_6000_0_OR_NEWER
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        AccessibilityHierarchy erisim; string erisimImza = ""; float erisimT; bool erisimVar;
        readonly StringBuilder erisimSb = new StringBuilder(512); readonly List<VisualElement> erisimOge = new List<VisualElement>(64);

        void ErisimGuncelle()
        {
            if (!AssistiveSupport.isScreenReaderEnabled) { if (erisimVar) { erisimVar = false; erisimImza = ""; AssistiveSupport.activeHierarchy = null; } return; }
            if (Time.unscaledTime < erisimT) return; erisimT = Time.unscaledTime + .5f;
            erisimOge.Clear(); erisimSb.Clear();
            VisualElement katmanKok = root.Durum == GameRoot.EkranDurum.Mac ? (root.MacDurdu ? durPerde : durKatman)
                : root.Durum == GameRoot.EkranDurum.Sonuc ? sonucKatman : kariyerAcik ? kariyerKatman : govde;
            if (katmanKok == null) return;
            ErisimTopla(katmanKok);
            foreach (var e in erisimOge) { var b = e.worldBound; erisimSb.Append(ErisimAd(e)).Append(Mathf.RoundToInt(b.x)).Append(',').Append(Mathf.RoundToInt(b.y)).Append('|'); }
            string imza = erisimSb.ToString(); if (imza == erisimImza && erisimVar) return;
            bool ilk = !erisimVar; erisimImza = imza; erisimVar = true;
            erisim = new AccessibilityHierarchy();
            float olcek = Screen.width / Mathf.Max(1f, doc.rootVisualElement.layout.width);
            foreach (var e in erisimOge)
            {
                var n = erisim.AddNode(ErisimAd(e)); var b = e.worldBound;
                n.frame = new Rect(b.x * olcek, b.y * olcek, b.width * olcek, b.height * olcek); n.isActive = true;
                if (e is Label) { n.role = AccessibilityRole.StaticText; continue; }
                bool anahtar = e.ClassListContains("pk-anahtar-satir");
                n.role = anahtar ? AccessibilityRole.Toggle : AccessibilityRole.Button;
                if (anahtar) n.value = e.ClassListContains("pk-acik") ? "Açık" : "Kapalı";
                if (e.ClassListContains("pk-sekme--secili") || e.ClassListContains("pk-segment--secili") || e.ClassListContains("pk-esya--secili") || e.ClassListContains("pk-set--secili") || e.ClassListContains("pk-kolon--secili")) n.state = AccessibilityState.Selected;
                else if (e.ClassListContains("pk-basilmaz")) n.state = AccessibilityState.Disabled;
                var hedef = e; n.selected += () => { var is_ = hedef.userData as Basilir; if (is_ == null) return false; is_.Is(); erisimT = 0; return true; };
            }
            AssistiveSupport.activeHierarchy = erisim;
            if (ilk) AssistiveSupport.notificationDispatcher.SendScreenChanged(null); else AssistiveSupport.notificationDispatcher.SendLayoutChanged(null);
        }

        void ErisimTopla(VisualElement e)
        {
            if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return;
            var b = e.worldBound; float pw = doc.rootVisualElement.layout.width;
            if (e.childCount == 0 && (b.width <= 0 || b.height <= 0)) return;
            if (b.width > 0 && (b.xMin >= pw - 1 || b.xMax <= 1) && e != serit) return;   // yandaki sayfa
            if (e.ClassListContains("pk-bas") || e.ClassListContains("pk-basilmaz")) { erisimOge.Add(e); return; }
            var l = e as Label; if (l != null) { if (!string.IsNullOrEmpty(l.text)) erisimOge.Add(e); return; }
            for (int i = 0; i < e.childCount; i++) ErisimTopla(e[i]);
        }

        // Görünen yazılar adı zaten söylüyorsa yalnız onlar okunur; yoksa ad başa gelir ("Geri", "Bugün: Görevler 1 / 3").
        static string ErisimAd(VisualElement e)
        {
            var l = e as Label; if (l != null) return l.text;
            string yazi = "";
            e.Query<Label>().ForEach(x => { if (!string.IsNullOrEmpty(x.text)) yazi += (yazi.Length > 0 ? ", " : "") + x.text; });
            string ad = e.name ?? ""; if (ad.StartsWith("sekme_")) ad = "";
            if (e.ClassListContains("pk-anahtar-satir")) return ad;
            if (ad.Length == 0) return yazi; if (yazi.Length == 0) return ad;
            return yazi.StartsWith(ad) ? yazi : ad + ": " + yazi;
        }
    }
}
#else
namespace PadelSmash.Game { public partial class MenuKok { void ErisimGuncelle() { } } }
#endif
