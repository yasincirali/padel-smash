# Klip başına raket temas noktası (2026-12-12, tur-2 B1/B2; yasin "raket topa değsin"): Unity'ye giden FBX'i (Resources/karakter/
# oyuncak.fbx) bpy ile açar, her vuruş klibinin temas karesinde (json hitK) EKRANDAKİ padel raketinin kafa merkezinin model
# kökünden yüksekliğini, sağa ve ileri uzaklığını ölçer. Tahmin yok: ekrandaki figürün aynı ağı, aynı karesi.
# Ekrandaki raket FBX'in badminton raketi değildir: SporcuView.RaketKur onu gizler, ekseni (sap sınır merkezi → kafa sınır merkezi)
# ölçüp padel raketini sap merkezinden −0,06 m geride kurar, ağ 1,15 × BUYUT ölçekli, kafa merkezi ağda z 0,335 (PadelRaket.CZ).
# Yani temas noktası = sap merkezi + eksen × (−0,06 + 0,335 × 1,495) = sap + eksen × 0,441 m. (FBX badminton kafası elden 1,31 m
# uzakta: onu ölçmek temas yüksekliğini 0,5–1 m yanlış verirdi; ilk deneme öyleydi.)
# Gövde çerçevesi idle pozundan (Unity SporcuView.Kur ile aynı kural: sağ = sağ omuz − sol omuz, yukarı = baş, ileri ikisine dik).
# Çıktı metre cinsinden ve EKRAN ölçeğinde (× OLCEK 1,75 × BUYUT 1,3): Resources/karakter/oyuncak_temas.json.
# Core'daki kopya (Mac.KLIP_TEMAS) bu dosyayla core_test "klip" satırında karşılaştırılır; klip değişince betik yeniden koşulur:
#   python3 -I tool/karakter/raket_temas.py -- unity/PadelSmash/Assets/PadelSmash/Resources/karakter
import bpy, sys, os, json
from mathutils import Vector
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
KLASOR = args[0] if args else 'unity/PadelSmash/Assets/PadelSmash/Resources/karakter'
OLCEK, BUYUT = 1.75, 1.3   # Game/SporcuView sabitleri
meta = json.load(open(os.path.join(KLASOR, 'oyuncak_clips.json'), encoding='utf-8'))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(KLASOR, 'oyuncak.fbx'))
sc = bpy.context.scene
kok = bpy.data.objects['oyuncak']; ao = bpy.data.objects['oy_isk']; kafa = bpy.data.objects['raket_kafa__cerceve']; sap = bpy.data.objects['raket_sap__grip']
PADEL_KAFA = -.06 + .335 * 1.15 * BUYUT   # RaketKur + PadelRaket: sap merkezinden kafa merkezine (ekran metresi)
pb = ao.pose.bones
dg = bpy.context.evaluated_depsgraph_get()

def kare(f):
    sc.frame_set(f); bpy.context.view_layer.update()

def dunya(b): return ao.matrix_world @ pb[b].head

def merkez(o):
    ob = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    k = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    return sum(k, Vector()) / 8

def kafa_merkez():   # model biriminde; PADEL_KAFA ekran metresi olduğundan K'ya bölünür
    s, k = merkez(sap), merkez(kafa)
    return s + (k - s).normalized() * (PADEL_KAFA / (OLCEK * BUYUT))

klip = {c['name']: c for c in meta['clips']}
kare(klip['idle']['first'])
o0 = kok.matrix_world.translation.copy()
yukari = Vector((0, 0, 1))
sag = dunya('upperarm_r') - dunya('upperarm_l'); sag.z = 0; sag.normalize()
ileri = yukari.cross(sag); ileri.normalize()   # sağ el kuralı, Z yukarı: ileri = yukarı × sağ

K = OLCEK * BUYUT
cikti = {'olcek': K, 'not': 'raket kafası merkezi, model kökünden, ekran metresi; z yukarı, yan + sağ, ileri + gövdenin önü', 'klipler': {}}
for c in meta['clips']:
    if c.get('hitK') is None or c['poses'] < 2: continue
    f = c['first'] + (c['last'] - c['first']) * c['hitK'] / (c['poses'] - 1)
    kare(round(f))
    p = kafa_merkez() - o0
    cikti['klipler'][c['name']] = {'z': round(p.dot(yukari) * K, 3), 'yan': round(p.dot(sag) * K, 3), 'ileri': round(p.dot(ileri) * K, 3)}
yol = os.path.join(KLASOR, 'oyuncak_temas.json')
json.dump(cikti, open(yol, 'w', encoding='utf-8'), ensure_ascii=False, indent=1, sort_keys=True)
for ad, v in sorted(cikti['klipler'].items()): print(ad.ljust(14), 'z %.2f  yan %+.2f  ileri %+.2f' % (v['z'], v['yan'], v['ileri']))
print('yazıldı', yol)
