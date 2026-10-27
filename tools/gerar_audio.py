"""
Gera as musicas (estilo chiptune / 8-bit) e os efeitos sonoros do jogo, sintetizados do zero.
Nada aqui usa audio de terceiros, entao nao ha problema de direitos autorais.

Uso:  python3 tools/gerar_audio.py
Saida: Assets/LabirintoMinecraft/Audio/Musicas/*.wav e Assets/LabirintoMinecraft/Audio/Efeitos/*.wav
"""
import os
import random
import wave
import numpy as np

SR = 22050
RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "LabirintoMinecraft", "Audio")
DIR_MUS = os.path.join(RAIZ, "Musicas")
DIR_SFX = os.path.join(RAIZ, "Efeitos")
os.makedirs(DIR_MUS, exist_ok=True)
os.makedirs(DIR_SFX, exist_ok=True)

NOTAS = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}


def midi(nome):
    """'C4' -> numero MIDI."""
    n, o = nome[:-1], int(nome[-1])
    return 12 * (o + 1) + NOTAS[n]


def freq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


# ---------------------------------------------------------------------------
# Osciladores
# ---------------------------------------------------------------------------
def t_(dur):
    return np.arange(int(SR * dur)) / SR


def quadrada(f, dur, duty=0.5):
    fase = (t_(dur) * f) % 1.0
    return np.where(fase < duty, 1.0, -1.0)


def triangulo(f, dur):
    fase = (t_(dur) * f) % 1.0
    return 4 * np.abs(fase - 0.5) - 1


def senoide(f, dur):
    return np.sin(2 * np.pi * f * t_(dur))


def ruido(dur, seed=0):
    return np.random.default_rng(seed).uniform(-1, 1, int(SR * dur))


def envelope(n, ataque=0.005, release=0.04, sustain=1.0):
    env = np.full(n, sustain)
    a = min(n, int(SR * ataque))
    r = min(n - a, int(SR * release))
    if a:
        env[:a] = np.linspace(0, sustain, a)
    if r:
        env[n - r:] = np.linspace(sustain, 0, r)
    return env


def decaimento(n, tempo=0.2):
    return np.exp(-np.arange(n) / (SR * tempo))


def salvar(caminho, sinal, normalizar=0.85):
    sinal = np.asarray(sinal, dtype=float)
    pico = np.max(np.abs(sinal)) or 1.0
    dados = (sinal / pico * normalizar * 32767).astype(np.int16)
    with wave.open(caminho, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(dados.tobytes())
    print(f"  {os.path.basename(caminho)}  ({len(sinal) / SR:.1f}s)")


# ---------------------------------------------------------------------------
# Compositor simples: progressao de acordes -> baixo, arpejo, melodia e bateria
# ---------------------------------------------------------------------------
ESCALAS = {
    "maior": [0, 2, 4, 5, 7, 9, 11],
    "menor": [0, 2, 3, 5, 7, 8, 10],
    "menor_harm": [0, 2, 3, 5, 7, 8, 11],
    "frigio_dom": [0, 1, 4, 5, 7, 8, 10],
}


def acorde(raiz, tipo):
    intervalos = {"M": [0, 4, 7], "m": [0, 3, 7], "dim": [0, 3, 6], "7": [0, 4, 7, 10]}[tipo]
    return [raiz + i for i in intervalos]


def musica(nome, bpm, tonica, escala, progressao, seed, estilo="normal", repeticoes=2):
    """progressao: lista de (grau_em_semitons, tipo). Cada acorde dura 1 compasso (4 tempos)."""
    rng = random.Random(seed)
    batida = 60.0 / bpm
    compasso = 4 * batida
    total = len(progressao) * compasso * repeticoes
    n_total = int(total * SR)
    mix = np.zeros(n_total + SR)
    base = midi(tonica)
    graus = ESCALAS[escala]

    def tocar(sinal, inicio, vol):
        i = int(inicio * SR)
        mix[i:i + len(sinal)] += sinal * vol

    # motivos de melodia (ritmos em tempos) reaproveitados para dar "cara" de musica
    ritmos = [[1, 0.5, 0.5, 1, 1], [0.5, 0.5, 0.5, 0.5, 2], [1.5, 0.5, 1, 1], [0.5, 0.5, 1, 0.5, 0.5, 1]]
    if estilo == "lento":
        ritmos = [[2, 2], [1, 1, 2], [3, 1]]
    motivos = []
    for _ in range(4):
        ritmo = rng.choice(ritmos)
        alturas = [rng.choice([0, 2, 4, 2, 1, 3, 5, 4]) for _ in ritmo]
        motivos.append((ritmo, alturas))
    forma = [0, 1, 0, 2, 0, 1, 3, 2]  # estrutura A B A C ...

    for rep in range(repeticoes):
        for c, (grau, tipo) in enumerate(progressao):
            t0 = (rep * len(progressao) + c) * compasso
            notas = acorde(base + grau, tipo)
            # Baixo (triangulo) em colcheias: raiz / quinta
            passos = 8 if estilo != "lento" else 4
            dur = compasso / passos
            for k in range(passos):
                m = notas[0] - 12 if k % 2 == 0 else notas[2] - 12
                s = triangulo(freq(m), dur * 0.95) * envelope(int(SR * dur * 0.95), release=0.02)
                tocar(s, t0 + k * dur, 0.55)
            # Arpejo (quadrada fininha) em semicolcheias
            if estilo != "lento":
                dur = compasso / 16
                for k in range(16):
                    m = notas[k % len(notas)] + 12
                    s = quadrada(freq(m), dur * 0.8, 0.125) * envelope(int(SR * dur * 0.8), release=0.01)
                    tocar(s, t0 + k * dur, 0.07)
            # Melodia (quadrada 25%) seguindo o motivo, ancorada nas notas do acorde
            ritmo, alturas = motivos[forma[c % len(forma)]]
            pos = 0.0
            raiz_idx = min(range(7), key=lambda i: abs((graus[i] - grau) % 12))
            for r, h in zip(ritmo, alturas):
                idx = raiz_idx + h
                m = base + 12 + graus[idx % 7] + 12 * (idx // 7)
                d = r * batida
                env = envelope(int(SR * d * 0.9), ataque=0.01, release=0.06)
                vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t_(d * 0.9))
                fase = np.cumsum(freq(m) * vib) / SR
                s = np.where(fase % 1.0 < 0.25, 1.0, -1.0) * env
                tocar(s, t0 + pos * batida, 0.22)
                pos += r
            # Bateria
            if estilo != "lento":
                for b in range(4):
                    tb = t0 + b * batida
                    if b in (0, 2):  # bumbo: seno com queda de frequencia
                        n = int(SR * 0.15)
                        f = np.linspace(140, 45, n)
                        tocar(np.sin(2 * np.pi * np.cumsum(f) / SR) * decaimento(n, 0.05), tb, 0.6)
                    else:  # caixa: ruido curto
                        n = int(SR * 0.12)
                        tocar(ruido(0.12, b + c) * decaimento(n, 0.03), tb, 0.25)
                    for h in (0, 0.5):  # chimbal
                        n = int(SR * 0.03)
                        tocar(ruido(0.03, b * 7 + c) * decaimento(n, 0.008), tb + h * batida, 0.12)

    mix = mix[:n_total]
    # micro fade nas pontas para o loop nao "estalar"
    f = int(SR * 0.01)
    mix[:f] *= np.linspace(0, 1, f)
    mix[-f:] *= np.linspace(1, 0, f)
    salvar(os.path.join(DIR_MUS, nome + ".wav"), mix)


def melodia_fixa(nome, bpm, notas, onda="quadrada", baixo=None):
    """notas: lista de (nome_nota ou None p/ pausa, duracao_em_tempos)."""
    batida = 60.0 / bpm
    total = sum(d for _, d in notas) * batida
    mix = np.zeros(int(total * SR) + SR)
    pos = 0.0
    for n, d in notas:
        dur = d * batida
        if n:
            f = freq(midi(n))
            s = (quadrada(f, dur, 0.25) if onda == "quadrada" else triangulo(f, dur))
            s = s * envelope(len(s), ataque=0.01, release=min(0.2, dur / 3))
            i = int(pos * SR)
            mix[i:i + len(s)] += s * 0.4
        pos += dur
    if baixo:
        pos = 0.0
        for n, d in baixo:
            dur = d * batida
            if n:
                s = triangulo(freq(midi(n)), dur) * envelope(int(SR * dur), release=0.1)
                i = int(pos * SR)
                mix[i:i + len(s)] += s * 0.5
            pos += dur
    salvar(os.path.join(DIR_MUS, nome + ".wav"), mix[:int(total * SR) + SR // 2])


# ---------------------------------------------------------------------------
# Efeitos sonoros
# ---------------------------------------------------------------------------
def sfx_notas(nome, notas, dur_nota, onda=quadrada, duty=0.5, cauda=0.0):
    partes = []
    for n in notas:
        f = freq(midi(n))
        s = onda(f, dur_nota, duty) if onda is quadrada else onda(f, dur_nota)
        partes.append(s * envelope(len(s), release=dur_nota / 3))
    sinal = np.concatenate(partes + [np.zeros(int(SR * cauda))])
    salvar(os.path.join(DIR_SFX, nome + ".wav"), sinal, 0.7)


def sfx_varredura(nome, f0, f1, dur, duty=0.5, vibrato=0.0):
    n = int(SR * dur)
    f = np.geomspace(f0, f1, n)
    if vibrato:
        f = f * (1 + vibrato * np.sin(2 * np.pi * 12 * np.arange(n) / SR))
    fase = np.cumsum(f) / SR
    s = np.where(fase % 1.0 < duty, 1.0, -1.0) * envelope(n, release=dur / 3)
    salvar(os.path.join(DIR_SFX, nome + ".wav"), s, 0.6)


def sfx_explosao(nome, dur=0.7):
    n = int(SR * dur)
    r = ruido(dur, 3)
    # filtro passa-baixa simples (media movel) para deixar o ruido "grave"
    k = 12
    r = np.convolve(r, np.ones(k) / k, mode="same")
    f = np.linspace(90, 30, n)
    grave = np.sin(2 * np.pi * np.cumsum(f) / SR)
    salvar(os.path.join(DIR_SFX, nome + ".wav"), (r * 1.5 + grave * 0.8) * decaimento(n, 0.18), 0.8)


def sfx_sino(nome):
    partes = []
    for f in (1760, 2349):
        n = int(SR * 0.35)
        s = (senoide(f, 0.35) + 0.4 * senoide(f * 2.7, 0.35)) * decaimento(n, 0.1)
        partes.append(s)
    salvar(os.path.join(DIR_SFX, nome + ".wav"), np.concatenate(partes), 0.6)


def sfx_portal(nome, dur=1.2):
    n = int(SR * dur)
    r = ruido(dur, 9)
    f = np.geomspace(200, 1600, n)
    tom = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.5 + np.sin(2 * np.pi * np.cumsum(f * 1.5) / SR) * 0.3
    k = 6
    r = np.convolve(r, np.ones(k) / k, mode="same")
    env = np.sin(np.linspace(0, np.pi, n))
    salvar(os.path.join(DIR_SFX, nome + ".wav"), (tom + r * 0.4) * env, 0.6)


def sfx_chiado(nome, dur=0.5):
    n = int(SR * dur)
    r = ruido(dur, 4) * np.linspace(0.3, 1, n)
    batida = np.sin(2 * np.pi * np.cumsum(np.linspace(120, 40, n)) / SR) * decaimento(n, 0.08)
    salvar(os.path.join(DIR_SFX, nome + ".wav"), r * 0.5 * envelope(n, release=0.05) + batida, 0.7)


def main():
    print("Musicas...")
    musica("musica_menu", 96, "G3", "maior", [(0, "M"), (4, "m"), (9, "m"), (5, "M")] * 2, seed=7)
    musica("musica_fase1_floresta", 120, "C3", "maior",
           [(0, "M"), (9, "m"), (5, "M"), (7, "M"), (0, "M"), (4, "m"), (5, "M"), (7, "M")], seed=11)
    musica("musica_fase2_deserto", 108, "D3", "frigio_dom",
           [(0, "M"), (1, "M"), (0, "M"), (10, "m"), (0, "M"), (1, "M"), (5, "m"), (0, "M")], seed=23)
    musica("musica_fase3_nether", 140, "A2", "menor_harm",
           [(0, "m"), (8, "M"), (5, "m"), (7, "M"), (0, "m"), (3, "M"), (5, "m"), (7, "7")], seed=31)
    melodia_fixa("musica_game_over", 70, [
        ("E4", 1), ("D#4", 1), ("D4", 1), ("C#4", 1), ("C4", 3), (None, 1),
        ("A3", 1), ("C4", 1), ("B3", 1), ("G#3", 1), ("A3", 4), (None, 2),
    ], onda="quadrada", baixo=[("A2", 4), ("F2", 4), ("D2", 4), ("E2", 2), ("A1", 4)])
    melodia_fixa("musica_vitoria", 132, [
        ("C5", 0.5), ("C5", 0.5), ("C5", 0.5), ("C5", 1), ("G#4", 1), ("A#4", 1), ("C5", 0.67), ("A#4", 0.33),
        ("C5", 3), (None, 1), ("G4", 0.5), ("C5", 0.5), ("E5", 0.5), ("G5", 1.5), ("E5", 0.5), ("G5", 3),
    ], baixo=[("C3", 2), ("G#2", 2), ("A#2", 2), ("C3", 3), ("C3", 2), ("E3", 2), ("G3", 3), ("C3", 2)])

    print("Efeitos sonoros...")
    sfx_notas("sfx_diamante_ponto", ["B5", "E6"], 0.08, cauda=0.1)
    sfx_notas("sfx_maca_vida", ["C5", "E5", "G5", "C6"], 0.07, onda=triangulo, cauda=0.1)
    sfx_varredura("sfx_pocao_velocidade", 300, 1400, 0.35, duty=0.25)
    sfx_sino("sfx_relogio_tempo")
    sfx_explosao("sfx_tnt_dano")
    sfx_varredura("sfx_teia_lentidao", 700, 140, 0.5, duty=0.5, vibrato=0.08)
    sfx_chiado("sfx_creeper_dano")
    sfx_portal("sfx_portal")
    sfx_notas("sfx_portal_trancado", ["C3", "C3"], 0.1, duty=0.5, cauda=0.05)
    sfx_notas("sfx_alerta_tempo", ["A5"], 0.06, duty=0.5)
    print("Pronto!")


if __name__ == "__main__":
    main()
