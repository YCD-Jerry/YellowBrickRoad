# Sound, loops and export

## Sound

- The feed plays muted: the picture must work silent first.
- Score from frame numbers; synthesize in code (Web Audio API, OfflineAudioContext), no samples.
- Each hit peaks exactly 1 frame after its visual event (light before sound). Sample of hit = (F + 1) * sampleRate / fps.
- Make the first waveform peak land on that sample: cosine-phase starts, short attacks (0.5-1 ms), no waveshapers that delay the crest.
- Hits sit 3-6 dB above the bed (K-weighted, first ~60 ms). Check the 200 Hz-6 kHz phone band: sub energy is inaudible on phones.
- Master: 48 kHz stereo WAV, ~-14 LUFS integrated, peak -1 dBTP; AAC encoding can lift true peak ~1 dB, so limit the WAV to about -2.2 dBTP.
- Remove DC (subtract loop mean); render twice and keep the second pass for warm-up effects.
- Verify by decoding the muxed MP4 and aligning each hit with its frame. AAC adds ~16 ms padding: for a single-loop MP4 add a 2 ms raised-cosine fade at both ends; keep the seamless WAV as master.

```
ffmpeg -i out/anim.mp4 -i music.wav -i sfx.wav -filter_complex "[1:a][2:a]amix=inputs=2:duration=first,loudnorm=I=-14:TP=-1:LRA=11[a]" -map 0:v -map "[a]" -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart out/final.mp4
```

## Loops

Render 0..N-1, never N. phase = frame / N, whole-number cycles (a square turning exactly 90°, a wave doing exactly 2 cycles). Noise along a circle. Frame 0 must be a finished composition (it's the GIF poster).

## Export

```
# MP4 for X
ffmpeg -framerate 24 -i out/frames/%04d.png -c:v libx264 -profile:v high -pix_fmt yuv420p -crf 18 -movflags +faststart out/anim.mp4

# GIF: one palette for the whole clip
ffmpeg -framerate 24 -i out/frames/%04d.png -vf "scale=1200:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle" -loop 0 out/anim.gif

# Seam check: three loops back to back
ffmpeg -stream_loop 2 -i out/anim.mp4 -c copy out/loop_check.mp4
```

High-end 3D: render on the real GPU at 60 fps; motion blur by averaging several subframes over half a frame in linear light (180° shutter).
