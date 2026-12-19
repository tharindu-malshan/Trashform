from pathlib import Path
import wave,numpy as np
D=Path(__file__).resolve().parent
R=48000
out=np.zeros((45*R,2))
rng=np.random.default_rng(121)
def timeline(d):return np.arange(round(d*R))/R
def mix(t,a,pan=0):
 start=round(t*R);n=min(len(a),len(out)-start)
 if n>0:out[start:start+n]+=a[:n,None]*np.array([1-pan,1+pan])*.7
def tone(t,n,d,v,pad=False,pan=0):
 x=timeline(d);f=440*2**((n-69)/12);q=2*np.pi*f*x
 if pad:
  a=(np.sin(q)+np.sin(q*1.003+.1)+.25*np.sin(q*2))*np.minimum(x/.68,1)*np.minimum((d-x)/1.2,1)*.47
 else:
  a=(np.sin(q)+.34*np.sin(q*2.002)*np.exp(-x*2)+.18*np.sin(q*3.01)*np.exp(-x*4)+.07*np.sin(q*5.04)*np.exp(-x*9))*np.minimum(x/.009,1)*np.exp(-x*1.35)*np.minimum((d-x)/.19,1)
 mix(t,v*a,pan)
 if not pad:
  for lag in [.24,.49,.73]:mix(t+lag,v*a*.23*np.exp(-lag*2),-pan)
for i,ch in enumerate([[38,45,54,57,64],[33,45,52,59,61],[35,42,50,57,62],[31,43,50,54,57],[35,42,50,53,57],[30,42,49,52,57],[28,40,47,50,55],[31,43,50,57,59],[33,45,52,57,62],[38,45,54,57,64],[31,43,50,54,59],[38,45,50,54,57]]):
 t=i*4
 for j,n in enumerate(ch):
  tone(t,n,5.6,.115 if j<2 else .068,True,(j-2)*.21)
 for j in range(8):
  if 3<=i<=6 and j%2:continue
  u=[1,2,3,4,2,3,4,3][j]
  tone(t+j*.5,ch[u]+(12 if i<3 or i>=8 else 0),3,.078 if j else .106,False,(-1)**j*.21)
for t,n in [(1,78),(2,76),(3,74),(5,73),(6.5,69),(8,71),(10,66),(12,62),(17,59),(19,57),(22,53),(26,55),(27,59),(29,62),(31,64),(32.5,69),(33,73),(34,74),(36,78),(37.5,81),(38.5,78),(40,76),(41,74),(42,69)]:
 tone(t,n,3,.115)
def sound(t,d,f,v,pan=0):
 x=timeline(d);mix(t,f(x)*v,pan)
def wind(x):
 z=rng.normal(size=len(x));f=np.fft.rfftfreq(len(x),1/R)
 return np.fft.irfft(np.fft.rfft(z)/(1+(f/240)**2),n=len(x))*np.sin(np.pi*x/len(x)*R)
for t in [0,3,7,10,12,14,17,19,22,24,27,30,34,36]:
 sound(t,5,wind,.16 if t<10 else .36,rng.uniform(-.55,.55))
for t in [1.2,1.5,2.8,3.02,5.2,5.55,6.5,34.8,35.2,36.1]:
 f=rng.uniform(1750,2450)
 sound(t,.2,lambda x: np.sin(6*np.pi*x)**2*np.sin(2*np.pi*(f*x+3200*x*x+12*np.sin(x*20)))*np.sin(np.pi*x/.2),.034,rng.uniform(-.7,.7))
for t in [9.57,10.1,10.48,11,32.52,32.71]:
 sound(t,.23,lambda x:(rng.normal(size=len(x))*.52+np.sin(2*np.pi*(610*x-470*x*x))+.55*np.sin(9860*x))*np.exp(-x*34),.155 if t<10 else .073)
for t in [12.5,17,25,37.36]:
 sound(t,2,lambda x:np.sin(2*np.pi*(46*x+2.5*(1-np.exp(-x*17))))*np.exp(-x*2.1),.22)
for t in np.arange(25,30.3,.5):
 sound(t,.25,lambda x:(np.sin(2*np.pi*87*x)+rng.normal(size=len(x))*.32)*np.exp(-x*21),.111)
for p in [-.66,.66]:
 sound(22,12,lambda x:rng.normal(size=len(x))*np.sin(np.pi*x/12)**1.3,.023,p)
x=timeline(45)
out*=np.clip(np.minimum(x*2,(45-x)/2.4),0,1)[:,None]
out=np.tanh(out*1.68)
with wave.open(str(D/'Opening.wav'),'wb') as w:
 w.setparams((2,2,R,0,'NONE',''));w.writeframes((out*31000).astype('<i2').tobytes())

