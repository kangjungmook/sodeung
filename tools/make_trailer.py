"""녹화한 장면 다섯 개에 음악과 나레이션을 얹어 세로 릴스 하나로 만든다.

장면 녹화: godot --path . --resolution 1080x1920 --fixed-fps 30 --write-movie s1.avi -- --trailer=1  (1~5)
합치기: python tools/make_trailer.py <s1.avi~s5.avi 폴더> <1.wav~5.wav 폴더> <결과.mp4>
"""
import subprocess, sys
from pathlib import Path

shots, voice, out = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
audio = Path(__file__).parent.parent / "audio"
beat, lead = 60 / 108, 6 / 30                       # 앞 여섯 장은 준비 화면이라 버린다
length = [round(x * 30) / 30 for x in (beat * 5, beat * 6, beat * 7, 7.5, 5.2)]
start = [sum(length[:i]) for i in range(5)]; total = sum(length); quiet = start[3] + beat   # 대정전 순간 음악이 끊긴다
say = [.06, .1, .1, 1.3, .1]; tempo = [1, 1, 1, 1.12, 1]
trim = "silenceremove=start_periods=1:start_threshold=-42dB,areverse,silenceremove=start_periods=1:start_threshold=-42dB,areverse"
args, f = [], []
for i in range(5): args += ["-i", str(shots / f"s{i + 1}.avi")]
for i in range(5): args += ["-i", str(voice / f"{i + 1}.wav")]
for m in ("night_floor", "night_drum", "night_tune", "dawn"): args += ["-i", str(audio / f"{m}.ogg")]
for i, n in enumerate(length):
    f += [f"[{i}:v]trim=start={lead}:duration={n},setpts=PTS-STARTPTS,fps=30,format=yuv420p[v{i}]", f"[{i}:a]atrim=start={lead}:duration={n},asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,afade=t=out:st={n - .06}:d=0.06[a{i}]"]
    f.append(f"[{5 + i}:a]aresample=48000,aformat=channel_layouts=stereo,{trim},atempo={tempo[i]},highpass=f=80,volume=2.2,adelay={int((start[i] + say[i]) * 1000)}:all=1[n{i}]")
f.append("".join(f"[v{i}][a{i}]" for i in range(5)) + "concat=n=5:v=1:a=1[v][sfx]")
f.append("".join(f"[n{i}]" for i in range(5)) + f"amix=inputs=5:normalize=0,apad=whole_dur={total}[say0];[say0]asplit[say][key]")
f.append("[10:a][11:a][12:a]amix=inputs=3:normalize=0,aresample=48000,asplit[m1][m2]")
f.append(f"[m1]atrim=duration={quiet},afade=t=out:st={quiet - .05}:d=0.05[ma]")
f.append(f"[13:a]aresample=48000,atrim=duration={start[4] - quiet - .8},afade=t=in:d=1.2,afade=t=out:st={start[4] - quiet - 1.2}:d=0.4,volume=0.5,adelay={int((quiet + .8) * 1000)}:all=1[mb]")
f.append(f"[m2]atrim=duration={length[4]},afade=t=out:st={length[4] - .5}:d=0.5,adelay={int(start[4] * 1000)}:all=1[mc]")
f.append(f"[ma][mb][mc]amix=inputs=3:normalize=0,volume=0.8,apad=whole_dur={total}[mus0]")
f.append("[mus0][sfx]amix=inputs=2:normalize=0:weights='1 0.8'[bed];[bed][key]sidechaincompress=threshold=0.03:ratio=5:attack=8:release=220[low]")
f.append(f"[low][say]amix=inputs=2:normalize=0,loudnorm=I=-14:TP=-1.5:LRA=9,aresample=48000,atrim=duration={total}[a]")
tmp = out.replace(".mp4", ".part.mp4")
subprocess.run(["ffmpeg", "-loglevel", "error", "-y", *args, "-filter_complex", ";".join(f), "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-crf", "22", "-preset", "medium", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", tmp], check=True)
Path(tmp).rename(out); print(f"{total:.2f}초")
