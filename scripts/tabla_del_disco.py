"""Tabla maestra del disco de Radiata Stories (USA, SLUS-21262).

Está en el sector 494,979, no aparece en la lista de archivos y ocupa 27 sectores:
tres columnas de 4,608 números de 32 bits (sector, cantidad de sectores y posición
acumulada). Cada columna va con XOR y una clave de 64 números que se repite. Los
últimos recursos están vacíos, así que al final de cada columna se lee la clave tal cual.

Los personajes empiezan en el recurso 1207: Jack es el 1, Ganz el 2, Ridley el 3…
Cada uno guarda juntos todos sus modelos, trajes y animaciones.

Uso:  python tabla_del_disco.py juego.iso                 lista los recursos
      python tabla_del_disco.py juego.iso 1209 salida.bin  guarda uno
"""
import struct
import sys

SECTOR = 2048
TABLA = 494979
RECURSOS = 4608
CLAVE = 64
PERSONAJES = range(1207, 1511)


def leer_tabla(iso):
    iso.seek(TABLA * SECTOR)
    datos = iso.read(RECURSOS * 12)
    columnas = []
    for c in range(3):
        v = struct.unpack_from(f"<{RECURSOS}I", datos, c * RECURSOS * 4)
        clave = v[-CLAVE:]
        columnas.append([x ^ clave[i % CLAVE] for i, x in enumerate(v)])
    sectores, largos, _ = columnas
    sectores[0] = TABLA  # la entrada 0 es la propia tabla y su sector no viene bien
    usados = [s for s, n in zip(sectores[1:], largos[1:]) if n]
    if not usados or usados != sorted(usados):
        raise ValueError("la tabla no cuadra: este script es solo para la versión USA")
    return list(zip(sectores, largos))


def main():
    if len(sys.argv) not in (2, 4):
        sys.exit(__doc__)
    with open(sys.argv[1], "rb") as iso:
        tabla = leer_tabla(iso)
        if len(sys.argv) == 4:
            sector, largo = tabla[int(sys.argv[2])]
            iso.seek(sector * SECTOR)
            with open(sys.argv[3], "wb") as f:
                f.write(iso.read(largo * SECTOR))
            return
    for i, (sector, largo) in enumerate(tabla):
        if largo:
            quien = f"  personaje {i - 1206}" if i in PERSONAJES else ""
            print(f"{i:>5}  sector {sector:>9,}  {largo * SECTOR / 1024:>10,.0f} KB{quien}")


if __name__ == "__main__":
    main()
