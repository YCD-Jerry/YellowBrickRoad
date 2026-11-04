# The wind's formula for a tree (OzWind.hlsl), worked out with no renderer: metres moved and speed at each height.
import math, sys
def h(px,py):
    x=(px*123.34)%1; y=(py*456.21)%1
    d=x*(x+45.32)+y*(y+45.32); x+=d; y+=d
    return (x*y)%1
def noise(px,py):
    ix,iy=math.floor(px),math.floor(py); fx,fy=px-ix,py-iy
    fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    a=h(ix,iy)+(h(ix+1,iy)-h(ix,iy))*fx; b=h(ix,iy+1)+(h(ix+1,iy+1)-h(ix,iy+1))*fx
    return a+(b-a)*fy
def ss(a,b,v):
    t=min(max((v-a)/(b-a),0),1); return t*t*(3-2*t)
def run(name,height_of,sway,gust,ripple,beatk,rip1,rip2,storm_breath,gust_rate,octave2=True):
    print(name)
    dirx,dirz=0.871,0.491
    for m,breath in ((4,0),(8,0),(14,0),(22,0),(28,0),(28,1)):
        best=0;speed=[];lo=[9e9,9e9];hi=[-9e9,-9e9];peak=0
        for tree in range(40):
            rx,rz=tree*7.3+1.1,tree*11.7+3.3
            seed=h(rx*.37,rz*.37)
            prev=None
            for i in range(600):
                t=i*0.1*1.3
                gx,gz=rx/14-dirx*t*0.32*gust_rate,rz/14-dirz*t*0.32*gust_rate
                n=noise(gx,gz)*0.65+noise(gx*2.3+7.1,gz*2.3+7.1)*0.35
                if not octave2: n=noise(gx,gz)
                g=ss(.35,.85,n)
                f=height_of(m/14)
                storm=1+breath*storm_breath
                beat=t*beatk
                s=math.sin(beat+seed*6.2832+(rx*dirx+rz*dirz)*.12)*.5+.5
                ac=math.sin(beat*.63+seed*11)*.3
                bend=(sway*(.25+.75*s)+gust*g)*f*storm
                ox,oz=(dirx-dirz*ac)*bend,(dirz+dirx*ac)*bend
                wave=(rx*2.3+m*1.7+rz*3.1)+seed*6.2832
                near=1
                ox+=math.sin(beat*rip1+wave)*ripple*(.5+g)*min(m/14,1.5)*near*storm
                oz+=math.cos(beat*rip2+wave*1.3)*ripple*(.5+g)*min(m/14,1.5)*near*storm
                if prev:
                    v=math.hypot(ox-prev[0],oz-prev[1])/0.1; speed.append(v); peak=max(peak,v)
                prev=(ox,oz); best=max(best,math.hypot(ox,oz))
        speed.sort()
        print(f"  {m:>2} m breath {breath}: farthest {best:.2f} m, speed median {speed[len(speed)//2]:.2f} p99 {speed[len(speed)*99//100]:.2f} peak {peak:.2f} m/s")
run("now",lambda x:min(x*x,4),.18,.30,.035,.55,3.1,2.7,1.8,1)
run("try A",lambda x:min(x*x*x,1.6),.10,.12,.010,.55,1.4,1.1,.6,.3,False)
run("try B",lambda x:min(x*x*x,1.4),.12,.14,.008,.45,1.3,1.0,.6,.25,False)
