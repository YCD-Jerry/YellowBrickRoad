import os,subprocess,sys
d=os.path.join('D:/GameDev/_trailer/frames',sys.argv[1]); a,b,st=map(int,sys.argv[2:5]); out=sys.argv[5]
fs=[os.path.join(d,f'{i:05d}.png') for i in range(a,b+1,st) if os.path.exists(os.path.join(d,f'{i:05d}.png'))]
args=['ffmpeg','-y','-v','error']
for f in fs: args+=['-i',f]
w,h=640,360; cols=3
g=''.join(f'[{i}]vflip,scale={w}:{h}[v{i}];' for i,f in enumerate(fs))
g+=''.join(f'[v{i}]' for i in range(len(fs)))+f'xstack=inputs={len(fs)}:layout='+'|'.join(f'{i%cols*w}_{i//cols*h}' for i in range(len(fs)))
subprocess.run(args+['-filter_complex',g,'-frames:v','1',out],check=True); print(out,len(fs))
