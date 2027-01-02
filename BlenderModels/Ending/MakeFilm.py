from pathlib import Path
import subprocess as sp,os,sys
os.chdir(Path(__file__).parent)
ff=sys.argv[1] if len(sys.argv)>1 else "ffmpeg"
clips=[("",593,36),("",756,84),("dog",0,72),("sort",6,48),("press",20,48),("drive",0,96),("grow",0,96),("wheelCity",10,96),("wheelCity",125,144),("wheelCity",269,120)]
cmd=[ff,"-loglevel","error","-y","-f","image2pipe","-framerate","24","-vcodec","mjpeg","-i","-","-i","../Opening/Opening.wav"]
starts=[700,4700,8400,12300,18900,24100,30900]
# Place the seven lines once on a single mono timeline before stereo mixing.
import wave
rate=22050
track=bytearray(35*rate*2)
end=0
for i,delay in enumerate(starts):
 with wave.open(f"David{i}.wav","rb") as voice:
  assert (voice.getnchannels(),voice.getsampwidth(),voice.getframerate())==(1,2,rate)
  raw=voice.readframes(voice.getnframes())
  start=round(rate*delay/1000)*2
  assert start>=end and start+len(raw)<=len(track)
  end=start+len(raw)
  track[start:end]=raw
with wave.open("../../Library/EndingNarration.wav","wb") as dest:
 dest.setparams((1,2,rate,0,"NONE",""))
 dest.writeframes(track)
cmd+=["-i","../../Library/EndingNarration.wav"]
mix=["[1:a]atrim=start=10:end=45,asetpts=PTS-STARTPTS,afade=t=in:d=1.4,volume=0.36[bed]",
     "[2:a]highpass=f=78,aresample=48000,pan=stereo|c0=c0|c1=c0,volume=0.92[voice]",
     "[bed][voice]amix=inputs=2:duration=first,volume=2,alimiter=limit=0.91:level=0[out]"]
filters="scale=1280:720:out_range=tv,format=yuv420p,eq=contrast=1.055:saturation=1.12,fade=t=in:d=0.65,fade=t=out:st=28.7:d=1.5:color=0x041827,drawbox=x=0:y=0:w=iw:h=60:color=black:t=fill,drawbox=x=0:y=660:w=iw:h=60:color=black:t=fill,ass=Ending.ass,fade=t=out:st=34.4:d=0.6"
cmd+=["-filter_complex",";".join(mix),"-map","0:v","-map","[out]","-vf",filters,"-c:v","libx264","-crf","17","-preset","veryfast","-pix_fmt","yuv420p","-c:a","aac","-b:a","192k","-ac","2","-bsf:v","h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=6","-movflags","+faststart","TRASHFORM_Ending.mp4"]
with sp.Popen(cmd,stdin=sp.PIPE) as proc:
 for name,start,n in clips:
  for i in range(start,start+n):
   file=Path(f"../../Library/EndShots/{name}{min(i,311):03d}.jpg") if name else Path(f"../Opening/frames/{i:04d}.jpg")
   proc.stdin.write(file.read_bytes())
 proc.stdin.close()
 sys.exit(proc.wait())
