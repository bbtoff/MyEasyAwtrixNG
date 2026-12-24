from PIL import Image,ImageDraw
n=432; im=Image.new('RGB',(n,n),(22,24,44)); d=ImageDraw.Draw(im); L=["...........",".#.#.#.#.#.","...........",".rr.....oo.","rrrr...oooo","rrrrr.ooooo",".rrrrpoooo.","..rrppooo..","...rppoo...","....ppo....",".....p....."]
C={'#':(60,66,110),'r':(255,70,50),'o':(255,176,32),'p':(255,90,157),'.':(34,37,64)}
for y,l in enumerate(L):
    for x,c in enumerate(l): a=62+x*28; b=62+y*28; d.rounded_rectangle((a,b,a+23,b+23),5,fill=C[c])
im.save('android/res/drawable/icone.png')
