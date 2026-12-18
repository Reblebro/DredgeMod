import ctypes as C, os, re, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
os.environ['EGL_PLATFORM']='surfaceless'
os.environ['LIBGL_ALWAYS_SOFTWARE']='1'
e=C.CDLL('libEGL.so.1'); gl=C.CDLL('libGLESv2.so.2')
P=C.c_void_p; I=C.c_int; F=C.c_float; U=C.c_uint; S=C.c_char_p
def fn(lib,n,r,*a):
 f=getattr(lib,n); f.restype=r; f.argtypes=a; return f
w,h=736,374
cfg=P(); count=I(); d=fn(e,'eglGetDisplay',P,P)(None)
assert fn(e,'eglInitialize',U,P,P,P)(d,None,None)
assert fn(e,'eglBindAPI',U,U)(0x30a0)
def attrs(*a):return (I*len(a))(*a)
assert fn(e,'eglChooseConfig',U,P,P,P,I,P)(d,attrs(0x3033,1,0x3040,4,0x3024,8,0x3023,8,0x3022,8,0x3038),C.byref(cfg),1,C.byref(count)) and count.value
surf=fn(e,'eglCreatePbufferSurface',P,P,P,P)(d,cfg,attrs(0x3057,w,0x3056,h,0x3038))
ctx=fn(e,'eglCreateContext',P,P,P,P,P)(d,cfg,None,attrs(0x3098,2,0x3038))
assert surf and ctx and fn(e,'eglMakeCurrent',U,P,P,P,P)(d,surf,surf,ctx)
print(fn(gl,'glGetString',S,U)(0x1f01).decode())
def shader(kind,src):
 s=fn(gl,'glCreateShader',U,U)(kind); arr=(S*1)(src.encode())
 fn(gl,'glShaderSource',None,U,I,P,P)(s,1,arr,None); fn(gl,'glCompileShader',None,U)(s)
 result=I(); fn(gl,'glGetShaderiv',None,U,U,P)(s,0x8b81,C.byref(result))
 if not result.value:
  log=C.create_string_buffer(4096);fn(gl,'glGetShaderInfoLog',None,U,I,P,P)(s,4096,None,log); raise RuntimeError(log.value)
 return s
html=Path('tools/WaterLab/index.html').read_text()
f=shader(0x8b30,re.search(r'id="fragment" type="text/plain">(.*?)</script>',html,re.S).group(1))
v=shader(0x8b31,'attribute vec2 position;varying vec2 uv; void main(){uv=.5+.5*position;gl_Position=vec4(position,0.,1.);}')
p=fn(gl,'glCreateProgram',U)()
for s in (f,v):fn(gl,'glAttachShader',None,U,U)(p,s)
fn(gl,'glLinkProgram',None,U)(p); ok=I(); fn(gl,'glGetProgramiv',None,U,U,P)(p,0x8b82,C.byref(ok)); assert ok.value
fn(gl,'glUseProgram',None,U)(p)
loc=fn(gl,'glGetAttribLocation',I,U,S)(p,b'position'); data=(F*6)(-1,-1,3,-1,-1,3)
fn(gl,'glEnableVertexAttribArray',None,U)(loc)
fn(gl,'glVertexAttribPointer',None,U,I,U,C.c_ubyte,I,P)(loc,2,0x1406,0,0,data)
un={k:fn(gl,'glGetUniformLocation',I,U,S)(p,k.encode()) for k in ('size','time','night','detail')}
fn(gl,'glViewport',None,I,I,I,I)(0,0,w,h); fn(gl,'glUniform2f',None,I,F,F)(un['size'],w,h)
imgs=[]
for night,time,detail in [(0,1,0),(1,1,0),(0,2,0),(1,1,1)]:
 for k,val in [('night',night),('time',time),('detail',detail)]:fn(gl,'glUniform1f',None,I,F)(un[k],val)
 fn(gl,'glDrawArrays',None,U,I,I)(4,0,3)
 raw=(C.c_ubyte*(w*h*4))();fn(gl,'glReadPixels',None,I,I,I,I,U,U,P)(0,0,w,h,0x1908,0x1401,raw)
 imgs.append(Image.frombytes('RGBA',(w,h),bytes(raw)).transpose(Image.Transpose.FLIP_TOP_BOTTOM).convert('RGB'))
assert len({im.tobytes() for im in imgs})==4 and all(im.getextrema()[0][1]-im.getextrema()[0][0]>30 for im in imgs)
finish=Image.new('RGB',(w*2+70,h+151),'#101d24')
draw=ImageDraw.Draw(finish); large=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf',38); small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',19)
draw.text((25,17),'Last Light | Water Lab',font=large,fill='#f1dfbc')
for i,label in enumerate(('Golden hour','Moonlight')):
 x=25+i*(w+20);finish.paste(imgs[i],(x,93));draw.text((x,66),label,font=small,fill='#bacdcb')
draw.text((25,h+113),'Actual shader frames · default Potato preset · Mesa software renderer · not in-game footage',font=small,fill='#bacdcb')
finish.save(sys.argv[1]);print('Rendered four distinct, nonblank frames.')
