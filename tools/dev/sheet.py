from PIL import Image
import sys
s=Image.new('RGB',(1960,1240))
for k,p in enumerate(sys.argv[2:6]): s.paste(Image.open(f'{p if p[0]==chr(47) else '/tmp/shots/'+p+'.png'}').convert('RGB').resize((980,620)),(k%2*980,k//2*620))
s.save(sys.argv[1],quality=85)
