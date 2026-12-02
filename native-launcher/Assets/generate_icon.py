"""Original icon for WoW Retail Single-Player. No proprietary game art."""
from pathlib import Path
from PIL import Image,ImageDraw
s=1024
im=Image.new("RGBA",(s,s),(0,0,0,0))
d=ImageDraw.Draw(im)
navy=(19,34,53,255);mid=(30,48,70,255);gold=(221,187,120,255);light=(255,225,164,255)
shadow=(5,13,25,155)
d.rounded_rectangle((47,63,997,1013),radius=240,fill=shadow)
d.rounded_rectangle((35,31,989,985),radius=220,fill=navy,outline=gold,width=34)
d.rounded_rectangle((88,84,936,932),radius=180,fill=mid,outline=(71,91,114,255),width=10)
d.ellipse((185,181,839,835),outline=gold,width=25)
d.ellipse((227,223,797,793),outline=(116,145,164,255),width=7)
# Four cardinal compass points: clear at 16 px.
d.polygon([(512,119),(565,263),(512,238),(459,263)],fill=gold)
d.polygon([(512,897),(565,751),(512,776),(459,751)],fill=gold)
d.polygon([(119,512),(261,459),(237,512),(261,565)],fill=gold)
d.polygon([(905,512),(763,459),(787,512),(763,565)],fill=gold)
# An original angular rune monogram, balanced around center.
stroke=53
d.line([(307,366),(385,680),(510,488),(634,680),(713,366)],fill=gold,width=stroke,joint="curve")
d.line([(307,366),(392,366)],fill=light,width=21)
d.line([(632,366),(713,366)],fill=light,width=21)
d.ellipse((477,444,543,510),fill=light)
d.ellipse((493,460,527,494),fill=navy)
ico=Path(__file__).with_name("wowrs.ico")
im.save(ico,format="ICO",sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
print("ICON_GENERATED",ico,ico.stat().st_size)
