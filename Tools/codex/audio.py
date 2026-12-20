"""CC0 1.0. Run from repository root with Python 3."""
import wave
import struct
from math import sin, cos, exp, sqrt, tanh, tau

BANK = [
    ["engine_jet_loop", 3, "Jet motoru"],
    ["engine_heli_loop", 3, "Helikopter rotoru"],
    ["engine_ground_loop", 3, "Dizel motor ve palet"],
    ["fire_cannon", 1.6, "Tank topu"],
    ["fire_mg", 0.68, "Beş atımlık makineli tüfek salvosu"],
    ["fire_aa", 0.92, "Uçaksavar topu"],
    ["missile_launch", 1.36, "Füze ateşleme"],
    ["missile_flyby", 1.52, "Yakından geçen füze"],
    ["explosion_small", 1.12, "Hafif hedef patlaması"],
    ["explosion_large", 2.8, "Ağır hedef patlaması"],
    ["ui_click", 0.07, "Düğme tıklaması"],
    ["ui_confirm", 0.32, "Emir onayı"],
    ["ui_error", 0.36, "Geçersiz emir"]
]
RATE = 44100


def s(cycles):
    return sin(tau * cycles)


def sample(k, t, w, h, m, b):
    # Periodic tonal layers. Ease turbulent noise out only at the seam.
    if k < 3:
        a = sin(1.57079632679 * min(1, t*250, (3-t)*250))**2
    if k == 0:
        p = 873*t + 0.55*s(t)
        return 0.23*s(p)+0.09*s(2*p)+0.35*s(93*t)+a*(0.44*b+0.46*m+0.26*h+0.1*w)*(1+0.09*s(2*t))
    if k == 1:
        r = 16*t + 0.026*s(2*t)
        beat = (0.5-0.5*cos(tau*r))**5
        return 0.26*s(64*t)+0.11*s(433*t)+beat*(1.1*s(5*r)+0.55*s(9*r))+a*(0.19*b+0.11*m+beat*(0.62*m+0.36*h))
    if k == 2:
        d = 36*t + 0.07*s(t)
        track = (0.5-0.5*cos(tau*23*t))**12
        return tanh(0.76*s(2*d)+0.52*s(3*d)+0.3*s(5*d)+0.16*s(7*d)+a*(0.26*b+0.14*m+track*(0.48*h+0.3*w)))
    if k <= 5:
        u = t
        f = 54
        speed = 1
        if k == 4:
            u = t-min(4,int(t*12))/12
            f = 154
            speed = 5
        if k == 5:
            f = 93
            speed = 2
        v = speed*u
        body = s(f*u+1.8*(1-exp(-45*v)))*exp(-9*v)
        crack = (w+0.6*h)*exp(-65*v)
        tail = (0.72*b+0.43*m+0.14*h)*exp(-3.6*v)
        return min(1,u*2200)*tanh(1.6*body+1.8*crack+tail)
    if k == 6:
        return (1.3*s(85*t+3*s(2*t))+w)*exp(-29*t)+(0.82*m+0.45*h+0.42*b+0.24*s(310*t+450*t*t))*(1-exp(-42*t))*exp(-2.9*t)
    if k == 7:
        x = t-0.72
        p = 755*x-279*sqrt(x*x+0.014)
        return (0.44*s(p)+0.16*s(2*p)+0.44*m+0.55*h+0.2*w+0.28*b)/(1+30*x*x)
    if k <= 9:
        v = t
        f = 42
        if k == 8:
            v = 2.5*t
            f = 80
        roll = (1+0.26*s(7*v)+0.18*s(11*v))*b
        return tanh((w+h)*exp(-33*v)+m*exp(-5*v)+roll*exp(-1.86*v)+1.3*s(f*t+2*(1-exp(-31*v)))*exp(-6*v))
    if k == 10:
        return (s(1420*t)+0.46*s(2310*t)+0.35*w)*exp(-79*t)
    if k == 11:
        u = max(0,t-0.085)
        return s(784*t)*exp(-21*t)+min(1,400*u)*(s(1176*u)+0.18*s(2352*u))*exp(-16*u)
    u = t
    if t >= 0.16:
        u = t-0.16
    return min(1,300*u)*tanh(1.5*s(246*u-155*u*u)+0.5*s(492*u))*exp(-24*u)


def render(k, duration):
    n = round(duration*RATE)
    seed = 7351+k
    low = mid = high = 0
    data = []
    for i in range(n):
        # Park-Miller noise and three one-pole filters
        seed = seed*16807 % 2147483647
        w = seed/1073741824-1
        low += 0.018*(w-low)
        mid += 0.105*(w-mid)
        high += 0.51*(w-high)
        t = i*duration/(n-1)
        y = sample(k,t,w,2*(high-mid),4*(mid-low),10*low)
        if k >= 3:
            y *= min(1,t*1600,(duration-t)*40)
        data.append(y)
    data[0] = data[-1] = 0
    gain = 29203/max(map(abs,data))
    return [round(y*gain) for y in data]


if __name__ == "__main__":
    for k, (name, duration, _) in enumerate(BANK):
        pcm = render(k, duration)
        with wave.open("Assets/Audio/Codex/"+name+".wav", "wb") as out:
            out.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
            out.writeframes(struct.pack("<%dh" % len(pcm), *pcm))
