"""배경음악을 코드로 연주해서 audio/*.ogg로 만든다. 곡을 고친 뒤 다시 실행한다.

pip install numpy scipy, ffmpeg 필요
세 줄기(바닥, 북, 가락)를 따로 뽑고 게임이 상황에 맞춰 겹친다. 모두 가단조 5음이라 창문 끄는 소리와 어울린다.
"""
import subprocess
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt

SR, OUT = 44100, Path(__file__).parent.parent / "audio"
rng = np.random.default_rng(7)
hz = lambda m: 440 * 2 ** ((m - 69) / 12)


class Tape:
    """길이가 정해진 테이프. 끝을 넘긴 울림은 앞으로 이어 붙여서 끊김 없이 돈다."""
    def __init__(self, seconds): self.n = int(round(seconds * SR)); self.x = np.zeros((self.n, 2))
    def add(self, at, w, gain=1., pan=0.):
        i = (np.arange(len(w)) + int(round(at * SR))) % self.n
        np.add.at(self.x[:, 0], i, w * gain * np.sqrt((1 - pan) / 2)); np.add.at(self.x[:, 1], i, w * gain * np.sqrt((1 + pan) / 2))


def t(sec): return np.arange(int(sec * SR)) / SR
def filt(x, f, kind="low"): return sosfilt(butter(2, f, kind, fs=SR, output="sos"), x)
def ease(x, a=.004, r=.01):
    n = len(x); e = np.ones(n); k = int(a * SR); e[:k] = np.linspace(0, 1, k); j = int(r * SR); e[-j:] *= np.linspace(1, 0, j); return x * e
def rhodes(m, sec, v=1.):
    s, f = t(sec), hz(m); mod = 1.1 * v * np.exp(-s * 5) * np.sin(2 * np.pi * f * s)
    return ease((np.sin(2 * np.pi * f * s + mod) + .18 * np.sin(2 * np.pi * f * 4 * s) * np.exp(-s * 16)) * np.exp(-s * 1.5) * (1 + .12 * np.sin(2 * np.pi * 4.6 * s)))
def pad(m, sec):
    s, f = t(sec), hz(m); x = sum(2 * ((f * d * s + p) % 1) - 1 for d, p in ((1, 0), (1.004, .3), (.996, .6)))
    return ease(filt(x, 900), .5, .8) * .33
def bass(m, sec):
    s, f = t(sec), hz(m); x = np.tanh(1.8 * (np.sin(2 * np.pi * f * s) + .35 * np.sin(4 * np.pi * f * s)))
    return ease(x * np.exp(-s * 2.4), .005, .04)
def pluck(m, sec=.5):
    s, f = t(sec), hz(m); return ease((np.sin(2 * np.pi * f * s) + .4 * np.sin(6 * np.pi * f * s) * np.exp(-s * 25)) * np.exp(-s * 9))
def bell(m, sec=2.6):
    s, f = t(sec), hz(m); return ease((np.sin(2 * np.pi * f * s) + .35 * np.sin(2 * np.pi * f * 2.76 * s) * np.exp(-s * 6) + .2 * np.sin(2 * np.pi * f * 5.4 * s) * np.exp(-s * 14)) * np.exp(-s * 2.6))
def kick(): s = t(.32); return ease(np.sin(2 * np.pi * (46 * s + 5.2 * (1 - np.exp(-s * 32)))) * np.exp(-s * 11), .001)
def snare(): s = t(.24); return ease(.7 * filt(rng.normal(size=len(s)), 1500, "high") * np.exp(-s * 21) + .5 * np.sin(2 * np.pi * 190 * s) * np.exp(-s * 28), .001) * .55
def hat(d=60): s = t(.12); return ease(filt(rng.normal(size=len(s)), 7500, "high") * np.exp(-s * d), .001) * .4


def save(name, tape, peak):
    x = tape.x; x = np.tanh(x / np.abs(x).max() * 1.15); x *= peak / np.abs(x).max(); OUT.mkdir(exist_ok=True)
    raw = (x * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", str(OUT / f"{name}.ogg")], input=raw, check=True)
    print(name, f"{tape.n / SR:.2f}s rms {np.sqrt((x ** 2).mean()):.3f}")


# ---- 밤 근무: 108 BPM, 16마디 ----
beat = 60 / 108; bar = beat * 4; swing = .06 * beat
chords = [(45, (60, 64, 67, 71)), (41, (60, 64, 65, 69)), (48, (59, 64, 67, 72)), (43, (59, 62, 65, 69))] * 2 + [(38, (60, 65, 69, 72)), (45, (60, 64, 67, 71)), (41, (60, 65, 69, 72)), (40, (59, 62, 68, 71))] * 2
floor, drum, tune = Tape(bar * 16), Tape(bar * 16), Tape(bar * 16)
penta = [69, 72, 74, 76, 79, 81, 84, 86, 88]
phrase = [0, None, 2, 3, None, 4, 3, None, 2, None, 0, 2, None, 3, None, None], [4, None, 5, 4, None, 3, None, 2, 3, None, None, 2, 0, None, None, None], [5, None, 5, 6, None, 5, 4, None, 3, 4, None, 5, None, 7, None, 6], [4, None, 3, None, 2, 3, None, 4, None, None, 2, None, 0, None, None, None]
for b, (root, ch) in enumerate(chords):
    at = b * bar
    for m in ch: floor.add(at, pad(m, bar + .7), .10, rng.uniform(-.6, .6))
    for hit, v in ((0, 1), (1.5, .6), (2.75, .75)):
        for i, m in enumerate(ch): floor.add(at + hit * beat + i * .009, rhodes(m, 1.7, v), .15 * v, -.25 + i * .16)
    for hit, m, d in ((0, 0, .9), (.75, 0, .4), (1.5, 7, .5), (2, 0, .7), (2.75, 12, .35), (3.5, 10, .45)): floor.add(at + hit * beat, bass(root - 12 + m, d * beat + .12), .42)
    for hit in (0, 1.75, 2.5) if b % 2 else (0, 2): drum.add(at + hit * beat, kick(), .95)
    for hit in (1, 3): drum.add(at + hit * beat, snare(), .75)
    if b % 4 == 3:
        for hit in (3.5, 3.75): drum.add(at + hit * beat, snare(), .45)
    for i in range(8): drum.add(at + i * beat / 2 + (swing if i % 2 else 0), hat(28 if i == 7 else 70), .5 if i % 2 else .34, .25)
    for i, p in enumerate(phrase[b % 4]):
        if p is None: continue
        m = penta[p] + (0 if b < 8 else 12 * (i % 4 == 0)); w = pluck(m)
        for e in range(3): tune.add(at + i * beat / 4 + (swing if i % 2 else 0) + e * beat * .75, w, .34 * .42 ** e, (-.5, .5, 0)[e])
save("night_floor", floor, .62); save("night_drum", drum, .6); save("night_tune", tune, .5)

# ---- 새벽: 별을 잇는 동안, 66 BPM, 8마디 ----
beat = 60 / 66; bar = beat * 4; dawn = Tape(bar * 8)
for b, (root, ch) in enumerate([(45, (64, 67, 71, 72)), (41, (60, 64, 67, 69)), (38, (60, 65, 69, 72)), (43, (59, 62, 67, 69))] * 2):
    at = b * bar
    for m in ch: dawn.add(at, pad(m - 12, bar + 1), .16, rng.uniform(-.7, .7))
    dawn.add(at, rhodes(root, 3.4), .3)
    for i in range(8):
        if rng.random() < .82:
            m = ch[(i * 3 + b) % 4] + (12 if i % 3 == 1 else 0); w = bell(m)
            for e in range(3): dawn.add(at + i * beat / 2 + e * beat * .75, w, .15 * .45 ** e, (-.5, .5, 0)[(i + e) % 3])
save("dawn", dawn, .55)
