import sys, os, glob
from PIL import Image, ImageDraw
D=os.path.join(os.path.dirname(__file__),'..','Assets','LastLogin','Textures')
pat=sys.argv[1] if len(sys.argv)>1 else '*'
out=sys.argv[2] if len(sys.argv)>2 else 'contact.png'
fs=[f for f in sorted(glob.glob(os.path.join(D,pat+'.png'))) if not f.endswith('_n.png')]
T=200; cols=6; rows=(len(fs)+cols-1)//cols
sheet=Image.new('RGB',(cols*T,rows*(T+14)),(40,40,40)); d=ImageDraw.Draw(sheet)
for i,f in enumerate(fs):
    im=Image.open(f).convert('RGB'); im.thumbnail((T,T))
    x,y=(i%cols)*T,(i//cols)*(T+14); sheet.paste(im,(x,y)); d.text((x+2,y+T),os.path.basename(f)[:-4],fill=(255,255,255))
sheet.save(out); print(len(fs))
