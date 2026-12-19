# Oyuncak 3B, koleksiyon oyuncağı geçişi (2026-12-11, yasin: "Anatomisi, ayakları, eklemleri önemli; amacımız skin almak
# olacağı için buna uygun da tasarımı gerçekleştir"; hedef /mnt/project-files/padel/marka/karakter_konsept_gpt.png).
# İlk konsept geçişi kıyafeti/renkleri tutturdu ama gövde ve yüz MakeHuman yetişkiniydi: uzun köşeli yüz, küçük badem göz,
# ince kol/bacak, küçük el. Bu modül İSKELETE DOKUNMADAN yalnız ağı değiştirir (oyuncak.py, ölçek ölçüldükten sonra, iskelet
# kurulmadan önce çağırır; J ve ten tepesi ölçümü bu adımdan önce donmuştur, kemik konumları birebir aynı kalır):
#  - Baş: MakeHuman başı silinir, yerine kendi yuvarlak oyuncak başımız (eşit açılı küp küre, süper elipsoit, çeneye doğru
#    daralan, yanak dolgun) + yuvarlak kulak + düğme burun. Yüz ayrı parçalar: iri koyu oval göz (beyaz dış kenar, üst kapak
#    çizgisi, ışık noktası), kalın açılı kaş, küçük gülüş. Hepsi baş kemiğine rijit (oyuncakta mimik yok, yasin 2026-10-23).
#  - Saç ve bant baş ile birlikte radyal bükülür (eski kafa derisinden yeni başa, yön başına oran tablosu): 16 saç biçimi de
#    yeni başa oturur, sonra deriden pay kadar dışarı itilir.
#  - Kol/bacak/boyun/parmak: kemik ekseni çevresinde kesitte kalınlaşma (kemik boyu ve eklem yeri aynı). Çarpanlar eklemde iki
#    komşu kemikte eşit: deri ağırlığıyla karışan bükülme eklemde yırtılmaz. Uyluk içe doğru az kalınlaşır (bacaklar
#    birbirine girmesin), baldır bileğe doğru incelir (çorap ayakkabı yakasından çıkmasın).
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
E=lambda k,d: float(os.environ.get(k,d))
def _ss(a,b,x):
    t=max(0.,min(1.,(x-a)/(b-a))) if b!=a else (1. if x>=a else 0.); return t*t*(3-2*t)

# ---------- baş biçimi ----------
class BasBicim:
    """süper elipsoit (n), yarı eksenler a (en), b (derinlik), hz (yükseklik); çeneye doğru daralır, ense yuvarlanır,
    yanak önde dolgun. R(d): merkezden d yönünde yüzeye uzaklık (ikiye bölme)."""
    def __init__(s,c,H,W,D):
        s.c=c; s.hz=H/2; s.a0=W/2; s.b0=D/2; s.H=H; s.W=W; s.n=E('BS_TOY_BASN','2.35')
    def ab(s,zn,dy):
        sc=_ss(0.,1.,-zn)
        a=s.a0*(1-E('BS_TOY_CENE','.20')*sc**1.6)*(1+E('BS_TOY_YANAK','.05')*math.exp(-((zn+.30)/.28)**2)*_ss(-.2,.4,dy/s.b0))
        b=s.b0*(1-.14*sc*_ss(0,-.5,dy/s.b0))*(1-.06*_ss(.2,1.,zn))   # ense yuvarlak, tepe hafif basık değil yuvarlak
        if dy>0: b=s.b0*(1-.10*sc**2)*(1-.04*_ss(.2,1.,zn))   # çene önde hafif geri
        return a,b
    def F(s,p):
        d=p-s.c; zn=d.z/s.hz; a,b=s.ab(zn,d.y); n=s.n
        return (abs(d.x/a)**n+abs(d.y/b)**n+abs(zn)**n)**(1/n)
    def R(s,d):
        d=d.normalized(); lo,hi=0.,s.H*1.2
        for _ in range(28):
            m=(lo+hi)/2
            if s.F(s.c+d*m)<1: lo=m
            else: hi=m
        return (lo+hi)/2
    def P(s,d): d=d.normalized(); return s.c+d*s.R(d)

def _kure_kup(N):
    """eşit açılı küp küre: birim yön listesi + dörtgenler"""
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=2.)
    bmesh.ops.subdivide_edges(bm,edges=bm.edges[:],cuts=N-1,use_grid_fill=True)
    for v in bm.verts:
        c=v.co.copy(); m=max(range(3),key=lambda i: abs(c[i]))
        for i in range(3):
            if i!=m: c[i]=math.tan(max(-1,min(1,c[i]))*math.pi/4)
        v.co=c.normalized()
    return bm

def _elipsoid(bm,c,ex,ey,ez,u=10,v=6):
    """eksenleri verilen elipsoit (ex,ey,ez: yarı eksen vektörleri)"""
    rows=[]
    for j in range(1,v):
        th=math.pi*j/v; row=[]
        for i in range(u):
            ph=2*math.pi*i/u; row.append(bm.verts.new(c+ex*(math.sin(th)*math.cos(ph))+ey*(math.sin(th)*math.sin(ph))+ez*math.cos(th)))
        rows.append(row)
    ust=bm.verts.new(c+ez); alt=bm.verts.new(c-ez); fs=[]
    for i in range(u): fs.append(bm.faces.new((ust,rows[0][i],rows[0][(i+1)%u])))
    for a,b in zip(rows,rows[1:]):
        for i in range(u): fs.append(bm.faces.new((a[i],b[i],b[(i+1)%u],a[(i+1)%u])))
    for i in range(u): fs.append(bm.faces.new((alt,rows[-1][(i+1)%u],rows[-1][i])))
    return fs

def _nesne(ad,bm,mat,tag,merkez=None):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    if merkez is not None:   # açık disk/şeritte yön belirsiz: yüz dışa (baş merkezinden uzağa) baksın (Unity tek yüzlü çizer)
        bm.normal_update()
        ters=[f for f in bm.faces if f.normal.dot(f.calc_center_median()-merkez)<0]
        if len(ters)>len(bm.faces)/2: bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
    me=bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    o=bpy.data.objects.new(ad,me); bpy.context.scene.collection.objects.link(o)
    me.materials.append(mat); o['tag']=tag
    for p in me.polygons: p.use_smooth=True
    return o

# ---------- yüz parçaları: yüzeye oturan diskler ve şeritler ----------
class Yuz:
    def __init__(s,B,bvh):
        s.B=B; s.bvh=bvh; s.H=B.H
    def nokta(s,x,z,yon=None):
        """önden (+y) ışınla yüzey noktası ve normali"""
        o=Vector((x,s.B.c.y+s.H*2,z)); h=s.bvh.ray_cast(o,Vector((0,-1,0)),s.H*4)
        return (h[0],h[1]) if h[0] is not None else (None,None)
    def oturt(s,q,n0,h):
        r=s.bvh.ray_cast(q+n0*s.H*.3,-n0,s.H*.8)
        if r[0] is None: return q+n0*h
        n=r[1] if r[1].dot(n0)>0 else -r[1]
        return r[0]+n*h
    def cerceve(s,n0):
        t1=(Vector((1,0,0))-n0*n0.x).normalized(); t2=t1.cross(n0).normalized(); return t1,t2
    def disk(s,P0,n0,rx,rz,h,ou=0.,ov=0.,seg=16,hal=2,bm=None,kirp=None):
        """elips disk (yüzeye oturtulmuş, h kadar dışarıda); kirp(u,v) False dönen köşeler kırpılır (göz kapağı)"""
        t1,t2=s.cerceve(n0); bm=bm or bmesh.new()
        mer=bm.verts.new(s.oturt(P0+t1*ou+t2*ov,n0,h)); halk=[]
        for k in range(1,hal+1):
            r=k/hal; row=[]
            for i in range(seg):
                a=2*math.pi*i/seg; u,v=math.cos(a)*rx*r,math.sin(a)*rz*r
                row.append(bm.verts.new(s.oturt(P0+t1*(ou+u)+t2*(ov+v),n0,h)))
            halk.append(row)
        for i in range(seg): bm.faces.new((mer,halk[0][i],halk[0][(i+1)%seg]))
        for a,b in zip(halk,halk[1:]):
            for i in range(seg): bm.faces.new((a[i],b[i],b[(i+1)%seg],a[(i+1)%seg]))
        return bm
    def serit(s,yol,gen,h0,h1,bm=None):
        """yüzeye oturan kabarık şerit (kaş, ağız): yol [(x,z)], gen [yarı genişlik]; taban h0, üst h1"""
        bm=bm or bmesh.new(); st=[]
        for i,((x,z),g) in enumerate(zip(yol,gen)):
            P,n=s.nokta(x,z)
            if P is None: continue
            j=min(i+1,len(yol)-1); k=max(i-1,0); tg=Vector((yol[j][0]-yol[k][0],0,yol[j][1]-yol[k][1])).normalized()
            dik=n.cross(tg).normalized()
            if dik.z<0: dik=-dik
            st.append([bm.verts.new(s.oturt(P+dik*g*sg,n,hh)) for sg,hh in ((1,h0),(-1,h0),(-1,h1),(1,h1))])
        # her istasyon: [üst taban, alt taban, alt üst, üst üst]
        for a,b in zip(st,st[1:]):
            for i in range(4): bm.faces.new((a[i],b[i],b[(i+1)%4],a[(i+1)%4]))
        bm.faces.new(st[0][::-1]); bm.faces.new(st[-1])
        return bm

# ---------- ana adım ----------
def bas_kur(govde,J,mats,saclar,bant,eski_yuz):
    """MakeHuman başını sil, oyuncak başını ve yüzü kur, saçı/bantı yeni başa bük. Döner (baş nesnesi, yüz nesneleri)"""
    me=govde.data; M=govde.matrix_world
    gi={g.index:g.name for g in govde.vertex_groups}
    def hw(v): return sum(g.weight for g in v.groups if gi[g.group]=='head')
    V=[M@v.co for v in me.vertices]; HW=[hw(v) for v in me.vertices]
    hv=[V[i] for i in range(len(V)) if HW[i]>.9]
    ey=J['eye.R____head']
    cene_z=min(p.z for p in hv if abs(p.x)<.04 and p.y>ey.y-.06)
    top=max(p.z for p in V); Hm=top-cene_z
    ymn,ymx=min(p.y for p in hv),max(p.y for p in hv); xmx=max(abs(p.x) for p in hv)
    H=Hm*E('BS_TOY_BASH','1.0'); W=H*E('BS_TOY_BASW','1.12'); D=H*E('BS_TOY_BASD','1.0')   # 3. geçiş: baş kemiği zaten 1,5; konseptte baş eninden geniş, yuvarlak (eski 1,17/.96/.93)
    cz=cene_z-E('BS_TOY_CENEIN','.012')*H+H/2   # çene biraz aşağı: yeni başın alt yuvarlağı eski çene ucunu örter
    c=Vector((0,(ymn+ymx)/2+E('BS_TOY_BASY','-.02')*H,cz))
    B=BasBicim(c,H,W,D)
    print('toy baş: eski boy',round(Hm,3),'en',round(2*xmx,3),'derinlik',round(ymx-ymn,3),'→ boy',round(H,3),'en',round(W,3),'derinlik',round(D,3))
    # --- eski kafa derisinin yön başına yarıçapı (saç bükmesi için): baş yüzleri, merkezden dışa ilk çıkış
    hf=[list(p.vertices) for p in me.polygons if min(HW[i] for i in p.vertices)>.5]
    bt=BVHTree.FromPolygons(V,hf)
    AZ=36; EL=19   # 10° adım, el -90..90
    tab=[[None]*AZ for _ in range(EL)]
    def yon(i,j): a=2*math.pi*j/AZ; e=math.radians(-90+10*i); return Vector((math.sin(a)*math.cos(e),math.cos(a)*math.cos(e),math.sin(e)))
    for i in range(EL):
        for j in range(AZ):
            d=yon(i,j); h=bt.ray_cast(c,d,H*1.5)
            if h[0] is not None: tab[i][j]=h[3]
    for _ in range(6):   # boşlukları doldur (göz/ağız açıklığı, boyun ağzı)
        for i in range(EL):
            for j in range(AZ):
                if tab[i][j] is None:
                    nb=[tab[ii][(j+dj)%AZ] for ii,dj in ((i-1,0),(i+1,0),(i,1),(i,-1)) if 0<=ii<EL and tab[ii][(j+dj)%AZ] is not None]
                    if nb: tab[i][j]=sum(nb)/len(nb)
    for i in range(EL):
        for j in range(AZ):
            if tab[i][j] is None: tab[i][j]=B.R(yon(i,j))
    for _ in range(3):   # yumuşat (sadeleştirilmiş ağın köşeleri)
        tab=[[(tab[i][j]*4+tab[max(i-1,0)][j]+tab[min(i+1,EL-1)][j]+tab[i][(j+1)%AZ]+tab[i][(j-1)%AZ])/8 for j in range(AZ)] for i in range(EL)]
    ktab=[[max(.85,min(E('BS_TOY_SACK','1.6'),B.R(yon(i,j))/tab[i][j])) for j in range(AZ)] for i in range(EL)]
    def ara(t,d):
        d=d.normalized(); e=math.degrees(math.asin(max(-1,min(1,d.z)))); a=math.degrees(math.atan2(d.x,d.y))%360
        fi=(e+90)/10; fj=a/10; i0=int(min(EL-2,max(0,math.floor(fi)))); j0=int(math.floor(fj))%AZ; ti=min(1,max(0,fi-i0)); tj=fj-math.floor(fj)
        q=lambda i,j: t[i][j%AZ]
        return (q(i0,j0)*(1-tj)+q(i0,j0+1)*tj)*(1-ti)+(q(i0+1,j0)*(1-tj)+q(i0+1,j0+1)*tj)*ti
    def buk(p):
        d=p-c; r=d.length
        if r<1e-6: return p
        Rm=ara(tab,d); k=ara(ktab,d); dn=d/r
        return c+dn*(r*k if r<=Rm else Rm*k+(r-Rm)*(1+(k-1)*.5))
    for o in list(saclar)+[bant]:
        Mo=o.matrix_world; Mi=Mo.inverted()
        for v in o.data.vertices: v.co=Mi@buk(Mo@v.co)
        o.data.update()
    # --- eski baş yüzleri silinir: baş ağırlığı yüksek olan ya da yeni başın içinde kalan
    bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    dl=bm.verts.layers.deform.active; hidx=next(k for k,v in gi.items() if v=='head')
    def bw(v): return v[dl].get(hidx,0.)
    sil=[]
    for f in bm.faces:
        ws=[bw(v) for v in f.verts]; cc=M@f.calc_center_median()
        if min(ws)>.6 or (sum(ws)/len(ws)>.15 and B.F(cc)<.97): sil.append(f)
    bmesh.ops.delete(bm,geom=sil,context='FACES')
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    # açıkta kalan sınır (başın dışında): yeni başa doğru çekilir (ensede/çene altında yarık kalmasın)
    acik=0
    for v in bm.verts:
        if not v.is_boundary: continue
        p=M@v.co
        nk=sum(w for gi_,w in v[dl].items() if gi.get(gi_) in ('head','neck_01'))
        if .995<B.F(p)<1.35 and nk>.2:   # yalnız baş silmesinin açtığı sınır (kol ağzı, paça, çorap altı da açık kenardır)
            acik+=1; d=p-c; q=c+d.normalized()*B.R(d)*.985; v.co=M.inverted()@(p+(q-p))
    bm.to_mesh(me); bm.free(); me.update()
    print('toy baş: silinen yüz',len(sil),'başa çekilen sınır köşesi',acik)
    for o in eski_yuz: bpy.data.objects.remove(o)
    # --- yeni baş
    N=int(E('BS_TOY_BASN_K','10')); bm=_kure_kup(N)
    for v in bm.verts: v.co=B.P(v.co)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bvh=BVHTree.FromBMesh(bm)
    # kulak: yanda, göz hizasının biraz altında, ortanın biraz gerisinde; yuvarlak, hafif öne açık
    for sx in (1,-1):
        # 3. geçiş: yüz aşağı inince kulak da göz hizasına iner ve büyür (konseptte iri, yuvarlak; -.16 → BS_TOY_KULAKZ, ×1,3)
        d=Vector((sx,-.10,E('BS_TOY_KULAKZ','-.28'))); P=B.P(d); kb=E('BS_TOY_KULAKB','1.3')
        loc,n,_,_=bvh.find_nearest(P); n=n if n.dot(Vector((sx,0,0)))>0 else -n
        ex=n*H*.045*kb; ey=Matrix.Rotation(-sx*.35,3,'Z')@Vector((0,1,0))*H*.075*kb; ez=Vector((0,0,1))*H*.095*kb
        _elipsoid(bm,P+n*H*.012,ex,ey,ez,u=10,v=6)
    # düğme burun
    Pn,nn=Yuz(B,bvh).nokta(0,c.z-B.hz*E('BS_TOY_BURUNZ','.42'))
    _elipsoid(bm,Pn-nn*H*.012,Vector((H*.048,0,0)),nn*H*.034,Vector((0,0,H*.036)),u=10,v=6)
    bas=_nesne('oy_bas',bm,mats['bas'],'bas')
    # --- yüz parçaları (önden ışınla yüzeye)
    Y=Yuz(B,bvh); yuz=[]; ex,ez=H*E('BS_TOY_GOZEN','.076'),H*E('BS_TOY_GOZBOY','.105')
    gx,gz=B.a0*E('BS_TOY_GOZX','.42'),c.z+B.hz*E('BS_TOY_GOZZ','-.20')   # 3. geçiş: konseptte yüz başın alt yarısında (göz -.05 → -.20, ağız -.49 → -.66, burun .27 → .42)
    for sx,ad in ((1,'L'),(-1,'R')):
        P0,n0=Y.nokta(sx*gx,gz)
        # beyaz: dış yana kayık (konseptte göz bebeği içe bakar, dışta ince beyaz)
        yuz.append(_nesne('oy_gozb'+ad,Y.disk(P0,n0,ex*1.06,ez*.90,H*.006,ou=sx*ex*.16,seg=16),mats['goz'],'goz',c))
        yuz.append(_nesne('oy_iris'+ad,Y.disk(P0,n0,ex*.86,ez,H*.011,ou=-sx*ex*.10,seg=16),mats['iris'],'iris',c))
        # üst kapak çizgisi: gözün üstünü düzleştiren koyu yay (konseptte kalın üst kirpik)
        yuz.append(_nesne('oy_kapak'+ad,Y.serit([(sx*gx+u*ex*1.12,gz+ez*(.80-.28*u*u)+(sx*u>.6)*ez*.06) for u in (-1,-.6,-.2,.2,.6,1)],
                                             [ez*w for w in (.07,.15,.19,.19,.15,.08)],H*.010,H*.017),mats['kirpik'],'kirpik',c))
        # ışık noktası: iki gözde aynı yanda (tek ışık)
        yuz.append(_nesne('oy_isik'+ad,Y.disk(P0,n0,ex*.26,ez*.22,H*.016,ou=-sx*ex*.10+ex*.30,ov=ez*.38,seg=10,hal=1),mats['isik'],'isik',c))
        # kaş: iç uç alçak ve kalın, dışa yükselir (kararlı bakış)
        ks=[(sx*(gx+(-.55+1.15*t)*ex*1.25),gz+ez*(1.38+.55*t-.12*t*t)) for t in (0,.2,.4,.6,.8,1)]
        yuz.append(_nesne('oy_kas'+ad,Y.serit(ks,[H*E('BS_TOY_KASK','.033')*w for w in (1.,1.,.95,.88,.78,.62)],H*.006,H*.022),mats['kas'],'kas',c))
    # gülüş: küçük, köşeleri yukarı kıvrık, hafif yana kayık (konseptteki yarım gülüş)
    mz=c.z+B.hz*E('BS_TOY_AGIZZ','-.66'); mw=B.a0*E('BS_TOY_AGIZEN','.20')
    ag=[(mw*u+mw*.08,mz+mw*(.20*u*u+.06*u)) for u in (-1,-.6,-.2,.2,.6,1)]
    yuz.append(_nesne('oy_agiz',Y.serit(ag,[H*w for w in (.006,.010,.011,.011,.010,.006)],H*.004,H*.010),mats['dudak'],'dudak',c))
    tri=lambda o: sum(len(p.vertices)-2 for p in o.data.polygons)
    print('toy baş: baş üçgen',tri(bas),'yüz üçgen',sum(tri(o) for o in yuz))
    return bas,yuz,B

def ite(objs,bas,pay,derin):
    """saç/bant köşelerini yeni baş derisinin en az pay dışına iter (derinden geçen tutam kökleri dokunulmaz). Döner sayı"""
    me=bas.data; Mb=bas.matrix_world; V=[Mb@v.co for v in me.vertices]
    T=BVHTree.FromPolygons(V,[list(p.vertices) for p in me.polygons]); n_=0
    c=sum(V,Vector())/len(V)
    for o in objs:
        Mo=o.matrix_world; Mi=Mo.inverted()
        for v in o.data.vertices:
            p=Mo@v.co; loc,n,_,_=T.find_nearest(p,derin*4)
            if loc is None: continue
            if n.dot(loc-c)<0: n=-n
            h=(p-loc).dot(n)
            if -derin<h<pay: v.co=Mi@(p+n*(pay-h)); n_+=1
        o.data.update()
    return n_

# ---------- kol/bacak kalınlığı ----------
def kalinlastir(objs,J,yedek=None):
    """kemik ekseni çevresinde kesit büyütme (eklem yeri aynı). objs: deri ağırlıklı nesneler; yedek: {nesne: kemik}
    ağırlıksız parçalar için tek kemik (bileklik)."""
    jh=lambda k: J[k+'____head']; jt=lambda k: J[k+'____tail']
    S={}   # kemik: (baş, uç, f(t, yan) -> çarpan, iç yan ekseni)
    KOL1,KOL2=E('BS_TOY_KOLUST','1.30'),E('BS_TOY_KOLDIR','1.34'); ONK=E('BS_TOY_ONKOL','1.36'); BIL=E('BS_TOY_BILEK','1.28')
    UY1,UY2=E('BS_TOY_UYLUK1','1.06'),E('BS_TOY_UYLUK2','1.15'); BA1,BA2,BA3=E('BS_TOY_BALDIR1','1.15'),E('BS_TOY_BALDIR2','1.30'),E('BS_TOY_BALDIR3','1.10')
    PAR=E('BS_TOY_PARMAK','1.8'); AVC=E('BS_TOY_AVUC','1.16'); BOY=E('BS_TOY_BOYUN','1.30')
    lin=lambda a,b: (lambda t: a+(b-a)*_ss(0,1,t))
    for k,m in (('r','R'),('l','L')):
        sg=1 if k=='r' else -1   # MakeHuman .R = +x
        S['upperarm_'+k]=(jh(f'upperarm01.{m}'),jh(f'lowerarm01.{m}'),lin(KOL1,KOL2),None)
        S['lowerarm_'+k]=(jh(f'lowerarm01.{m}'),jh(f'wrist.{m}'),lin(ONK,BIL),None)
        S['hand_'+k]=(jh(f'wrist.{m}'),jh(f'finger3-1.{m}'),lin(BIL*.92,AVC),None)
        for fi,fn in enumerate(('thumb','index','middle','ring','pinky')):
            for j in (1,2,3):
                f=PAR*(.93 if fn=='thumb' else 1.)
                S[f'{fn}_0{j}_{k}']=(jh(f'finger{fi+1}-{j}.{m}'),jt(f'finger{fi+1}-{j}.{m}'),(lambda t,f=f: f),None)
        S['thigh_'+k]=(jh(f'upperleg01.{m}'),jh(f'lowerleg01.{m}'),lin(UY1,UY2),Vector((-sg,0,0)))
        S['calf_'+k]=(jh(f'lowerleg01.{m}'),jh(f'foot.{m}'),(lambda t: BA1+(BA2-BA1)*_ss(0,.35,t)-(BA2-BA3)*_ss(.35,1.,t)),Vector((-sg,0,0)))
    S['neck_01']=(jh('neck01'),jh('head'),(lambda t: BOY),None)
    IC=E('BS_TOY_ICYAN','.45')   # uyluk/baldırın iç yanında kalınlaşmanın oranı
    def T(b,p):
        a,e,f,ic=S[b]; d=e-a; t=(p-a).dot(d)/d.length_squared; tc=max(0.,min(1.,t)); pr=a+d*tc; r=p-pr; s=f(tc)
        if ic is not None:
            w=_ss(-.3,.6,r.normalized().dot(ic)) if r.length>1e-6 else 0
            s=1+(s-1)*(1-(1-IC)*w)
        return pr+r*s
    for o in objs:
        Mo=o.matrix_world; Mi=Mo.inverted()
        if yedek and o in yedek:
            for v in o.data.vertices: v.co=Mi@T(yedek[o],Mo@v.co)
            o.data.update(); continue
        gi={g.index:g.name for g in o.vertex_groups}
        for v in o.data.vertices:
            p=Mo@v.co; q=p.copy()
            for g in v.groups:
                b=gi[g.group]
                if b in S and g.weight>0: q+= (T(b,p)-p)*g.weight
            v.co=Mi@q
        o.data.update()

def omuz_yumusat(govde,J,yaricap,tur=6):
    """omuz ve koltuk çevresini yumuşatır (konseptte yuvarlak omuz; kol ağzı bolluğu ve köprücük köşesi formada sivri omuz
    köşesi yapıyordu). Kıyafet sınırındaki ayrık köşeler (basamak köprüsü) yerinde kalır, açık kenar da."""
    me=govde.data; bm=bmesh.new(); bm.from_mesh(me); M=govde.matrix_world; Mi=M.inverted()
    om=[J['upperarm01.R____head'],J['upperarm01.L____head']]
    sec=[v for v in bm.verts if not v.is_boundary and min(((M@v.co)-o).length for o in om)<yaricap]
    for _ in range(tur):
        yeni={}
        for v in sec:
            nb=[e.other_vert(v) for e in v.link_edges]
            if not nb: continue
            w=1-_ss(.4*yaricap,yaricap,min(((M@v.co)-o).length for o in om))
            ort=sum((x.co for x in nb),Vector())/len(nb); yeni[v]=v.co+(ort-v.co)*.5*w
        for v,c in yeni.items(): v.co=c
    bm.to_mesh(me); bm.free(); me.update(); return len(sec)

def ayk_basik(ayks,taban,k,esik):
    """ayakkabı yüksekliği tabanın üstünde k ile basılır (taban altı ve taban kalınlığı aynı)"""
    for o in ayks:
        for v in o.data.vertices:
            if v.co.z>taban+esik: v.co.z=taban+esik+(v.co.z-taban-esik)*k
        o.data.update()

# ---------- sütun bacak (2026-12-11, 3. geçiş: oran turu) ----------
def sutun_bacak(govde,J,kapsam=('oy_ten','oy_corap')):
    """Konseptte bacak şortun altından çoraba dek düz, sağlam bir sütun (diz şişkinliği, baldır kası yok). MakeHuman bacağının
    kesiti kalça→ayak bileği ekseni çevresinde elips hedefe çekilir (yarıçap bacak boyunun oranı: konsept ön ve yan
    görünüşünden ölçüldü, ~0,118 L dizde → ~0,106 L bilekte). Yalnız ten ve çorap yüzlerine değen köşeler; şort paçası ve
    ayakkabı yakası çevresi yerinde kalır (ağırlık sınırdan iki halka içeri yumuşar). Eklem yerleri değişmez."""
    me=govde.data; M=govde.matrix_world; Mi=M.inverted()
    bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    dl=bm.verts.layers.deform.active; gi={g.index:g.name for g in govde.vertex_groups}
    adlar=[m.name if m else '' for m in me.materials]
    w={}
    for v in bm.verts:
        ms={adlar[f.material_index] for f in v.link_faces}
        w[v]=1. if ms and ms<=set(kapsam) else 0.
    for _ in range(2):   # sınırdan içeri yumuşak geçiş
        w2={}
        for v in bm.verts:
            if w[v]<=0: continue
            nb=[w[e.other_vert(v)] for e in v.link_edges]; w2[v]=min(w[v],(w[v]+sum(nb)/max(1,len(nb)))/2)
        w.update(w2)
    AX0,AX1=E('BS_TOY_BACAKR','.118'),E('BS_TOY_BACAKR_BILEK','.104'); AY=E('BS_TOY_BACAKD','1.04'); S=E('BS_TOY_SUTUN','.90')
    n_=0
    for k,m in (('r','R'),('l','L')):
        hp=J[f'upperleg01.{m}____head']; an=J[f'foot.{m}____head']; d=an-hp; L=d.length; dn=d/L
        ex=(Vector((1,0,0))-dn*dn.x).normalized(); ey=dn.cross(ex).normalized()
        for v in bm.verts:
            if w[v]<=0: continue
            bw=sum(x for gi_,x in v[dl].items() if gi.get(gi_,'').startswith(('thigh_'+k,'calf_'+k)))
            if bw<.5: continue
            p=M@v.co; t=(p-hp).dot(dn)/L
            if t<.25: continue
            c=hp+dn*(t*L); r=p-c; x,y=r.dot(ex),r.dot(ey); ro=math.hypot(x,y)
            if ro<1e-5: continue
            th=math.atan2(y,x); ax=L*(AX0+(AX1-AX0)*_ss(.55,1.,t)); ay=ax*AY
            rt=1/math.sqrt((math.cos(th)/ax)**2+(math.sin(th)/ay)**2)
            a=w[v]*S*(1-_ss(.90,.985,t))*_ss(.25,.40,t)*min(1.,bw)
            q=c+(r/ro)*(ro+(rt-ro)*a); v.co=Mi@q; n_+=1
    bm.to_mesh(me); bm.free(); me.update(); return n_

# ---------- konsept saçı (2026-12-11, 3. geçiş) ----------
def _cizgi_kisa(a,e):
    """saç çizgisinin yükseliği (derece) azimut a'da (0 ön, ±180 arka; |a| kullanılır): alında bandın altında, şakakta
    iner, kulak önünde küçük favori, kulak üstünde kalkar, ensede aşağı iner. Konsept ön/yan/arka görünüşünden."""
    a=abs(a)
    D=[(0,18),(38,14),(58,4),(70,-6),(76,-24),(86,-24),(92,8),(104,12),(122,4),(150,-26),(180,-34)]
    for (a0,e0),(a1,e1) in zip(D,D[1:]):
        if a<=a1: t=(a-a0)/(a1-a0); t=t*t*(3-2*t); return e0+(e1-e0)*t
    return D[-1][1]
def sac_kisa(B,o,bant):
    """Varsayılan saç (kisa) yeni oyuncak başının üstüne doğrudan kurulur (eskisi MakeHuman kafa derisinden kabuktu, yeni
    başa radyal bükülünce ense ve şakak çıplak kalıyor, 13 tutam diken gibi dikiliyordu). Konsept: yumuşak, yuvarlak bir
    kütle; üstte ve arkada kalın, yanlarda ince; az sayıda iri, sağ arkaya taranmış ve ucu kıvrık tutam; kulak önünde
    küçük favori; bandın altında saç ezilir. o: mevcut 'sac_kisa' nesnesi (ağı değişir; ad, etiket, malzeme, gruplar aynı)."""
    import oyuncak as O
    c,H=B.c,B.H; S=E('BS_TOY_SACKAL','1.')
    def ae(d): return math.degrees(math.atan2(d.x,d.y)),math.degrees(math.asin(max(-1,min(1,d.z))))
    def alan(d):
        a,e=ae(d); return e-_cizgi_kisa(a,e)   # >0: saçlı
    def kal(d):
        a,e=ae(d); u=_ss(-12,70,e); g=_ss(60,170,abs(a))
        t=H*S*(.036+E('BS_TOY_SACTEPE','.13')*u+.055*g*(1-.5*u))
        on=_ss(30,0,abs(a))*_ss(5,40,e)*(1-_ss(55,80,e)); t+=H*.04*on   # alın üstünde perçem kabarıklığı (konseptte bandın üstü dolgun)
        fv=_ss(66,74,abs(a))*(1-_ss(86,92,abs(a)))*_ss(14,-6,e); t=t*(1-.75*fv)   # favori ince
        # iri, sağ arkaya taranmış topaklar: tarama yönünde dalga (yumuşak, sivri değil)
        ar,er=math.radians(a),math.radians(e); dl=.55+.45*math.sin(4.2*ar+2.6*er+.8)*math.sin(2.1*er-1.7*ar)
        t*=1+E('BS_TOY_SACDALGA','.45')*u*(dl-.55)
        return t*_ss(0,9,alan(d))+H*.004
    bm=_kure_kup(int(E('BS_TOY_SACN','11')))
    O.kes(bm,list(bm.faces),lambda q: alan(q.normalized()))
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if alan(f.calc_center_median().normalized())<0],context='FACES')
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    for v in bm.verts: d=v.co.normalized(); v.co=c+d*(B.R(d)+kal(d))
    nk=len(bm.verts)
    # tutamlar (2. deneme: tüp tutamlar boynuz gibi dikiliyordu): kütlenin üstüne yatan iri, yassı elipsoit topaklar (konseptteki
    # yaprak gibi yuvarlak saç topakları); uzun ekseni tarama yönünde (sağ arka), kuyruğu hafif dışa kalkık. (azimut, yükseklik,
    # boy H, en H)
    # 3. deneme: 12 küçük topak diken gibi okunuyordu; 9 iri, yassı, kütleye gömülü topak (konseptte az ve büyük tutam)
    TT=[(-22,64,.40,.20),(28,66,.40,.20),(75,50,.36,.18),(-72,50,.36,.18),(125,36,.34,.17),(-125,34,.34,.17),(178,40,.36,.18),
        (-5,34,.30,.16),(40,28,.26,.14)]
    tara=Vector((-.25,-.90,.15)).normalized(); yz=Vector((0,0,1))
    for i,(a,e,Lh,wh) in enumerate(TT):
        d=Vector((math.sin(math.radians(a))*math.cos(math.radians(e)),math.cos(math.radians(a))*math.cos(math.radians(e)),math.sin(math.radians(e))))
        n=d; t=tara-n*tara.dot(n); t=t.normalized() if t.length>1e-3 else n.cross(yz).normalized()
        if abs(a)<50 and e<40: t=(Vector((-.45,.05,1))-n*Vector((-.45,.05,1)).dot(n)).normalized()   # alın üstü topaklar bandın üstünden yukarı-sola
        t=(t+n.cross(t)*(.25*math.sin(i*2.39))).normalized(); yan=n.cross(t).normalized()
        kk=math.radians(E('BS_TOY_TOPAKEGIM','0')); ex=(t*math.cos(kk)+n*math.sin(kk))*(H*Lh*S/2); ey=yan*(H*wh*S/2); ez=(n*math.cos(kk)-t*math.sin(kk))*(H*E('BS_TOY_TOPAKKAL','.065')*S)
        p=c+d*(B.R(d)+kal(d)*E('BS_TOY_TOPAKR','.74'))
        _elipsoid(bm,p,ex,ey,ez,u=8,v=5)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.normal_update()
    ters=[f for f in bm.faces if f.normal.dot(f.calc_center_median()-c)<0]
    if len(ters)>len(bm.faces)/2: bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
    me=bpy.data.meshes.new('sac_kisa'); bm.to_mesh(me); bm.free()
    # bandın altında ezilme: baş merkezinden bant iç yüzüne ışın; dışarıda kalan saç bant iç yüzünün 2 mm altına
    bv=[bant.matrix_world@v.co for v in bant.data.vertices]; bt=BVHTree.FromPolygons(bv,[list(p.vertices) for p in bant.data.polygons])
    ez=0
    for v in me.vertices:
        dd=v.co-c; L_=dd.length; h=bt.ray_cast(c,dd/L_,L_+H*.3)
        if h[0] is not None and h[3]-H*.012<L_: v.co=c+dd/L_*max(B.R(dd)+H*.004,h[3]-H*.012); ez+=1
    # UV: u azimut × 6 (tel deseni), v kalınlık oranı (kökte koyu, dışta açık; oyuncak_sac.png ortam gölgesi)
    ul=me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        az0=None
        for li in p.loop_indices:
            vi=me.loops[li].vertex_index; dd=me.vertices[vi].co-c; az=math.atan2(dd.x,-dd.y)
            if az0 is None: az0=az
            while az-az0>math.pi: az-=2*math.pi
            while az-az0<-math.pi: az+=2*math.pi
            h_=dd.length-B.R(dd); vv=.30+.66*_ss(0,H*.12,h_) if vi<nk else .55+.41*_ss(0,H*.10,h_)
            ul.data[li].uv=(az/(2*math.pi)*6+.5,vv)
    for p in me.polygons: p.use_smooth=True
    eski=o.data; mats=list(eski.materials); o.data=me
    for m in mats: me.materials.append(m)
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    o.vertex_groups.new(name='head').add(list(range(len(me.vertices))),1.,'REPLACE')   # oyuncak başı rijit: saç başla birlikte
    bpy.data.meshes.remove(eski); o['kabuk_n']=nk
    print('toy saç kisa: köşe',len(me.vertices),'üçgen',sum(len(p.vertices)-2 for p in me.polygons),'bant ezilen',ez)
    return o
def ayk_profil(ayks,J,taban,esik):
    """Konseptte ayakkabı alçak, uzun ve geniş: topuk yakası yüksek kalır, burun kutusu alçalır (eskisi her yerde aynı
    yükseklikte, önden kova gibi duruyordu); taban çevresi geniş, yaka dar. Taban altı ve taban kalınlığı aynı (zemin
    sözleşmesi)."""
    KB=E('BS_TOY_AYKBURUN','.62'); EN=E('BS_TOY_AYKTABANEN','.10')
    for o in ayks:
        me=o.data; Vs=[v.co for v in me.vertices]
        for k,sx in (('R',1),('L',-1)):
            vs=[v for v in me.vertices if v.co.x*sx>0]
            if not vs: continue
            an=J[f'foot.{k}____head']; y1=max(v.co.y for v in vs); y0=min(v.co.y for v in vs); xc=sum(v.co.x for v in vs)/len(vs)
            zt=max(v.co.z for v in vs)
            for v in vs:
                u=_ss(an.y,y1,v.co.y); h=v.co.z-taban-esik
                if h>0: v.co.z=taban+esik+h*(1-(1-KB)*u)
                hn=max(0.,min(1.,(v.co.z-taban)/max(1e-4,zt-taban)))
                v.co.x=xc+(v.co.x-xc)*(1+EN*(1-hn)-E('BS_TOY_AYKYAKA','.16')*hn*hn)
        me.update()

# ---------- kafa bandı yeni başta (2026-12-11, 3. geçiş) ----------
def bant_kur(B,o):
    """Bant yeni oyuncak başının yüzeyine doğrudan oturur (eskisi MakeHuman kafa derisinde kurulup radyal bükülüyordu: alçak
    konumda önde siper gibi dışarı taşıyordu). Konsept: kalın havlu bant, önde kaşın hemen üstünde, arkaya doğru alçalır;
    bandın altında saç ezilir. Kesit 6 noktalı yuvarlak dikdörtgen, n açı. o: mevcut 'oy_bant' nesnesi (ağı değişir)."""
    c,H=B.c,B.H; a=math.radians(E('BS_TOY_BANTEGIM','18')); nb=Vector((0,-math.sin(a),math.cos(a)))
    yuk=H*E('BS_TOY_BANTYUK','.24'); kal=H*E('BS_TOY_BANTKAL','.050'); alt=H*E('BS_TOY_BANTALT','.014')   # alt: bandın altındaki ezik saç
    on=H*E('BS_TOY_BANTON','.235')   # bant ortasının önde (alın) baş merkezinden yüksekliği
    cb=c+Vector((0,0,on-B.b0*math.tan(a)))
    ex=Vector((1,0,0)); ey=nb.cross(ex).normalized()
    prof=[(-.50,.05),(-.40,.80),(-.20,1.),(.20,1.),(.40,.80),(.50,.05)]
    def yuzey(p0,u):   # p0'dan u yönünde baş yüzeyine uzaklık (ikiye bölme)
        lo,hi=0.,H*1.5
        for _ in range(26):
            m=(lo+hi)/2
            if B.F(p0+u*m)<1: lo=m
            else: hi=m
        return lo
    n=int(E('BS_TOY_BANTN','24')); bm=bmesh.new(); hal=[]   # 24 dilim × 12 üçgen = 288 (bütçe 300)
    for i in range(n):
        f=2*math.pi*i/n; u=ex*math.sin(f)+ey*math.cos(f)   # f=0 önde
        row=[]
        for z,k in prof:
            p0=cb+nb*(yuk*z); r=yuzey(p0,u); row.append(bm.verts.new(p0+u*(r+alt+kal*k)))
        hal.append(row)
    m=len(prof)
    for i in range(n):
        A,Bv=hal[i],hal[(i+1)%n]
        for j in range(m-1): bm.faces.new((A[j],Bv[j],Bv[j+1],A[j+1]))
        bm.faces.new((A[-1],Bv[-1],Bv[0],A[0]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    me=bpy.data.meshes.new('oy_bant'); bm.to_mesh(me); bm.free()
    eski=o.data; mats=list(eski.materials); o.data=me
    for mt in mats: me.materials.append(mt)
    for p in me.polygons: p.use_smooth=True
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    o.vertex_groups.new(name='head').add(list(range(len(me.vertices))),1.,'REPLACE')
    bpy.data.meshes.remove(eski)
    print('toy bant: üçgen',sum(len(p.vertices)-2 for p in me.polygons))
    return o
def bant_ez(B,saclar,bant,eski=None):
    """her saç biçimi yeni bandın altında ezilir (baş merkezinden bant iç yüzüne ışın; dışarıda kalan saç köşesi iç yüzün
    altına). Gereken en büyük ezme BS_TOY_BANTSIK·H'yi aşan biçimde ezilmez ve bant o saçta gizlenir (eski sikistir kuralı,
    yeni başta). 3. geçiş (2026-12-11): yeni bant tombul başa oturduğu için ötekiler arkada ~.14H ezilir; eşik .16H, afro (.34H)
    dışarıda kalır. Eski kuralın uyumsuz dediği biçim (pompadur: kabarık ön perçem bandı iter) yine uyumsuz (eski ∧ yeni).
    Döner {id: uyum}"""
    c,H=B.c,B.H; bv=[bant.matrix_world@v.co for v in bant.data.vertices]
    bt=BVHTree.FromPolygons(bv,[list(p.vertices) for p in bant.data.polygons]); sik=H*E('BS_TOY_BANTSIK','.16'); out={}
    for sid,o in saclar.items():
        M=o.matrix_world; Mi=M.inverted(); plan=[]; enb=0.; nk=o.get('kabuk_n',len(o.data.vertices))
        for v in o.data.vertices:
            p=M@v.co; dd=p-c; L_=dd.length
            if L_<1e-6: continue
            h=bt.ray_cast(c,dd/L_,L_+H*.3)
            if h[0] is None: continue
            lim=h[3]-H*.010
            if L_>lim:
                if v.index>=nk and L_>h[3]+H*.02: continue   # ek parça bandın dışından sarkar (at kuyruğu): değmez
                enb=max(enb,L_-lim); plan.append((v,dd/L_,max(B.R(dd)+H*.003,lim)))
        ok=(enb<=sik or sid=='kisa') and (eski is None or bool(eski.get(sid,True)))
        if ok:
            for v,u,r in plan: v.co=Mi@(c+u*r)
        o.data.update(); out[sid]=ok
    return out
