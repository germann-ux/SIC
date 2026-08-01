#!/usr/bin/env python3
"""Reproducible stdlib reference benchmark for SIC's exact horizontal-run compiler."""
from __future__ import annotations
import argparse, binascii, ctypes, csv, hashlib, json, math, os, platform, random, statistics, struct, time, tracemalloc, zlib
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
  for x in range(W): pixel(im,x,y,rgba(x,64,(x*3)//4))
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
def compile_sic(raw):
 inst=[(1,0,0,W,H,rgba(0,0,0,0))]
 for y in range(H):
  x=0
  while x<W:
   c=raw[(y*W+x)*4:(y*W+x+1)*4]; end=x+1
   while end<W and raw[(y*W+end)*4:(y*W+end+1)*4]==c:end+=1
   if c[3]:inst.append((2,x,y,end-x,1,c))
   x=end
 code=bytearray(b'\x01\x00\x04\x00\x00\x00\x00\x00')
 for _,x,y,w,h,c in inst[1:]: code+=b'\x02\x00\x14\x00'+struct.pack('<ffff',x,y,w,h)+c
 code+=b'\x00\x00\x00\x00'
 header=b'SIC0'+bytes((0,1,1,24))+struct.pack('<IIII',W,H,1,0)
 ch=b'CODE'+struct.pack('<IHHI',len(code),1,0,binascii.crc32(code)&0xffffffff)
 return bytes(header+ch+code),inst
def render_sic_binary(sic):
 if len(sic)<40 or sic[:4]!=b'SIC0': raise ValueError('invalid SIC header')
 width,height=struct.unpack_from('<II',sic,8)
 if (width,height)!=(W,H): raise ValueError('unexpected SIC canvas')
 if sic[24:28]!=b'CODE': raise ValueError('missing CODE chunk')
 length,flags,reserved,crc=struct.unpack_from('<IHHI',sic,28); code=sic[40:40+length]
 if flags!=1 or reserved!=0 or len(code)!=length or (binascii.crc32(code)&0xffffffff)!=crc: raise ValueError('invalid CODE envelope')
 out=bytearray(W*H*4); offset=0; ended=False
 while offset<len(code):
  if len(code)-offset<4: raise ValueError('truncated instruction')
  opcode,instr_flags,payload_length=struct.unpack_from('<BBH',code,offset); offset+=4; payload=code[offset:offset+payload_length]; offset+=payload_length
  if instr_flags!=0 or len(payload)!=payload_length: raise ValueError('invalid instruction')
  if opcode==0:
   if payload or offset!=len(code): raise ValueError('non-terminal END')
   ended=True; break
  if opcode==1:
   if len(payload)!=4: raise ValueError('invalid CLEAR')
   out[:]=payload*(W*H)
  elif opcode==2:
   if len(payload)!=20: raise ValueError('invalid FILL_RECT')
   x,y,w,h=map(round,struct.unpack_from('<ffff',payload)); rect(out,x,y,w,h,payload[16:20])
  else: raise ValueError(f'unsupported reference opcode {opcode}')
 if not ended: raise ValueError('missing END')
 return bytes(out)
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
 ap=argparse.ArgumentParser(); ap.add_argument('--output',default='benchmarks/results/2026-08-01_reference_results.json'); args=ap.parse_args(); results=[]
 for name,raw in datasets().items():
  png,png_t,png_mem=timed(lambda:encode_png(raw)); webp,webp_t,webp_mem=timed(lambda:encode_webp(raw)); compiled,sic_t,sic_mem=timed(lambda:compile_sic(raw)); sic,inst=compiled; rendered,render_t,render_mem=timed(lambda:render_sic_binary(sic),15,2); webp_dec=decode_webp(webp)
  assert rendered==raw, f'SIC fidelity failure: {name}'
  assert webp_dec==raw, f'WebP fidelity failure: {name}'
  px=W*H; results.append({'case':name,'class':name[0].upper(),'width':W,'height':H,'pixels':px,**features(raw),'sizes_bytes':{'raw_rgba':len(raw),'png':len(png),'webp_lossless':len(webp),'sic':len(sic)},'bits_per_pixel':{'png':len(png)*8/px,'webp_lossless':len(webp)*8/px,'sic':len(sic)*8/px},'ratios':{'sic_to_png':len(sic)/len(png),'sic_to_webp':len(sic)/len(webp),'png_to_webp':len(png)/len(webp)},'savings_percent':{'sic_vs_png':(1-len(sic)/len(png))*100,'sic_vs_webp':(1-len(sic)/len(webp))*100},'instruction_count':len(inst)+1,'timings':{'png_encode':png_t,'webp_lossless_encode':webp_t,'sic_compile_reference':sic_t,'sic_render_reference':render_t},'peak_traced_bytes':{'png_encode':png_mem,'webp_encode_wrapper':webp_mem,'sic_compile_reference':sic_mem,'sic_render_reference':render_mem},'throughput_megapixels_per_second':{'sic_compile_reference':(px/1e6)/(sic_t['mean_ms']/1000),'sic_render_reference':(px/1e6)/(render_t['mean_ms']/1000)},'fidelity':{'sic_exact':True,'webp_exact':True,'different_pixels':0,'mean_absolute_channel_error':0,'maximum_channel_error':0},'sha256':{'rgba':sha(raw),'png':sha(png),'webp_lossless':sha(webp),'sic':sha(sic)}})
 version=LIB.WebPGetEncoderVersion(); webp_version=f'{version>>16}.{(version>>8)&255}.{version&255}'
 env={'timestamp_utc':'2026-08-01','platform':platform.platform(),'python':platform.python_version(),'processor':platform.processor(),'logical_cpus':os.cpu_count(),'libwebp':'libwebp.so','libwebp_version':webp_version,'dimensions':[W,H],'png':'stdlib zlib level 9 with adaptive PNG row filters','webp':'WebPEncodeLosslessRGBA (libwebp)','sic':'reference implementation matching exact horizontal-run compiler, v0.1 serializer, parser and renderer','warmups':2,'compile_repetitions':7,'render_repetitions':15}
 doc={'schema_version':1,'environment':env,'results':results}; path=Path(args.output); path.parent.mkdir(parents=True,exist_ok=True); path.write_text(json.dumps(doc,indent=2)+'\n')
 csvpath=path.with_suffix('.csv'); fields=['case','class','unique_colors','rgba_entropy_bits_per_pixel','horizontal_repetition','local_variation','selector_score','instruction_count','png_bytes','webp_bytes','sic_bytes','sic_to_png','sic_to_webp','sic_vs_png_percent','sic_vs_webp_percent','compile_median_ms','render_median_ms','render_mpix_s']
 with csvpath.open('w',newline='') as f:
  w=csv.DictWriter(f,fieldnames=fields,lineterminator='\n');w.writeheader()
  for r in results:w.writerow({'case':r['case'],'class':r['class'],'unique_colors':r['unique_colors'],'rgba_entropy_bits_per_pixel':r['rgba_entropy_bits_per_pixel'],'horizontal_repetition':r['horizontal_repetition'],'local_variation':r['local_variation'],'selector_score':r['selector_score'],'instruction_count':r['instruction_count'],'png_bytes':r['sizes_bytes']['png'],'webp_bytes':r['sizes_bytes']['webp_lossless'],'sic_bytes':r['sizes_bytes']['sic'],'sic_to_png':r['ratios']['sic_to_png'],'sic_to_webp':r['ratios']['sic_to_webp'],'sic_vs_png_percent':r['savings_percent']['sic_vs_png'],'sic_vs_webp_percent':r['savings_percent']['sic_vs_webp'],'compile_median_ms':r['timings']['sic_compile_reference']['median_ms'],'render_median_ms':r['timings']['sic_render_reference']['median_ms'],'render_mpix_s':r['throughput_megapixels_per_second']['sic_render_reference']})
 print(path);print(csvpath)
if __name__=='__main__':main()
