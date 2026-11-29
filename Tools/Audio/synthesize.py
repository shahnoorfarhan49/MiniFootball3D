"""Rebuild the original mono PCM stadium score and effects from the repository root."""
from array import array
from math import exp, pi, sin, tau
from pathlib import Path
import random
import sys
import wave

RATE = 22050
destination = Path(__file__).resolve().parents[2] / "Assets/MiniFootball/Audio"
destination.mkdir(exist_ok=True)


def write(name, seconds, sample):
    data = array('h')
    for index in range(round(seconds * RATE)):
        time = index / RATE
        envelope = min(1, time * 180, (seconds - time) * 120)
        value = sample(time) * envelope
        data.append(round(30000 * max(-1, min(1, value))))
    assert max(data) > 1000 and min(data) < -1000
    if sys.byteorder == 'big':
        data.byteswap()
    with wave.open(str(destination / (name + '.wav')), 'wb') as audio:
        audio.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        audio.writeframes(data.tobytes())


def terrace(seed, celebration):
    randomizer = random.Random(seed)
    low = middle = 0
    voices = [(randomizer.uniform(104, 210), randomizer.uniform(0, tau)) for _ in range(12)]

    def sample(t):
        nonlocal low, middle
        noise = randomizer.uniform(-1, 1)
        low += .038 * (noise - low)
        middle += .28 * (noise - middle)
        murmur = 1.9 * low + .32 * (middle - low)
        for frequency, phase in voices:
            cycle = t * frequency + .22 * sin(t * 3.1 + phase)
            chant = sin(tau * cycle + phase) + .38 * sin(2 * tau * cycle)
            murmur += .024 * chant * (.6 + .4 * sin(t * 2.3 + phase))
        if celebration:
            return murmur * min(1, t * 9) * exp(-max(0, t - .7) * 1.1)
        return murmur * (.52 + .16 * sin(t * tau / 8))
    return sample


write('Terrace', 8, terrace(5304, False))
write('GoalRoar', 2.5, terrace(7865, True))
rng = random.Random(837)
write('Boot', .18, lambda t: .9 * sin(tau * (76*t + .85*(1-exp(-43*t)))) * exp(-30*t) +
      .55 * rng.uniform(-1, 1) * exp(-115*t))
write('Whistle', .58, lambda t: .36*(sin(tau*2450*t + 2.3*sin(103*t)) + .6*sin(tau*2693*t)) *
      min(1, t*40) * exp(-max(0, t-.35)*12))
write('Select', .14, lambda t: .44*(sin(tau*658*t) + .28*sin(tau*987*t))*exp(-28*t))
notes = [0, 7, 10, 14, 3, 10, 14, 17, 5, 12, 15, 19, 2, 9, 12, 16]


def menu(t):
    beat = int(t / .5)
    phase = t % .5
    pitch = 146.83 * 2 ** (notes[beat % len(notes)] / 12)
    pluck = (sin(tau*pitch*phase) + .28*sin(2*tau*pitch*phase)) * exp(-7*phase) * min(1, phase*65)
    bass_phase = t % 2
    bass = sin(tau*73.415 * 2**(notes[beat//4*4]/12) * bass_phase) * exp(-2*bass_phase)
    return .27*pluck + .19*bass

write('ClubTheme', 8, menu)
