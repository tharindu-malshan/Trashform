import wave,numpy as np
def read(path):
    with wave.open(path,'rb') as w:
        assert w.getsampwidth()==2
        return np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float).reshape(-1,w.getnchannels())/32768,w.getframerate()
music,r=read('Opening.wav')
t=np.arange(len(music))/r
gain=np.ones(len(t))
voice=np.zeros(len(t))
for i,start in enumerate([1.6,9.95,18,26,33.45],1):
    x,f=read('David%d.wav'%i)
    x=x.mean(axis=1)
    a=np.flatnonzero(abs(x)>.001)
    x=x[max(0,a[0]-int(.05*f)):a[-1]+int(.12*f)]
    x=np.interp(np.arange(0,len(x),f/r),np.arange(len(x)),x)
    x=np.tanh(x*.19/np.sqrt(np.mean(x*x)))
    k=round(start*r)
    voice[k:k+len(x)]=x
    end=start+len(x)/r
    print(start,end)
    gain=np.minimum(gain,np.interp(t,[start-.55,start,end,end+.75],[1,.22,.22,1]))
mix=music*gain[:,None]+voice[:,None]
mix*=min(1,.94/np.max(abs(mix)))
with wave.open('Narrated.wav','wb') as w:
    w.setparams((2,2,r,0,'NONE',''))
    w.writeframes((mix*32767).astype('<i2').tobytes())

