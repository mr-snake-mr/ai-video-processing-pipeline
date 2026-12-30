"""Original river, paper-fold and flyby effects."""
from pathlib import Path
import wave
import numpy as np

rate = 48000
time = np.arange(rate * 14) / rate
rng = np.random.default_rng(86)
mix = np.zeros((len(time), 2))

def band(t, frequency):
    return np.interp(t * frequency, np.arange(int(t[-1] * frequency) + 2),
                     rng.uniform(-1, 1, int(t[-1] * frequency) + 2))

def place(start, duration, pan, fn):
    offset = round(start * rate)
    t = time[:min(round(duration * rate), len(time) - offset)]
    shape = np.minimum(t * 55, 1) * np.minimum((t[-1] - t) * 25, 1)
    mix[offset:offset + len(t)] += (fn(t) * shape)[:, None] * np.sqrt([(1 - pan)/2, (1 + pan)/2])

for pan in (-.5, .5):
    place(0, 14, pan, lambda t: (band(t, 330) * .075 + band(t, 1300) * .11) *
          (1 + .8*np.exp(-((t-6.7)/2.4)**2)))
for i, start in enumerate((5.14, 5.49, 5.86, 6.23, 6.76)):
    place(start, .29, -.32+i*.12, lambda t: (.27*band(t, 5300)+.34*band(t, 740))*np.exp(-11*t))
place(6.82, 1.45, .24, lambda t: (.30*band(t, 450)+.16*band(t, 1200))*np.sin(np.pi*t/1.45)**1.4)
place(10.84, 1.7, -.38, lambda t: (.32*band(t, 480)+.15*band(t, 2350))*np.sin(np.pi*t/1.7)**2)
with wave.open(str(Path(__file__).with_name("foley.wav")), "wb") as output:
    output.setparams((2, 2, rate, 0, "NONE", "not compressed"))
    output.writeframes((mix * (.89 * 32767 / np.max(np.abs(mix)))).astype("<i2").tobytes())

