"""clip.py shot [start_number] -> D:/GameDev/_trailer/clips/<shot>.mp4 from frames/<shot>/NNNNN.png (flipped right way up), CRF 10 intermediate."""
import os, subprocess, sys
shot = sys.argv[1]; start = sys.argv[2] if len(sys.argv) > 2 else '0'
src = os.path.join('D:/GameDev/_trailer/frames', shot, '%05d.png')
out = os.path.join('D:/GameDev/_trailer/clips', shot + '.mp4')
subprocess.run(['ffmpeg', '-y', '-v', 'error', '-framerate', '60', '-start_number', start, '-i', src, '-vf', 'vflip,format=yuv420p',
                '-c:v', 'libx264', '-preset', 'slow', '-crf', '10', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_range', 'tv', out], check=True)
print(out)
