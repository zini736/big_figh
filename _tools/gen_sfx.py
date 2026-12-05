# -*- coding: utf-8 -*-
"""程序生成 8-bit 风格占位音效，输出到 Unity 工程的 Resources/Audio 下。

用法：
    python gen_sfx.py

所有音效都以同名 WAV 覆盖，以后换真人素材时直接替换文件即可，代码不用改。
"""
import os
import wave

import numpy as np

SR = 44100
rng = np.random.default_rng(20261205)

OUT_SFX = r"D:\游开项目\Sujiang\Assets\Resources\Audio\SFX"
OUT_BGM = r"D:\游开项目\Sujiang\Assets\Resources\Audio\BGM"


def write_wav(path, data, peak=0.9):
    data = np.asarray(data, dtype=np.float64)
    m = float(np.max(np.abs(data))) if data.size else 0.0
    if m > 1e-9:
        data = data * (peak / m)
    pcm = np.clip(data, -1.0, 1.0)
    pcm = (pcm * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def t_axis(dur):
    return np.arange(int(SR * dur), dtype=np.float64) / SR


def noise(n):
    return rng.uniform(-1.0, 1.0, n)


def square(phase):
    return np.where(np.mod(phase, 1.0) < 0.5, 1.0, -1.0)


def sweep_phase(f0, f1, dur):
    t = t_axis(dur)
    freq = f0 * (f1 / f0) ** (t / dur)
    return np.cumsum(freq) / SR, t


# ---------------- 音效 ----------------

def gunshot(dur=0.13, f0=900.0, f1=120.0, decay=30.0):
    t = t_axis(dur)
    n = t.size
    ph, _ = sweep_phase(f0, f1, dur)

    body = square(ph) * np.exp(-t * decay) * 0.45
    burst = noise(n) * np.exp(-t * 60.0) * 0.85
    click = np.exp(-t * 400.0) * 0.6

    return body + burst + click


def hit(dur=0.07, f=1900.0):
    t = t_axis(dur)
    n = t.size
    ph = np.cumsum(np.full(n, f)) / SR

    ping = np.sin(2.0 * np.pi * ph) * np.exp(-t * 70.0) * 0.6
    click = noise(n) * np.exp(-t * 200.0) * 0.5

    return ping + click


def enemy_die(dur=0.45):
    t = t_axis(dur)
    n = t.size
    ph, _ = sweep_phase(420.0, 70.0, dur)

    tone = square(ph) * np.exp(-t * 5.5) * 0.4
    breath = noise(n) * np.exp(-t * 3.0) * 0.35
    flutter = 1.0 + 0.25 * np.sin(2.0 * np.pi * 13.0 * t)

    return (tone + breath) * flutter


def player_hurt(dur=0.28):
    t = t_axis(dur)
    n = t.size
    ph, _ = sweep_phase(220.0, 60.0, dur)

    tone = square(ph) * np.exp(-t * 9.0) * 0.5
    thud = noise(n) * np.exp(-t * 18.0) * 0.45

    return tone + thud


def jump(dur=0.12):
    t = t_axis(dur)
    ph, _ = sweep_phase(320.0, 760.0, dur)
    return square(ph) * np.exp(-t * 18.0) * 0.5


def dash(dur=0.18):
    t = t_axis(dur)
    n = t.size
    ph, _ = sweep_phase(180.0, 900.0, dur)

    whoosh = noise(n) * np.exp(-t * 9.0) * 0.5
    air = np.sin(2.0 * np.pi * ph) * np.exp(-t * 10.0) * 0.3

    return whoosh + air


def clear(dur=0.95):
    notes = [523.25, 659.25, 783.99, 1046.5]
    step = 0.12

    out = np.zeros(int(SR * dur), dtype=np.float64)

    for i, f in enumerate(notes):
        start = int(SR * i * step)
        if start >= out.size:
            break
        seg_len = out.size - start
        tt = np.arange(seg_len) / SR
        ph = np.cumsum(np.full(seg_len, f)) / SR
        tone = square(ph) * np.exp(-tt * 6.0) * 0.3
        out[start:] += tone

    return out


def button(dur=0.05):
    t = t_axis(dur)
    ph, _ = sweep_phase(1300.0, 800.0, dur)
    return square(ph) * np.exp(-t * 55.0) * 0.4


def bgm(dur=16.0):
    t = t_axis(dur)
    n = t.size

    # 低频铺底：两个频率都在 16 秒内正好跑完整数个周期，循环无缝
    drone = np.sin(2.0 * np.pi * 55.0 * t) * 0.16 + np.sin(2.0 * np.pi * 82.5 * t) * 0.10
    swell = 0.75 + 0.25 * np.sin(2.0 * np.pi * t / dur)
    out = drone * swell

    # 稀疏的五声音阶点缀
    pentatonic = [261.63, 293.66, 329.63, 392.00, 440.00]
    picker = np.random.default_rng(7)

    for start in np.arange(1.0, dur - 1.5, 2.0):
        f = float(pentatonic[int(picker.integers(0, len(pentatonic)))])
        idx = int(start * SR)
        seg_len = min(int(1.2 * SR), n - idx)
        if seg_len <= 0:
            continue
        tt = np.arange(seg_len) / SR
        ph = np.cumsum(np.full(seg_len, f)) / SR
        out[idx:idx + seg_len] += np.sin(2.0 * np.pi * ph) * np.exp(-tt * 4.0) * 0.12

    # 一层很轻的噪声，避免太电
    out += noise(n) * 0.012

    return out * 0.5


SOUNDS = {
    "shoot": (lambda: gunshot(0.13, 900.0, 120.0, 30.0), 0.75),
    "enemy_shoot": (lambda: gunshot(0.16, 520.0, 90.0, 26.0), 0.55),
    "hit": (lambda: hit(), 0.6),
    "enemy_die": (lambda: enemy_die(), 0.7),
    "player_hurt": (lambda: player_hurt(), 0.8),
    "dash": (lambda: dash(), 0.45),
    "clear": (lambda: clear(), 0.8),
    "button": (lambda: button(), 0.4),
}


def main():
    os.makedirs(OUT_SFX, exist_ok=True)
    os.makedirs(OUT_BGM, exist_ok=True)

    for name, (factory, peak) in SOUNDS.items():
        path = os.path.join(OUT_SFX, name + ".wav")
        write_wav(path, factory(), peak=peak)
        print("SFX  " + os.path.basename(path))

    path = os.path.join(OUT_BGM, "bgm_level.wav")
    write_wav(path, bgm(), peak=0.32)
    print("BGM  " + os.path.basename(path))

    print("完成")


if __name__ == "__main__":
    main()
