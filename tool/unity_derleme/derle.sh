#!/usr/bin/env bash
# Unity'siz C# derleme kapısı (Birdie derle.sh kalıbı, 2026-12-08). Roslyn + Unity 2021.3 modül başvuru DLL'leri ile
# Core + Game derlenir. Unity 6 API farkından gelen bilinen hatalar derleme_taban.txt'de; listede olmayan her hata kırmızıdır.
# Editor klasörü derlenmez (UnityEditor DLL'i NuGet'te yok): oradaki hata ilk kez CI'daki gerçek Unity derlemesinde görünür.
# Kullanım: bash tool/unity_derleme/derle.sh   |   bash tool/unity_derleme/derle.sh --taban
set -euo pipefail
cd "$(dirname "$0")"
if [ ! -d ue_dll/lib/net35 ]; then
  curl -fsSL -o /tmp/ue.nupkg https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  rm -rf ue_dll && mkdir ue_dll && unzip -q /tmp/ue.nupkg "lib/*" -d ue_dll && chmod -R u+rwX,go+rX ue_dll
fi
{ echo '<Project><ItemGroup>'; for f in ue_dll/lib/net35/*.dll; do n=$(basename "$f" .dll); echo "<Reference Include=\"$n\"><HintPath>$PWD/$f</HintPath><Private>false</Private></Reference>"; done; echo '</ItemGroup></Project>'; } > ue_dll/basvuru.props
dotnet build -nologo -v q "-clp:NoSummary;ForceNoAlign" Derleme.csproj > /tmp/padel_derleme.log 2>&1 || true
{ grep -E ': error ' /tmp/padel_derleme.log || true; } | sed -E 's#^.*/Assets/PadelSmash/##; s/\([0-9]+,[0-9]+\)//; s/ \[[^]]*\]$//' | sort -u > /tmp/padel_derleme_hata.txt
if [ "${1:-}" = "--taban" ]; then cp /tmp/padel_derleme_hata.txt derleme_taban.txt; echo "taban: $(wc -l < derleme_taban.txt) satır"; exit 0; fi
touch derleme_taban.txt
yeni=$(comm -23 /tmp/padel_derleme_hata.txt <(sort -u derleme_taban.txt) || true)
if [ -n "$yeni" ]; then echo "Yeni derleme hatası:"; grep -E ': error ' /tmp/padel_derleme.log | sed -E 's#^.*/Assets/PadelSmash/##; s/ \[[^]]*\]$//' | sort -u; exit 1; fi
echo "Derleme kapısı: yeni hata yok ($(wc -l < /tmp/padel_derleme_hata.txt) bilinen)."
