# Fabrique les effets en GIF 32x8 ; la couleur 1 de la palette est remplacee par l'appli
import math,colorsys,io,base64,json
from PIL import Image
def gif(n,ms,f,pal):
    # une seule palette pour toutes les images : changer sa couleur 1 les change toutes
    bits=1 if len(pal)==6 else 5; q=bytes(pal).ljust(3<<bits,b'\0')[:3<<bits]
    o=b'GIF89a'+bytes([32,0,8,0,0x80|(bits-1)*17,0,0])+q+b'\x21\xff\x0bNETSCAPE2.0\x03\x01\0\0\0'
    for i in range(n):
        im=Image.new('P',(32,8)); im.putpalette(pal); im.putdata([f(i,x,y) for y in range(8) for x in range(32)]); t=io.BytesIO(); im.save(t,'GIF',optimize=False); b=t.getvalue()
        k=13+(3*(2<<(b[10]&7)) if b[10]&128 else 0)
        while b[k]!=0x2c:
            k+=2
            while b[k]: k+=b[k]+1
            k+=1
        o+=b'\x21\xf9\x04\x04'+bytes([ms//10,0,0,0])+b[k:k+9]+b'\0'+b[k+10+(3*(2<<(b[k+9]&7)) if b[k+9]&128 else 0):].rstrip(b';')
    o+=b';'; assert len(o)<5800,len(o); return base64.b64encode(o).decode()
P=[0,0,0,255,255,255]
def ch(n,x,y):
    p=x if y==0 else 31+y if x==31 else 69-x if y==7 else 77-y if x==0 else -1
    return int(p>=0 and (p-n)%13<6)
H=([0,54,127,127,62,28,8,0],[0,0,20,62,28,8,0,0])
E={'Flash':gif(2,250,lambda n,x,y:1-n,P),'Arc-en-ciel':gif(16,80,lambda n,x,y:(x+y-2*n)%32,[int(255*c) for h in range(32) for c in colorsys.hsv_to_rgb(h/32,1,1)]),
'Chenille':gif(13,60,ch,P),'Vague':gif(20,60,lambda n,x,y:int(abs(3.5+3*math.sin((x+n)*math.pi/10)-y)<1.3),P),'Cœurs':gif(2,300,lambda n,x,y:H[n][y]>>(x%8)&1,[0,0,0,255,77,141])}
open('android/assets/effets.js','w',encoding='utf8').write('const EFFETS='+json.dumps(E,ensure_ascii=False)+';\n'); print({k:len(v) for k,v in E.items()})
