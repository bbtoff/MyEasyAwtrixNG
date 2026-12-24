# Verifie que changer la couleur 1 change toutes les images de chaque effet
import json,base64,io,sys
from PIL import Image,ImageSequence
E=json.loads(open('android/assets/effets.js',encoding='utf8').read()[len('const EFFETS='):].rstrip().rstrip(';'))
for n,s in E.items():
    b=bytearray(base64.b64decode(s))
    if n in('Flash','Chenille','Vague'): b[16:19]=b'\x12\xab\x3f'
    F=[{tuple(c) for c in __import__('numpy').array(f.convert('RGB')).reshape(-1,3).tolist()} for f in ImageSequence.Iterator(Image.open(io.BytesIO(bytes(b))))]
    ok=n not in('Flash','Chenille','Vague') or set().union(*F)=={(0,0,0),(0x12,0xab,0x3f)}
    i=13+3*(2<<(b[10]&7)); print('OK   ' if ok else 'ECHEC',n,len(F),'images',len(b),'octets',Image.open(io.BytesIO(bytes(b))).info.get('duration'))
