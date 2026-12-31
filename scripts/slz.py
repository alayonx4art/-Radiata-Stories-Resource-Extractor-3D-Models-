"""Descompresor SLZ, el formato de compresión de tri-Ace.

Cabecera de 16 bytes: "SLZ", modo, tamaño comprimido, tamaño real y posición del
bloque siguiente. Modos: 0 sin comprimir, 1 LZ, 2 LZ con repetición, 3 LZ de 16 bits.

Uso:  python slz.py entrada.bin salida.bin [posición]
"""
import struct
import sys


def descomprimir(datos, pos=0):
    if datos[pos:pos + 3] != b"SLZ" or datos[pos + 3] > 3:
        raise ValueError("ahí no empieza un bloque SLZ")
    modo = datos[pos + 3]
    comprimido, real, _ = struct.unpack_from("<III", datos, pos + 4)
    s = pos + 16
    fin = min(len(datos), s + comprimido)
    if modo == 0:
        return bytes(datos[s:s + real])

    salida = bytearray()
    banderas = 0
    while len(salida) < real:
        banderas >>= 1
        if banderas <= 0xFFFF:
            if s >= fin:
                break
            banderas = 0x00FF0000 | datos[s]
            s += 1
            if modo == 3:
                banderas |= 0xFF000000 | (datos[s] << 8)
                s += 1
        if banderas & 1:
            # byte (o par de bytes) tal cual
            n = 2 if modo == 3 else 1
            salida += datos[s:s + n]
            s += n
            continue
        atras, largo = datos[s], datos[s + 1]
        s += 2
        if modo == 2 and largo >= 0xF0:
            if largo > 0xF0:
                n = (largo & 15) + 3
            else:
                n = atras + 0x13
                atras = datos[s]
                s += 1
            salida += bytes([atras]) * n
            continue
        atras |= (largo & 15) << 8
        n = (largo >> 4) + 3
        if modo == 3:
            atras *= 2
            n = (n - 1) * 2
        if atras == 0:
            break
        for _ in range(n):
            salida.append(salida[-atras])
    return bytes(salida[:real])


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    with open(sys.argv[1], "rb") as f:
        entrada = f.read()
    inicio = int(sys.argv[3], 0) if len(sys.argv) > 3 else 0
    with open(sys.argv[2], "wb") as f:
        f.write(descomprimir(entrada, inicio))
