#!/usr/bin/env python3
"""Reproducible reference benchmark for SIC's exact multi-candidate compiler."""
from __future__ import annotations
import argparse, binascii, ctypes, csv, datetime, hashlib, json, math, os, platform, random, statistics, struct, time, tracemalloc, zlib
from pathlib import Path

W=H=256
LIB=ctypes.CDLL('libwebp.so')
LIB.WebPEncodeLosslessRGBA.argtypes=[ctypes.POINTER(ctypes.c_uint8),ctypes.c_int,ctypes.c_int,ctypes.c_int,ctypes.POINTER(ctypes.POINTER(ctypes.c_uint8))]
LIB.WebPEncodeLosslessRGBA.restype=ctypes.c_size_t
LIB.WebPDecodeRGBA.argtypes=[ctypes.POINTER(ctypes.c_uint8),ctypes.c_size_t,ctypes.POINTER(ctypes.c_int),ctypes.POINTER(ctypes.c_int)]
LIB.WebPDecodeRGBA.restype=ctypes.POINTER(ctypes.c_uint8)
LIB.WebPFree.argtypes=[ctypes.c_void_p]
LIB.WebPGetEncoderVersion.restype=ctypes.c_int

def rgba(r,g,b,a=255): return bytes((r,g,b,a))
def canvas(color=rgba(0,0,0,0)): return bytearray(color*(W*H))
def rect(im,x,y,w,h,c):
 for py in range(y,min(y+h,H)): im[(py*W+x)*4:(py*W+min(x+w,W))*4]=c*max(0,min(x+w,W)-x)
def pixel(im,x,y,c): im[(y*W+x)*4:(y*W+x+1)*4]=c

def datasets():
 out={}
 out['a_solid']=bytes(canvas(rgba(35,45,65)))
 im=canvas(rgba(20,25,38)); rect(im,24,32,208,160,rgba(245,247,250)); rect(im,24,32,208,16,rgba(90,70,220)); rect(im,48,72,160,24,rgba(225,230,240)); rect(im,48,112,96,48,rgba(50,180,120)); out['a_ui_card']=bytes(im)
 im=canvas();
 for x in range(W): rect(im,x,0,1,H,rgba(240,80,80) if (x//16)%2==0 else rgba(50,90,210))
 out['b_vertical_stripes']=bytes(im)
 im=canvas()
 for y in range(H):
  for x in range(W): pixel(im,x,y,rgba(245,245,245) if ((x//8)+(y//8))%2==0 else rgba(30,30,30))
 out['c_checkerboard_8px']=bytes(im)
 im=canvas(rgba(0,0,0,0)); colors=[rgba(239,71,111),rgba(255,209,102),rgba(6,214,160),rgba(17,138,178)]
 for tile_y in range(0,H,32):
  for tile_x in range(0,W,32):
   c=colors[((tile_x//32)+(tile_y//32))%4]; rect(im,tile_x+4,tile_y+4,24,24,c); rect(im,tile_x+10,tile_y+10,12,12,rgba(255,255,255,220))
 out['c_pixel_art_tiles']=bytes(im)
 im=canvas()
 for y in range(H):
  for x in range(W): pixel(im,x,y,rgba(x,x,x))
 out['d_linear_gradient']=bytes(im)
 im=canvas()
 for y in range(H):
  for x in range(W):
   d=min(255,int(math.hypot(x-127.5,y-127.5)*1.42)); pixel(im,x,y,rgba(255-d,d//2,120+d//3))
 out['f_radial_illustration']=bytes(im)
 rng=random.Random(0x51C)
 im=canvas()
 for y in range(H):
  for x in range(W):
   base=int(90+70*math.sin(x/23)+45*math.cos(y/31)); n=rng.randrange(-18,19); pixel(im,x,y,rgba(max(0,min(255,base+n)),max(0,min(255,110+y//3+n)),max(0,min(255,170-x//5-n))))
 out['g_photo_like']=bytes(im)
 rng=random.Random(20260801); out['g_noise']=b''.join(bytes((rng.randrange(256),rng.randrange(256),rng.randrange(256),255)) for _ in range(W*H))
 return out

def png_filters(raw):
 rows=[]; prev=bytes(W*4)
 for y in range(H):
  row=raw[y*W*4:(y+1)*W*4]; candidates=[]
  for f in range(5):
   enc=bytearray(len(row))
   for i,v in enumerate(row):
    a=row[i-4] if i>=4 else 0; b=prev[i]; c=prev[i-4] if i>=4 else 0
    if f==0: p=0
    elif f==1:p=a
    elif f==2:p=b
    elif f==3:p=(a+b)//2
    else:
     q=a+b-c; da=abs(q-a); db=abs(q-b); dc=abs(q-c); p=a if da<=db and da<=dc else b if db<=dc else c
    enc[i]=(v-p)&255
   score=sum(min(v,256-v) for v in enc); candidates.append((score,f,enc))
  _,f,enc=min(candidates,key=lambda v:v[0]); rows.append(bytes((f,))+enc); prev=row
 return b''.join(rows)
def chunk(t,p): return struct.pack('>I',len(p))+t+p+struct.pack('>I',binascii.crc32(t+p)&0xffffffff)
def encode_png(raw):
 ihdr=struct.pack('>IIBBBBB',W,H,8,6,0,0,0); return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',ihdr)+chunk(b'IDAT',zlib.compress(png_filters(raw),9))+chunk(b'IEND',b'')
def encode_webp(raw):
 src=(ctypes.c_uint8*len(raw)).from_buffer_copy(raw); target=ctypes.POINTER(ctypes.c_uint8)(); size=LIB.WebPEncodeLosslessRGBA(src,W,H,W*4,ctypes.byref(target))
 if not size: raise RuntimeError('WebP lossless encoding failed')
 try:return ctypes.string_at(target,size)
 finally:LIB.WebPFree(target)
def decode_webp(data):
 src=(ctypes.c_uint8*len(data)).from_buffer_copy(data); w=ctypes.c_int(); h=ctypes.c_int(); ptr=LIB.WebPDecodeRGBA(src,len(data),ctypes.byref(w),ctypes.byref(h))
 if not ptr:raise RuntimeError('WebP decode failed')
 try:return ctypes.string_at(ptr,w.value*h.value*4)
 finally:LIB.WebPFree(ptr)
def color_at(raw,width,x,y):
 o=(y*width+x)*4; return raw[o:o+4]
def merged_rectangles(raw,width,height,skip):
 active={};done=[]
 for y in range(height):
  row=set();x=0
  while x<width:
   c=color_at(raw,width,x,y);end=x+1
   while end<width and color_at(raw,width,end,y)==c:end+=1
   key=(x,end-x,c)
   if skip is None or c!=skip:
    row.add(key)
    if key in active:active[key][1]+=1
    else:active[key]=[y,1]
   x=end
  for key in list(active):
   if key not in row:
    done.append((key[0],active[key][0],key[1],active[key][1],key[2]));del active[key]
 for key,(y,h) in active.items():done.append((key[0],y,key[1],h,key[2]))
 return done
def instruction(op,p=b''):return struct.pack('<BBH',op,0,len(p))+p
def fill_rect_bytes(r):
 x,y,w,h,c=r;return instruction(2,struct.pack('<ffff',x,y,w,h)+c)
def make_file(code,pattern=None):
 flags=1|(8 if pattern else 0);header=b'SIC0'+bytes((0,1,1,24))+struct.pack('<IIII',W,H,flags,0)
 def schunk(t,p):return t+struct.pack('<IHHI',len(p),1,0,binascii.crc32(p)&0xffffffff)+p
 return header+(schunk(b'PATT',pattern) if pattern else b'')+schunk(b'CODE',code)
def rectangle_candidate(raw):
 colors=[raw[i:i+4] for i in range(0,len(raw),4)];freq={}
 for c in colors:freq[c]=freq.get(c,0)+1
 background=max(freq,key=freq.get) if all(c[3]==255 for c in colors) else b'\0\0\0\0'
 rects=merged_rectangles(raw,W,H,background);code=instruction(1,background)+b''.join(fill_rect_bytes(r) for r in rects)+instruction(0)
 return make_file(code),{'strategy':'merged-rectangles','instruction_count':len(rects)+2,'rects':rects}
def exact_gradient_candidate(raw):
 if any(raw[y*W*4:(y+1)*W*4]!=raw[:W*4] for y in range(1,H)):return None
 c0=color_at(raw,W,0,0);c1=color_at(raw,W,W-1,0)
 for x in range(W):
  t=x/(W-1); expected=bytes(round(c0[i]+(c1[i]-c0[i])*t) for i in range(4))
  if color_at(raw,W,x,0)!=expected:return None
 payload=struct.pack('<ffffffff',0,0,W,H,.5,.5,W-.5,.5)+c0+c1
 code=instruction(1,b'\0\0\0\0')+instruction(9,payload)+instruction(0)
 return make_file(code),{'strategy':'linear-gradient','instruction_count':3,'rects':[]}
def period(raw):
 divisors=lambda n:[v for v in range(1,n+1) if n%v==0]
 px=next(v for v in divisors(W) if all(color_at(raw,W,x,y)==color_at(raw,W,x%v,y) for y in range(H) for x in range(W)))
 py=next(v for v in divisors(H) if all(color_at(raw,W,x,y)==color_at(raw,W,x%px,y%v) for y in range(H) for x in range(W)))
 return px,py
def symbol_candidate(raw):
 tw,th=period(raw);instances=(W//tw)*(H//th)
 if instances<4:return None
 tile=b''.join(raw[y*W*4:y*W*4+tw*4] for y in range(th));rects=merged_rectangles(tile,tw,th,None)
 stream=b''.join(fill_rect_bytes(r) for r in rects);pattern=struct.pack('<HHffI',1,0,tw,th,len(stream))+stream
 parts=[instruction(1,b'\0\0\0\0'),instruction(12,struct.pack('<HHffff',1,0,0,0,W,H)),instruction(0)]
 return make_file(b''.join(parts),pattern),{'strategy':'tiled-pattern','instruction_count':len(parts),'rects':[]}
def compile_sic(raw):
 candidates=[rectangle_candidate(raw)];g=exact_gradient_candidate(raw);sym=symbol_candidate(raw)
 if g:candidates.append(g)
 if sym:candidates.append(sym)
 sic,meta=min(candidates,key=lambda c:len(c[0]));meta['candidates']=[{'strategy':m['strategy'],'bytes':len(b),'instruction_count':m['instruction_count']} for b,m in candidates]
 return sic,meta
def render_sic_binary(sic):
 if len(sic)<40 or sic[:4]!=b'SIC0':raise ValueError('invalid SIC header')
 offset=24;patterns={};code=None
 while offset<len(sic):
  t=sic[offset:offset+4];length,flags,reserved,crc=struct.unpack_from('<IHHI',sic,offset+4);payload=sic[offset+16:offset+16+length];offset+=16+length
  if flags!=1 or reserved or len(payload)!=length or binascii.crc32(payload)&0xffffffff!=crc:raise ValueError('invalid chunk')
  if t==b'PATT':
   pid,_,tw,th,n=struct.unpack_from('<HHffI',payload);patterns[pid]=(tw,th,payload[16:16+n])
  elif t==b'CODE':code=payload
 if code is None:raise ValueError('missing CODE')
 out=bytearray(W*H*4);state=[0,0];stack=[]
 def execute(stream,allow_end):
  nonlocal state
  pos=0
  while pos<len(stream):
   op,fl,n=struct.unpack_from('<BBH',stream,pos);pos+=4;p=stream[pos:pos+n];pos+=n
   if fl or len(p)!=n:raise ValueError('invalid instruction')
   if op==0:
    if not allow_end or pos!=len(stream):raise ValueError('invalid END')
    return
   if op==1:out[:]=p*(W*H)
   elif op==2:
    x,y,w,h=map(round,struct.unpack_from('<ffff',p));rect(out,x+state[0],y+state[1],w,h,p[16:20])
   elif op==9:
    rx,ry,rw,rh,x0,y0,x1,y1=struct.unpack_from('<ffffffff',p);c0=p[32:36];c1=p[36:40];dx=x1-x0;dy=y1-y0;den=dx*dx+dy*dy
    for yy in range(round(ry),round(ry+rh)):
     for xx in range(round(rx),round(rx+rw)):
      t=0 if den==0 else max(0,min(1,(((xx+.5-x0)*dx)+((yy+.5-y0)*dy))/den));pixel(out,xx,yy,bytes(round(c0[i]+(c1[i]-c0[i])*t) for i in range(4)))
   elif op==15:stack.append(tuple(state))
   elif op==16:state=list(stack.pop())
   elif op==17:
    dx,dy=struct.unpack('<ff',p);state[0]+=round(dx);state[1]+=round(dy)
   elif op==12:
    pid,_,x,y,w,h=struct.unpack('<HHffff',p);tw,th,pattern_stream=patterns[pid];saved=tuple(state)
    for row in range(math.ceil(h/th)):
     for column in range(math.ceil(w/tw)):
      state=[round(saved[0]+x+column*tw),round(saved[1]+y+row*th)];execute(pattern_stream,False)
    state=list(saved)
   else:raise ValueError(f'unsupported opcode {op}')
  if allow_end:raise ValueError('missing END')
 execute(code,True);return bytes(out)
def stats(samples):
 s=sorted(samples); q=lambda p:s[round((len(s)-1)*p)]; mean=statistics.mean(s)
 return {'samples':len(s),'min_ms':s[0],'median_ms':statistics.median(s),'mean_ms':mean,'p95_ms':q(.95),'max_ms':s[-1],'stddev_ms':statistics.pstdev(s)}
def timed(fn,reps=7,warmup=2):
 for _ in range(warmup):fn()
 vals=[]; result=None; tracemalloc.start()
 for _ in range(reps):t=time.perf_counter_ns(); result=fn(); vals.append((time.perf_counter_ns()-t)/1e6)
 _,peak=tracemalloc.get_traced_memory(); tracemalloc.stop(); return result,stats(vals),peak
def features(raw):
 colors={raw[i:i+4] for i in range(0,len(raw),4)}; same=var=pairs=0
 for y in range(H):
  for x in range(W):
   c=raw[(y*W+x)*4:(y*W+x+1)*4]
   if x: pairs+=1; same+=c==raw[(y*W+x-1)*4:(y*W+x)*4]; var+=c!=raw[(y*W+x-1)*4:(y*W+x)*4]
   if y:pairs+=1; var+=c!=raw[((y-1)*W+x)*4:((y-1)*W+x+1)*4]
 hist={};
 for i in range(0,len(raw),4): hist[raw[i:i+4]]=hist.get(raw[i:i+4],0)+1
 entropy=-sum((n/(W*H))*math.log2(n/(W*H)) for n in hist.values()); rep=same/(H*(W-1)); variation=var/pairs; score=max(0,min(1,rep*.55+(1-variation)*.35+(1-min(1,len(colors)/256))*.1))
 return {'unique_colors':len(colors),'rgba_entropy_bits_per_pixel':entropy,'horizontal_repetition':rep,'local_variation':variation,'selector_score':score,'selector_choice':'SIC' if score>=.72 else 'PNG'}
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 ap=argparse.ArgumentParser(); ap.add_argument('--date',default=datetime.datetime.now(datetime.timezone.utc).date().isoformat(),help='UTC execution date recorded in the report (YYYY-MM-DD)'); ap.add_argument('--output',help='JSON destination (defaults to a date-stamped path)'); args=ap.parse_args(); results=[]
 for name,raw in datasets().items():
  png,png_t,png_mem=timed(lambda:encode_png(raw)); webp,webp_t,webp_mem=timed(lambda:encode_webp(raw)); compiled,sic_t,sic_mem=timed(lambda:compile_sic(raw)); sic,meta=compiled; rendered,render_t,render_mem=timed(lambda:render_sic_binary(sic),15,2); webp_dec=decode_webp(webp)
  assert rendered==raw, f'SIC fidelity failure: {name}'
  assert webp_dec==raw, f'WebP fidelity failure: {name}'
  px=W*H; results.append({'case':name,'class':name[0].upper(),'width':W,'height':H,'pixels':px,**features(raw),'sizes_bytes':{'raw_rgba':len(raw),'png':len(png),'webp_lossless':len(webp),'sic':len(sic)},'bits_per_pixel':{'png':len(png)*8/px,'webp_lossless':len(webp)*8/px,'sic':len(sic)*8/px},'ratios':{'sic_to_png':len(sic)/len(png),'sic_to_webp':len(sic)/len(webp),'png_to_webp':len(png)/len(webp)},'savings_percent':{'sic_vs_png':(1-len(sic)/len(png))*100,'sic_vs_webp':(1-len(sic)/len(webp))*100},'instruction_count':meta['instruction_count'],'strategy':meta['strategy'],'candidates':meta['candidates'],'measured_choice_without_webp':'SIC' if len(sic)<len(png) else 'PNG','measured_choice_with_webp':min((len(png),'PNG'),(len(webp),'WebP'),(len(sic),'SIC'))[1],'timings':{'png_encode':png_t,'webp_lossless_encode':webp_t,'sic_compile_reference':sic_t,'sic_render_reference':render_t},'peak_traced_bytes':{'png_encode':png_mem,'webp_encode_wrapper':webp_mem,'sic_compile_reference':sic_mem,'sic_render_reference':render_mem},'throughput_megapixels_per_second':{'sic_compile_reference':(px/1e6)/(sic_t['mean_ms']/1000),'sic_render_reference':(px/1e6)/(render_t['mean_ms']/1000)},'fidelity':{'sic_exact':True,'webp_exact':True,'different_pixels':0,'mean_absolute_channel_error':0,'maximum_channel_error':0},'sha256':{'rgba':sha(raw),'png':sha(png),'webp_lossless':sha(webp),'sic':sha(sic)}})
 version=LIB.WebPGetEncoderVersion(); webp_version=f'{version>>16}.{(version>>8)&255}.{version&255}'
 env={'timestamp_utc':args.date,'platform':platform.platform(),'python':platform.python_version(),'processor':platform.processor(),'logical_cpus':os.cpu_count(),'libwebp':'libwebp.so','libwebp_version':webp_version,'dimensions':[W,H],'png':'stdlib zlib level 9 with adaptive PNG row filters','webp':'WebPEncodeLosslessRGBA (libwebp)','sic':'reference implementation matching exact horizontal-run compiler, v0.1 serializer, parser and renderer','warmups':2,'compile_repetitions':7,'render_repetitions':15}
 doc={'schema_version':1,'environment':env,'results':results}; path=Path(args.output or f'benchmarks/results/{args.date}_reference_results.json'); path.parent.mkdir(parents=True,exist_ok=True); path.write_text(json.dumps(doc,indent=2)+'\n')
 csvpath=path.with_suffix('.csv'); fields=['case','class','unique_colors','rgba_entropy_bits_per_pixel','horizontal_repetition','local_variation','selector_score','strategy','measured_choice_without_webp','measured_choice_with_webp','instruction_count','png_bytes','webp_bytes','sic_bytes','sic_to_png','sic_to_webp','sic_vs_png_percent','sic_vs_webp_percent','compile_median_ms','render_median_ms','render_mpix_s']
 with csvpath.open('w',newline='') as f:
  w=csv.DictWriter(f,fieldnames=fields,lineterminator='\n');w.writeheader()
  for r in results:w.writerow({'case':r['case'],'class':r['class'],'unique_colors':r['unique_colors'],'rgba_entropy_bits_per_pixel':r['rgba_entropy_bits_per_pixel'],'horizontal_repetition':r['horizontal_repetition'],'local_variation':r['local_variation'],'selector_score':r['selector_score'],'strategy':r['strategy'],'measured_choice_without_webp':r['measured_choice_without_webp'],'measured_choice_with_webp':r['measured_choice_with_webp'],'instruction_count':r['instruction_count'],'png_bytes':r['sizes_bytes']['png'],'webp_bytes':r['sizes_bytes']['webp_lossless'],'sic_bytes':r['sizes_bytes']['sic'],'sic_to_png':r['ratios']['sic_to_png'],'sic_to_webp':r['ratios']['sic_to_webp'],'sic_vs_png_percent':r['savings_percent']['sic_vs_png'],'sic_vs_webp_percent':r['savings_percent']['sic_vs_webp'],'compile_median_ms':r['timings']['sic_compile_reference']['median_ms'],'render_median_ms':r['timings']['sic_render_reference']['median_ms'],'render_mpix_s':r['throughput_megapixels_per_second']['sic_render_reference']})
 print(path);print(csvpath)
if __name__=='__main__':main()
