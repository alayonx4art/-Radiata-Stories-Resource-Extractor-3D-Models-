"""Lista los bloques SLZ de un archivo o de un pedazo de la ISO y dice qué hay dentro.

Uso:  python buscar_slz.py pedazo.bin
"""
import collections
import re
import struct
import sys

from slz import descomprimir


def bloques(datos):
    for m in re.finditer(rb"SLZ[\x00-\x03]", datos):
        p = m.start()
        if p + 16 > len(datos):
            continue
        comprimido, real, _ = struct.unpack_from("<III", datos, p + 4)
        if not 0 < comprimido < 1 << 25 or not 0 < real < 1 << 26 or p + 16 + comprimido > len(datos):
            continue
        try:
            contenido = descomprimir(datos, p)
        except (IndexError, ValueError):
            continue
        if len(contenido) == real:
            yield p, contenido


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    with open(sys.argv[1], "rb") as f:
        datos = f.read()
    cuenta = collections.Counter()
    for p, contenido in bloques(datos):
        marca = contenido[:4].split(b"\0")[0].decode("latin1")
        marca = marca if marca.isalnum() else "?"
        cuenta[marca] += 1
        print(f"{p:#010x}  {len(contenido):>9,}  {marca}")
    print(", ".join(f"{k}: {n}" for k, n in cuenta.most_common()))
