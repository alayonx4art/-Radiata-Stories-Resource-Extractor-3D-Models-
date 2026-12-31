# Radiata Tools

Visor y extractor de **Radiata Stories** (tri-Ace, PS2, versión USA SLUS-21262) para Windows.

Abre tu propia ISO y saca personajes, criaturas, objetos, escenarios, efectos, imágenes y videos. Los modelos salen con su malla, esqueleto, pesos, texturas, expresiones de la cara y animaciones originales, listos para Blender.

> No incluye ningún archivo del juego. Necesitas tu propio disco, y el programa solo lo lee.

*[English below](#english)*

## Sobre este proyecto

Este es un proyecto personal, hecho por gusto y por diversión, sin fines de lucro. Mi objetivo era claro: sacar todos los recursos de Radiata Stories, costara lo que costara. Hasta donde sé, no existía un programa que extrajera a sus personajes completos, con esqueleto, expresiones y animaciones, así que decidí intentarlo.

Para crear la base del programa utilicé ayuda de inteligencia artificial para hacer una interfaz amigable y no dependan de scripts y powershell para ejecutar comandos que pocos entenderian. Lo hice para que la comunidad tuviera una herramienta sólida e intuitiva con la cual extraer a sus personajes favoritos. Entiendo que no a todos les agrade; si es tu caso, puedes simplemente ignorar este proyecto que fue hecho por diversion en mis ratos libres. 

A los demás, gracias por pasar por aquí. Espero que lo disfruten tanto como yo disfruté hacerlo.

## Qué hace

- Lista los 2,200 modelos del disco, con buscador y visor 3D.
- Reconoce a las 177 personas del Libro de Amigos por nombre y número (busca `#79` y sale Flau).
- Reproduce las animaciones y mueve las expresiones de la cara.
- Guarda en `.glb` (modelo, huesos, pesos, expresiones, texturas y animaciones en un solo archivo).
- Guarda en `.zip` con `.dae` y texturas PNG.
- Guarda los videos en `.mkv` sin recomprimir.
- Trae un panel para Blender que lista las animaciones y las reproduce con un clic.

## Compilar si gustas hacer modificaciones

ocupas Windows 10 u 11 de 64 bits y el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish src -c Release -o salida
```

Queda un solo `RadiataTools.exe` en la carpeta `salida`.

## Uso

1. **Archivo > Abrir ISO de Radiata Stories**. La primera vez tarda unos minutos en analizar el disco.
2. Elige una pestaña y busca por nombre o código.
3. **Guardar .glb** o **Guardar .zip (DAE)**.

Para el panel de Blender: *Edit > Preferences > Add-ons > Install from Disk*, elige `scripts/Panel_Animaciones_Radiata.py`, actívalo y pulsa **N** en la vista 3D. Conviene poner la escena a 30 cuadros por segundo antes de importar.

## Carpetas

| Carpeta | Contenido |
| --- | --- |
| `src/Disco` | Lectura de la ISO, tabla maestra, compresión SLZ, índice y nombres |
| `src/Formatos` | Mallas, texturas, esqueletos, animaciones y videos |
| `src/Exportar` | GLB, DAE y PNG |
| `src/Interfaz` | Ventana, visor OpenGL y estilo |
| `scripts` | Herramientas sueltas de Python y el panel de Blender |
| `docs` | [Cómo están guardados los datos](docs/FORMATOS.md) |



```powershell
python scripts/tabla_del_disco.py "Radiata Stories.iso"             # lista los recursos del disco
python scripts/tabla_del_disco.py "Radiata Stories.iso" 1209 r.bin  # guarda uno
python scripts/buscar_slz.py r.bin                                  # qué trae dentro
python scripts/slz.py r.bin salida.bin 0x800                        # descomprime un bloque
```

## Pendientes por hacer

- Nombrar a los personajes que no salen en el Libro de Amigos.
- Usar la tabla maestra para armar la lista sin recorrer todo el disco.
- Música y efectos de sonido.
- algunas Animaciones de la cara y de los escenarios.
- Versión japonesa del juego, no se si mi programa funcione con esa version, recomiendo usar el iso de usa no en formato chd.


## Créditos

Creado por **alayon-x4 / montblanckstar**. y un montont de herramientas que ya no recuerdo, y claude para crear la interfaz.

Los nombres del Libro de Amigos los saque de la lista de [Fuck Yeah Radiata Stories](https://fuckyeahradiatastories.tumblr.com/friendbook).

Radiata Stories es de tri-Ace y Square Enix.
