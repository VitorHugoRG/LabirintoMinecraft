"""
Gera as texturas (pixel art 16x16 estilo Minecraft) e os modelos 3D (.obj com UV)
usados no jogo.

Uso:  python3 tools/gerar_modelos_texturas.py
Saida: Assets/LabirintoMinecraft/Texturas/*.png  e  Assets/LabirintoMinecraft/Modelos/*.obj (+ textura do modelo)

Como os modelos funcionam:
  * Modelos de "blocos" (Steve, Creeper, Arvore, TNT, Tocha, Cacto) sao formados por caixas.
    Cada face de cada caixa recebe uma regiao propria dentro de um atlas de textura (mapeamento UV).
  * Modelos de "item" (Diamante, Maca, Pocao, Relogio, Teia, Flor) sao feitos igual ao Minecraft:
    um desenho 16x16 em pixel art onde cada pixel vira um pequeno cubo (voxel) extrudado.
    A frente/verso de cada voxel aponta para o pixel correspondente na textura.
Todos os .obj podem ser abertos no Blender (File > Import > Wavefront .obj).
"""
import os
import random
from PIL import Image

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "LabirintoMinecraft")
DIR_TEX = os.path.join(RAIZ, "Texturas")
DIR_MOD = os.path.join(RAIZ, "Modelos")
os.makedirs(DIR_TEX, exist_ok=True)
os.makedirs(DIR_MOD, exist_ok=True)


# ---------------------------------------------------------------------------
# Utilidades de cor / pintura
# ---------------------------------------------------------------------------
def clamp(v):
    return max(0, min(255, int(v)))


def var(cor, rng, amp=0.08):
    """Variacao aleatoria de brilho, para dar o aspecto 'ruidoso' das texturas do Minecraft."""
    f = 1.0 + rng.uniform(-amp, amp)
    return (clamp(cor[0] * f), clamp(cor[1] * f), clamp(cor[2] * f), 255)


def nova(w, h, cor=(0, 0, 0, 0)):
    return Image.new("RGBA", (w, h), cor)


def ruido(w, h, cores, seed, amp=0.06):
    rng = random.Random(seed)
    img = nova(w, h)
    for y in range(h):
        for x in range(w):
            img.putpixel((x, y), var(rng.choice(cores), rng, amp))
    return img


def de_ascii(linhas, paleta, w=None, h=None, seed=0, amp=0.05):
    """Converte uma 'arte ASCII' em imagem. '.' = transparente."""
    rng = random.Random(seed)
    h = h or len(linhas)
    w = w or max(len(l) for l in linhas)
    img = nova(w, h)
    for y, linha in enumerate(linhas[:h]):
        for x, c in enumerate(linha.ljust(w, ".")[:w]):
            if c in paleta:
                img.putpixel((x, y), var(paleta[c], rng, amp))
    return img


# ---------------------------------------------------------------------------
# Texturas de blocos 16x16
# ---------------------------------------------------------------------------
def tex_grama(seed=1):
    return ruido(16, 16, [(93, 156, 52), (106, 170, 60), (82, 140, 45), (116, 180, 66)], seed)


def tex_terra(seed=2):
    return ruido(16, 16, [(134, 96, 67), (121, 85, 58), (150, 108, 74), (110, 78, 52)], seed)


def tex_folhas(seed=3):
    rng = random.Random(seed)
    img = ruido(16, 16, [(60, 120, 35), (48, 104, 28), (72, 136, 42)], seed)
    for _ in range(26):  # "buracos" escuros das folhas
        img.putpixel((rng.randrange(16), rng.randrange(16)), (28, 66, 18, 255))
    return img


def tex_tronco_lado(seed=4):
    rng = random.Random(seed)
    img = nova(16, 16)
    for x in range(16):
        base = [(104, 83, 50), (88, 69, 41), (117, 94, 58)][x % 3 if x % 5 else 1]
        for y in range(16):
            img.putpixel((x, y), var(base, rng, 0.07))
    return img


def tex_tronco_topo(seed=5):
    rng = random.Random(seed)
    img = nova(16, 16)
    for y in range(16):
        for x in range(16):
            d = max(abs(x - 7.5), abs(y - 7.5))
            if d > 6.5:
                c = (104, 83, 50)
            else:
                c = (176, 144, 90) if int(d) % 2 == 0 else (150, 120, 72)
            img.putpixel((x, y), var(c, rng, 0.05))
    return img


def tex_pedregulho(seed=6):
    rng = random.Random(seed)
    img = ruido(16, 16, [(120, 120, 120), (110, 110, 110)], seed)
    for _ in range(14):  # pedras arredondadas com contorno escuro
        cx, cy, r = rng.randrange(16), rng.randrange(16), rng.choice([2, 3])
        tom = rng.choice([(140, 140, 140), (128, 128, 128), (100, 100, 100)])
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                    borda = (x - cx) ** 2 + (y - cy) ** 2 > (r - 1) ** 2
                    img.putpixel((x % 16, y % 16), var((70, 70, 70) if borda else tom, rng, 0.05))
    return img


def tex_areia(seed=7):
    return ruido(16, 16, [(219, 207, 163), (210, 197, 152), (226, 216, 175)], seed, 0.03)


def tex_arenito(seed=8):
    rng = random.Random(seed)
    img = nova(16, 16)
    for y in range(16):
        faixa = (216, 202, 155) if y < 4 else (205, 190, 140) if y % 4 else (186, 170, 120)
        for x in range(16):
            img.putpixel((x, y), var(faixa, rng, 0.03))
    return img


def tex_netherrack(seed=9):
    return ruido(16, 16, [(111, 54, 52), (97, 38, 38), (130, 66, 62), (84, 30, 30)], seed)


def tex_tijolo_nether(seed=10):
    rng = random.Random(seed)
    img = nova(16, 16)
    for y in range(16):
        for x in range(16):
            linha = y // 4
            off = 4 if linha % 2 else 0
            junta = (y % 4 == 3) or ((x + off) % 8 == 7)
            c = (30, 14, 18) if junta else (68, 32, 38)
            img.putpixel((x, y), var(c, rng, 0.08))
    return img


def tex_obsidiana(seed=11):
    rng = random.Random(seed)
    img = ruido(16, 16, [(20, 18, 30), (16, 14, 24), (30, 24, 46)], seed)
    for _ in range(10):
        img.putpixel((rng.randrange(16), rng.randrange(16)), (70, 50, 110, 255))
    return img


def tex_portal(seed=12):
    import math
    rng = random.Random(seed)
    img = nova(16, 16)
    for y in range(16):
        for x in range(16):
            v = math.sin(x * 0.8 + y * 0.4) + math.sin(y * 0.9 - x * 0.3)
            t = (v + 2) / 4
            c = (int(90 + 120 * t), int(20 + 40 * t), int(170 + 80 * t))
            img.putpixel((x, y), var(c, rng, 0.05))
    return img


def tex_pedra_luminosa(seed=13):
    return ruido(16, 16, [(250, 214, 120), (200, 150, 70), (255, 235, 160), (160, 110, 50)], seed)


# ---------------------------------------------------------------------------
# Pinturas das faces dos modelos de blocos
# ---------------------------------------------------------------------------
PELE = (196, 146, 112)
CABELO = (66, 43, 24)
CAMISA = (0, 168, 168)
CALCA = (58, 56, 160)
SAPATO = (96, 96, 96)


def p_cor(cor, amp=0.06):
    def f(w, h, seed):
        return ruido(w, h, [cor], seed, amp)
    return f


def p_rosto_steve(w, h, seed):
    return de_ascii([
        "HHHHHHHH",
        "HHHHHHHH",
        "HSSSSSSH",
        "SSSSSSSS",
        "SWBSSBWS",
        "SSSNNSSS",
        "SSMMMMSS",
        "SSSSSSSS",
    ], {"H": CABELO, "S": PELE, "W": (240, 240, 240), "B": (72, 56, 150), "N": (150, 100, 76), "M": (110, 64, 48)}, seed=seed)


def p_lado_cabeca(w, h, seed):
    return de_ascii(["HHHHHHHH", "HHHHHHHH", "HHHHHSSS", "HHHHSSSS", "HHHSSSSS", "HHSSSSSS", "HHSSSSSS", "HHSSSSSS"],
                    {"H": CABELO, "S": PELE}, seed=seed)


def p_braco(w, h, seed):
    linhas = ["C" * w] * 4 + ["S" * w] * (h - 4)
    return de_ascii(linhas, {"C": CAMISA, "S": PELE}, seed=seed)


def p_perna(w, h, seed):
    linhas = ["P" * w] * (h - 2) + ["Z" * w] * 2
    return de_ascii(linhas, {"P": CALCA, "Z": SAPATO}, seed=seed)


def p_tronco_steve(w, h, seed):
    linhas = ["CCCSSCCC", "CCCCCCCC"] + ["CCCCCCCC"] * (h - 2)
    return de_ascii(linhas, {"C": CAMISA, "S": PELE}, w=w, h=h, seed=seed)


VERDES_CREEPER = [(94, 168, 76), (72, 140, 58), (120, 190, 98), (60, 120, 50), (150, 205, 130)]


def p_creeper(w, h, seed):
    return ruido(w, h, VERDES_CREEPER, seed, 0.03)


def p_rosto_creeper(w, h, seed):
    img = p_creeper(w, h, seed)
    rosto = ["........", ".EE..EE.", ".EE..EE.", "...MM...", "..MMMM..", "..MMMM..", "..M..M..", "........"]
    for y, l in enumerate(rosto):
        for x, c in enumerate(l):
            if c != ".":
                img.putpixel((x, y), (22, 32, 22, 255))
    return img


def p_tnt_lado(w, h, seed):
    rng = random.Random(seed)
    img = nova(16, 16)
    letras = ["###.#..#.###", ".#..##.#..#.", ".#..#.##..#.", ".#..#..#..#.", ".#..#..#..#."]
    for y in range(16):
        for x in range(16):
            if 5 <= y <= 10:
                c = (230, 230, 230)
            else:
                c = (210, 56, 32) if x % 4 else (170, 36, 22)
            img.putpixel((x, y), var(c, rng, 0.05))
    for y, l in enumerate(letras):
        for x, ch in enumerate(l):
            if ch == "#":
                img.putpixel((2 + x, 6 + y), (20, 20, 20, 255))
    return img


def p_tnt_topo(w, h, seed):
    rng = random.Random(seed)
    img = nova(16, 16)
    for y in range(16):
        for x in range(16):
            borda = x in (0, 15) or y in (0, 15)
            c = (170, 36, 22) if borda else (200, 60, 40)
            if 6 <= x <= 9 and 6 <= y <= 9:
                c = (60, 60, 60)
            img.putpixel((x, y), var(c, rng, 0.05))
    return img


def p_cacto_lado(w, h, seed):
    rng = random.Random(seed)
    img = nova(w, h)
    for y in range(h):
        for x in range(w):
            c = (82, 142, 46) if x % 4 else (52, 100, 30)
            img.putpixel((x, y), var(c, rng, 0.05))
    for _ in range(10):
        img.putpixel((rng.randrange(w), rng.randrange(h)), (230, 230, 170, 255))
    return img


def p_cacto_topo(w, h, seed):
    rng = random.Random(seed)
    img = nova(w, h)
    for y in range(h):
        for x in range(w):
            borda = x in (0, w - 1) or y in (0, h - 1)
            img.putpixel((x, y), var((52, 100, 30) if borda else (110, 170, 70), rng, 0.05))
    return img


def wrap(tex_fn):
    """Usa uma textura de bloco 16x16 como pintura de face."""
    def f(w, h, seed):
        return tex_fn(seed).resize((w, h), Image.NEAREST)
    return f


# ---------------------------------------------------------------------------
# Construcao de malha (OBJ)
# ---------------------------------------------------------------------------
# Cada face: (normal, vetor 'direita', vetor 'cima'), com direita x cima = normal (anti-horario visto de fora).
FACES = {
    "px": ((1, 0, 0), (0, 0, -1), (0, 1, 0)),
    "nx": ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),
    "py": ((0, 1, 0), (1, 0, 0), (0, 0, -1)),
    "ny": ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
    "pz": ((0, 0, 1), (1, 0, 0), (0, 1, 0)),
    "nz": ((0, 0, -1), (-1, 0, 0), (0, 1, 0)),
}


class Malha:
    def __init__(self):
        self.v, self.vt, self.vn, self.f = [], [], [], []

    def quad(self, centro, normal, direita, cima, meia_l, meia_a, uv):
        """uv = (u0, v0, u1, v1) em coordenadas 0..1 (origem em baixo, como no OBJ/Unity)."""
        cx, cy, cz = centro
        base = len(self.v)
        cantos = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        u0, v0, u1, v1 = uv
        uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        for (sr, su), (tu, tv) in zip(cantos, uvs):
            p = [c + sr * meia_l * d + su * meia_a * u for c, d, u in zip((cx, cy, cz), direita, cima)]
            self.v.append(p)
            self.vt.append((tu, tv))
        self.vn.append(normal)
        n = len(self.vn)
        self.f.append([(base + i + 1, base + i + 1, n) for i in range(4)])

    def salvar(self, caminho, nome, escala=1 / 16):
        with open(caminho, "w") as arq:
            arq.write(f"# Modelo '{nome}' - gerado por tools/gerar_modelos_texturas.py\n")
            arq.write(f"# {len(self.v)} vertices, {len(self.f)} faces (quads)\no {nome}\n")
            for x, y, z in self.v:
                arq.write(f"v {x * escala:.5f} {y * escala:.5f} {z * escala:.5f}\n")
            for u, v in self.vt:
                arq.write(f"vt {u:.6f} {v:.6f}\n")
            for x, y, z in self.vn:
                arq.write(f"vn {x} {y} {z}\n")
            for face in self.f:
                arq.write("f " + " ".join(f"{a}/{b}/{c}" for a, b, c in face) + "\n")


class Atlas:
    """Empacota as pinturas das faces lado a lado numa imagem (atlas de textura)."""

    def __init__(self, largura=128):
        self.largura = largura
        self.itens = {}
        self.x = self.y = self.alt_linha = 0
        self.pinturas = []

    def regiao(self, chave, w, h, pintor, seed):
        k = (chave, w, h)
        if k not in self.itens:
            if self.x + w > self.largura:
                self.x, self.y, self.alt_linha = 0, self.y + self.alt_linha + 1, 0
            self.itens[k] = (self.x, self.y, w, h)
            self.pinturas.append((self.x, self.y, pintor(w, h, seed)))
            self.x += w + 1
            self.alt_linha = max(self.alt_linha, h)
        return self.itens[k]

    def imagem(self):
        alt = 1
        while alt < self.y + self.alt_linha:
            alt *= 2
        img = nova(self.largura, alt)
        for x, y, pin in self.pinturas:
            img.paste(pin, (x, y))
        return img


def modelo_caixas(nome, caixas, largura_atlas=128):
    """caixas: lista de (x0,y0,z0,x1,y1,z1, {face: (chave, pintor)}). Unidades em pixels (16 px = 1 bloco)."""
    atlas = Atlas(largura_atlas)
    regs = []
    for i, (x0, y0, z0, x1, y1, z1, faces) in enumerate(caixas):
        tam = {"x": x1 - x0, "y": y1 - y0, "z": z1 - z0}
        for nome_face, (n, d, u) in FACES.items():
            chave, pintor = faces.get(nome_face, faces.get("*"))
            w = abs(d[0]) * tam["x"] + abs(d[1]) * tam["y"] + abs(d[2]) * tam["z"]
            h = abs(u[0]) * tam["x"] + abs(u[1]) * tam["y"] + abs(u[2]) * tam["z"]
            reg = atlas.regiao(chave, int(w), int(h), pintor, sum(map(ord, chave)))
            regs.append((i, nome_face, reg, w, h))
    img = atlas.imagem()
    W, H = img.size
    malha = Malha()
    for i, nome_face, (rx, ry, rw, rh), w, h in regs:
        x0, y0, z0, x1, y1, z1, _ = caixas[i]
        n, d, u = FACES[nome_face]
        c = [(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2]
        meio = [(x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2]
        centro = [c[k] + n[k] * meio[k] for k in range(3)]
        uv = (rx / W, 1 - (ry + rh) / H, (rx + rw) / W, 1 - ry / H)
        malha.quad(centro, n, d, u, w / 2, h / 2, uv)
    malha.salvar(os.path.join(DIR_MOD, nome + ".obj"), nome)
    img.save(os.path.join(DIR_MOD, nome + "_textura.png"))
    print(f"  modelo {nome}: {len(malha.f)} faces, atlas {W}x{H}")


def modelo_sprite(nome, sprite, profundidade=2):
    """Extruda um desenho 16x16: cada pixel visivel vira um voxel (igual aos itens do Minecraft)."""
    W, H = sprite.size
    cheio = lambda x, y: 0 <= x < W and 0 <= y < H and sprite.getpixel((x, y))[3] > 0
    malha = Malha()
    p = profundidade / 2
    for py in range(H):
        for px in range(W):
            if not cheio(px, py):
                continue
            x, y = px - W / 2 + 0.5, (H - 1 - py) + 0.5
            uv_pixel = (px / W, 1 - (py + 1) / H, (px + 1) / W, 1 - py / H)
            # parte central do pixel: usada nas laterais para nao "vazar" a cor do vizinho
            uv_meio = (px / W + 0.3 / W, 1 - (py + 0.7) / H, px / W + 0.7 / W, 1 - (py + 0.3) / H)
            malha.quad((x, y, p), *FACES["pz"], 0.5, 0.5, uv_pixel)
            # verso espelhado para que o desenho fique certo dos dois lados
            u0, v0, u1, v1 = uv_pixel
            malha.quad((x, y, -p), *FACES["nz"], 0.5, 0.5, (u1, v0, u0, v1))
            vizinhos = {"px": (px + 1, py), "nx": (px - 1, py), "py": (px, py - 1), "ny": (px, py + 1)}
            for face, (vx, vy) in vizinhos.items():
                if cheio(vx, vy):
                    continue
                n, d, u = FACES[face]
                centro = (x + n[0] * 0.5, y + n[1] * 0.5, 0)
                ml = 0.5 if face in ("py", "ny") else p
                ma = p if face in ("py", "ny") else 0.5
                malha.quad(centro, n, d, u, ml, ma, uv_meio)
    malha.salvar(os.path.join(DIR_MOD, nome + ".obj"), nome)
    sprite.save(os.path.join(DIR_MOD, nome + "_textura.png"))
    print(f"  modelo {nome}: {len(malha.f)} faces (voxel)")


# ---------------------------------------------------------------------------
# Desenhos (sprites) dos itens
# ---------------------------------------------------------------------------
SPR_DIAMANTE = [
    "................",
    "................",
    "................",
    "....kkkkkkkk....",
    "...kwwccccddk...",
    "..kwwccccccddk..",
    ".kkkkkkkkkkkkkk.",
    ".kcccwccccccddk.",
    "..kcccccccccdk..",
    "...kcccccccdk...",
    "....kcccccdk....",
    ".....kcccdk.....",
    "......kcdk......",
    ".......kk.......",
]
PAL_DIAMANTE = {"k": (14, 63, 58), "c": (74, 237, 217), "d": (26, 168, 160), "w": (213, 255, 246)}

SPR_MACA = [
    "................",
    "........b.......",
    ".......bgg......",
    "......bgggg.....",
    "....rrbrrrr.....",
    "...rrrrrrrrrr...",
    "..rwwrrrrrrrrr..",
    "..rwrrrrrrrrrr..",
    "..rwrrrrrrrrdr..",
    "..rrrrrrrrrrdr..",
    "..rrrrrrrrrddr..",
    "...rrrrrrrrdr...",
    "....rrrrrrdd....",
    ".....rr..rr.....",
]
PAL_MACA = {"b": (90, 60, 30), "g": (70, 160, 50), "r": (215, 30, 40), "w": (255, 190, 190), "d": (140, 15, 25)}

SPR_POCAO = [
    "................",
    "......kkkk......",
    "......kttk......",
    ".......kk.......",
    "......kggk......",
    "......kggk......",
    ".....kgggwk.....",
    "....kggggwgk....",
    "...kbbbbbbbbk...",
    "...kbwbbbbbbk...",
    "...kbwbbbbbbk...",
    "...kbbbbbbbbk...",
    "...kbbbbbbbdk...",
    "....kbbbbbdk....",
    ".....kkkkkk.....",
]
PAL_POCAO = {"k": (40, 40, 60), "t": (140, 100, 60), "g": (200, 220, 235), "w": (255, 255, 255),
             "b": (90, 200, 255), "d": (40, 120, 200)}

SPR_RELOGIO = [
    "................",
    "......yyyy......",
    "....yyddddyy....",
    "...yddssssddy...",
    "..ydsssksssssy..",
    "..ydssskssssdy..",
    ".ydssssksssssdy.",
    ".ydsssskkkkssdy.",
    ".ydssssssssssdy.",
    ".ydssssssssssdy.",
    "..ydsssssssssy..",
    "..yddsssssssdy..",
    "...yddssssddy...",
    "....yyddddyy....",
    "......yyyy......",
]
PAL_RELOGIO = {"y": (240, 200, 40), "d": (180, 130, 20), "s": (120, 170, 220), "k": (30, 30, 40)}

SPR_TEIA = [
    "w......w......w.",
    ".w.....w.....w..",
    "..w....w....w...",
    "...wwwwwwwwww...",
    "...ww..w...ww...",
    ".....w.w..w.....",
    "...w..www...w...",
    "wwwwwwwwwwwwwwww",
    "...w..www...w...",
    ".....w.w..w.....",
    "...ww..w...ww...",
    "...wwwwwwwwww...",
    "..w....w....w...",
    ".w.....w.....w..",
    "w......w......w.",
]
PAL_TEIA = {"w": (225, 225, 230)}

SPR_FLOR = [
    "................",
    "................",
    ".....rrrr.......",
    "....rrRRrr......",
    "....rRyyRr......",
    "....rRyyRr......",
    "....rrRRrr......",
    ".....rrrr.......",
    "......gg........",
    ".......g..ll....",
    ".......g.lll....",
    "...ll..gll......",
    "...lll.g........",
    ".....llg........",
    ".......g........",
    ".......g........",
]
PAL_FLOR = {"r": (220, 30, 30), "R": (160, 15, 15), "y": (40, 30, 20), "g": (60, 120, 40), "l": (80, 160, 50)}


def main():
    print("Texturas de blocos...")
    texturas = {
        "grama": tex_grama, "terra": tex_terra, "folhas": tex_folhas, "tronco_lado": tex_tronco_lado,
        "tronco_topo": tex_tronco_topo, "pedregulho": tex_pedregulho, "areia": tex_areia,
        "arenito": tex_arenito, "netherrack": tex_netherrack, "tijolo_nether": tex_tijolo_nether,
        "obsidiana": tex_obsidiana, "portal": tex_portal, "pedra_luminosa": tex_pedra_luminosa,
    }
    for nome, fn in texturas.items():
        fn().save(os.path.join(DIR_TEX, nome + ".png"))
        print("  textura", nome)

    print("Modelos 3D...")
    # --- 1. PLAYER (Steve) -------------------------------------------------
    cabeca = {"pz": ("rosto", p_rosto_steve), "py": ("cabelo", p_cor(CABELO)), "nz": ("cabelo", p_cor(CABELO)),
              "px": ("cab_lado", p_lado_cabeca), "nx": ("cab_lado", p_lado_cabeca), "ny": ("pele", p_cor(PELE))}
    tronco = {"pz": ("tronco_f", p_tronco_steve), "nz": ("tronco_t", p_cor(CAMISA)), "*": ("camisa", p_cor(CAMISA))}
    braco = {"py": ("camisa", p_cor(CAMISA)), "ny": ("pele", p_cor(PELE)), "*": ("braco", p_braco)}
    perna = {"py": ("calca", p_cor(CALCA)), "ny": ("sapato", p_cor(SAPATO)), "*": ("perna", p_perna)}
    modelo_caixas("player_steve", [
        (-4, 0, -2, 0, 12, 2, perna), (0, 0, -2, 4, 12, 2, perna),
        (-4, 12, -2, 4, 24, 2, tronco),
        (-8, 12, -2, -4, 24, 2, braco), (4, 12, -2, 8, 24, 2, braco),
        (-4, 24, -4, 4, 32, 4, cabeca),
    ])

    # --- inimigo (Creeper) ---------------------------------------------------
    corpo = {"*": ("creeper", p_creeper)}
    rosto = {"pz": ("rosto_creeper", p_rosto_creeper), "*": ("creeper", p_creeper)}
    modelo_caixas("creeper", [
        (-4, 0, 2, 0, 6, 6, corpo), (0, 0, 2, 4, 6, 6, corpo),
        (-4, 0, -6, 0, 6, -2, corpo), (0, 0, -6, 4, 6, -2, corpo),
        (-4, 6, -2, 4, 18, 2, corpo),
        (-4, 18, -4, 4, 26, 4, rosto),
    ])

    # --- Decoracao A: Arvore ---------------------------------------------------
    tronco_arv = {"py": ("tronco_topo", wrap(tex_tronco_topo)), "ny": ("tronco_topo", wrap(tex_tronco_topo)),
                  "*": ("tronco_lado", wrap(tex_tronco_lado))}
    folha = {"*": ("folhas", wrap(tex_folhas))}
    caixas = [(-8, 16 * i, -8, 8, 16 * (i + 1), 8, tronco_arv) for i in range(4)]
    for camada, pular_centro in ((3, True), (4, False)):
        for bx in (-1, 0, 1):
            for bz in (-1, 0, 1):
                if pular_centro and bx == 0 and bz == 0:
                    continue
                caixas.append((bx * 16 - 8, camada * 16, bz * 16 - 8, bx * 16 + 8, camada * 16 + 16, bz * 16 + 8, folha))
    for bx, bz in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
        caixas.append((bx * 16 - 8, 80, bz * 16 - 8, bx * 16 + 8, 96, bz * 16 + 8, folha))
    modelo_caixas("decoracao_arvore", caixas)

    # --- Decoracao B: Tocha ----------------------------------------------------
    modelo_caixas("decoracao_tocha", [
        (-1, 0, -1, 1, 8, 1, {"*": ("madeira", p_cor((120, 88, 48)))}),
        (-1, 8, -1, 1, 10, 1, {"py": ("chama_topo", p_cor((255, 240, 150), 0.02)),
                                 "*": ("chama", lambda w, h, s: de_ascii(["YY", "OO"], {"Y": (255, 230, 90), "O": (255, 140, 30)}))}),
    ], 32)

    # --- Decoracao extra: Cacto ------------------------------------------------
    cacto = {"py": ("cacto_topo", p_cacto_topo), "ny": ("cacto_topo", p_cacto_topo), "*": ("cacto_lado", p_cacto_lado)}
    modelo_caixas("decoracao_cacto", [(-7, 16 * i, -7, 7, 16 * (i + 1), 7, cacto) for i in range(3)], 64)

    # --- Item que tira vida: TNT -----------------------------------------------
    modelo_caixas("item_tnt", [(-8, 0, -8, 8, 16, 8, {"py": ("tnt_topo", p_tnt_topo), "ny": ("tnt_topo", p_tnt_topo),
                                                      "*": ("tnt_lado", p_tnt_lado)})], 64)

    # --- Itens em voxel --------------------------------------------------------
    modelo_sprite("item_diamante", de_ascii(SPR_DIAMANTE, PAL_DIAMANTE, 16, 16, seed=21))
    modelo_sprite("item_maca", de_ascii(SPR_MACA, PAL_MACA, 16, 16, seed=22))
    modelo_sprite("item_pocao_velocidade", de_ascii(SPR_POCAO, PAL_POCAO, 16, 16, seed=23))
    modelo_sprite("item_relogio", de_ascii(SPR_RELOGIO, PAL_RELOGIO, 16, 16, seed=24))
    modelo_sprite("item_teia", de_ascii(SPR_TEIA, PAL_TEIA, 16, 16, seed=25), profundidade=1)
    modelo_sprite("decoracao_flor", de_ascii(SPR_FLOR, PAL_FLOR, 16, 16, seed=26))
    print("Pronto!")


if __name__ == "__main__":
    main()
