# Черновая графика для страницы Google Play из спрайтов игры: иконка 512 и 1024, баннер 1024x500.
import glob, os, sys
from PIL import Image, ImageFilter
# Запуск из корня проекта: python docs/store/make_store_art.py
ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')).replace(os.sep, '/')
S=ROOT+'/Assets/Sprites/'
OUT=ROOT+'/docs/store/'
tiles=sorted(glob.glob(S+'SetKZ01/*.png'))
T=[Image.open(f).convert('RGBA') for f in tiles]  # tulip, ram, eagle, horse, camel, yurt-tile, saiga
sky=Image.open(S+'Sky3DBGMenu.png').convert('RGBA')
grass=Image.open(S+'GrassBGMenu.png').convert('RGBA')
yurt=Image.open(S+'Yurta.png').convert('RGBA')
kite=Image.open(S+'Kite.png').convert('RGBA')
rocket=Image.open(ROOT+'/Assets/Resources/Specials/Rocket.png').convert('RGBA') if glob.glob(ROOT+'/Assets/Resources/Specials/Rocket.png') else None

def trim(im):
    return im.crop(im.split()[3].point(lambda v: 255 if v>8 else 0).getbbox())

def gradient(w,h,top=(66,165,245),bottom=(160,214,250)):
    g=Image.new('RGBA',(w,h))
    for y in range(h):
        t=y/(h-1); g.paste(tuple(round(a+(b-a)*t) for a,b in zip(top,bottom))+(255,),(0,y,w,y+1))
    return g
cloud=sky.crop((0,60,420,330))  # маленькое облако из фона меню
cloud=trim(cloud) if cloud.mode=='RGBA' else cloud
yurt=trim(yurt); kite=trim(kite); grass_t=trim(grass)

def fit(im, w=None, h=None):
    if w and not h: h=round(im.height*w/im.width)
    if h and not w: w=round(im.width*h/im.height)
    return im.resize((w,h), Image.LANCZOS)

def shadow(canvas, im, pos, off=(0,10), blur=12, alpha=110):
    sh=Image.new('RGBA', im.size, (0,0,0,0))
    a=im.split()[3].point(lambda v: v*alpha//255)
    sh.putalpha(a)
    layer=Image.new('RGBA', canvas.size, (0,0,0,0))
    layer.paste(sh,(pos[0]+off[0],pos[1]+off[1]),sh)
    layer=layer.filter(ImageFilter.GaussianBlur(blur))
    canvas.alpha_composite(layer)
    canvas.alpha_composite(im, pos)

def cover(im, w, h, focus=(0.5,0.5)):
    s=max(w/im.width, h/im.height)
    r=im.resize((round(im.width*s), round(im.height*s)), Image.LANCZOS)
    x=round((r.width-w)*focus[0]); y=round((r.height-h)*focus[1])
    return r.crop((x,y,x+w,y+h))

# ---------- Иконка 512: небо, луг, юрта, три фишки в ряд ----------
def icon(size=512):
    c=gradient(size,size)
    g=fit(grass_t,w=int(size*1.6))
    c.alpha_composite(g,((size-g.width)//2,size-int(size*0.42)))
    y=fit(yurt,w=int(size*0.62))
    shadow(c,y,((size-y.width)//2, int(size*0.07)),off=(0,8),blur=10,alpha=90)
    ts=int(size*0.28); gap=int(size*0.015)
    row=[T[0],T[1],T[0]]  # тюльпан, баран, тюльпан — подсказка «собери три»
    row=[T[0],T[0],T[0]]
    x0=(size-(3*ts+2*gap))//2; y0=size-ts-int(size*0.06)
    for i,t in enumerate(row):
        shadow(c,fit(t,w=ts),(x0+i*(ts+gap),y0),off=(0,6),blur=6,alpha=120)
    return c

ic=icon(512)
ic.convert('RGB').save(OUT+'icon-512.png')
icon(1024).convert('RGB').save(OUT+'icon-1024.png')

# ---------- Баннер 1024×500: небо, луг, юрта слева, змей, ряд фишек ----------
W,H=1024,500
b=gradient(W,H)
g=fit(grass_t,w=W+60)
b.alpha_composite(g,(-30,H-int(H*0.34)))
y=fit(yurt,h=int(H*0.56))
shadow(b,y,(60,H-y.height-40),off=(0,10),blur=12,alpha=90)
k=fit(kite,h=int(H*0.55)).rotate(-8,expand=True,resample=Image.BICUBIC)
b.alpha_composite(k,(W-k.width-30,10))
ts=104; gap=10
order=[T[2],T[0],T[0],T[0],T[1]]
x0=420; y0=H-ts-80
for i,t in enumerate(order):
    yy=y0 - (28 if 1<=i<=3 else 0)
    shadow(b,fit(t,w=ts),(x0+i*(ts+gap),yy),off=(0,8),blur=8,alpha=120)
b.convert('RGB').save(OUT+'feature-1024x500.png')
print('ok', rocket is not None)
