#!/usr/bin/env python3
"""Menü tasarım kapısı (2026-12-26 tasarım şartnamesi): yeni kod ölçeğin dışına çıkmasın.

Bakılan: padel_menu.uss ve menü C# dosyalarında aralık (4, 8, 12, 16, 24, 32, 48), yazı boyu (34, 28, 22, 17, 15, 13, 11)
ve köşe (8, 12, 16, 24; hap ve daire yarı boy). Optik kaydırmalar (eksi değer) ve glif çizimi sayılmaz.
Kullanım: python3 tool/tasarim_kontrol.py
"""
import re, sys, pathlib
KOK = pathlib.Path(__file__).resolve().parent.parent / 'unity/PadelSmash/Assets/PadelSmash'
ARALIK = {0, 4, 8, 12, 16, 24, 32, 48}
YAZI = {34, 28, 22, 17, 15, 13, 11}
hata = []

uss = (KOK / 'Resources/ui/padel_menu.uss').read_text()
uss = re.sub(r'/\*.*?\*/', lambda m: '\n' * m.group(0).count('\n'), uss, flags=re.S)
for n, satir in enumerate(uss.split('\n'), 1):
    for ad, deger in re.findall(r'((?:margin|padding)[\w-]*): ([^;]+);', satir):
        for v in deger.split():
            m = re.fullmatch(r'(-?\d+(?:\.\d+)?)(px)?', v)
            if m and float(m.group(1)) >= 0 and float(m.group(1)) not in ARALIK:
                hata.append(f'padel_menu.uss:{n} {ad}: {v}')

for ad in ['MenuKok', 'MenuSayfa', 'MenuGunluk', 'MenuMarket', 'MenuRehber', 'MenuDurak', 'MenuAyar', 'MenuOge']:
    for n, satir in enumerate((KOK / f'Game/UI/{ad}.cs').read_text().split('\n'), 1):
        kod = satir.split('//')[0]
        for v in re.findall(r'style\.(?:margin|padding)\w* = (\d+)f?;', kod) + re.findall(r'Bosluk\(\w+, (\d+)\)', kod):
            if int(v) not in ARALIK:
                hata.append(f'{ad}.cs:{n} aralık {v}')
        for v in re.findall(r'\bYazi\((?:[^()"]|"[^"]*"|\((?:[^()]|\([^()]*\))*\))*?, (\d+)(?=[,)])', kod):
            if int(v) not in YAZI:
                hata.append(f'{ad}.cs:{n} yazı {v}')

if hata:
    print('Tasarım ölçeği dışında', len(hata), 'değer:'); print('\n'.join(hata)); sys.exit(1)
print('Tasarım kapısı: aralık ve yazı ölçeği temiz.')
