# Formatos de Radiata Stories (PS2, USA, SLUS-21262)

Notas de cómo está guardado el juego en el disco y cómo lo lee Radiata Tools.

## El disco del juego

La ISO mide 4,600,791,040 bytes (2,246,480 sectores de 2,048 bytes). Al abrirla en Windows solo se ven tres archivos pequeños. Todo lo demás está guardado sin nombre, directo en los sectores.

| Parte | Ubicación | Contenido |
| --- | --- | --- |
| SYSTEM.CNF | sector 269 | Indica el ejecutable de arranque |
| SLUS_212.62 | sector 270 | Ejecutable de arranque (518,576 bytes) |
| IOPRP300.IMG | sector 524 | Módulos del sistema de PS2 |
| Segundo ejecutable | sector 494,947 | No aparece en la lista de archivos (549,768 bytes) |
| Imágenes y videos | antes del sector 1,136,515 | Imágenes sueltas y videos MPEG-2 |
| Escenarios | del 1,136,515 al 1,430,649 | 828 paquetes |
| Personajes, criaturas, objetos | desde el 1,430,884 | Paquetes de modelos |

## La tabla maestra

Dentro de la zona del segundo ejecutable, en el sector 494,979, hay una tabla que dice dónde está cada recurso del disco. Ocupa 27 sectores (55,296 bytes).

- Son tres columnas seguidas de 4,608 números de 32 bits: sector, cantidad de sectores y posición acumulada.
- Cada columna está disfrazada con XOR y una clave de 64 números que se repite.
- Los últimos recursos están vacíos (valen 0), así que al final de cada columna se ve la clave tal cual.

La clave salió comparando la tabla con los sectores de los modelos que ya conocíamos. Los 2,200 modelos caen cada uno dentro de un solo recurso. `scripts/tabla_del_disco.py` la lee.

Los personajes van del recurso 1207 en adelante, uno por persona: Jack es el 1207, Ganz el 1208, Ridley el 1209… Cada recurso junta todos los modelos, trajes y animaciones de esa persona. El programa usa la tabla para saber de quién es cada modelo; la lista la arma recorriendo el disco en busca de paquetes Kods.

## Paso a paso

### Conocer el disco sin subirlo completo

1. Al extraer la ISO solo salían los tres archivos chicos, así que se trabajó con la ISO en modo de solo lectura.
2. Un script de PowerShell recorrió el disco y anotó dónde empieza y dónde termina cada tramo con datos, junto con sus primeros bytes.
3. Con ese mapa se cortaron pedazos de 16 MB de varias zonas para estudiarlos.
4. Las capturas 3D de PCSX2 sirvieron de referencia: mostraban cómo debían verse la malla y las texturas de Ridley en el juego.

## Los paquetes Kods

Los modelos vienen en paquetes que empiezan con la marca Kods, siempre al inicio de un sector. El programa busca esa marca en todo el disco para armar su lista.

| Campo | Contenido |
| --- | --- |
| +0x00 | Marca Kods |
| +0x04 | u16: cantidad de entradas |
| +0x06 | u16: tipo de paquete (0x2002 = grupo de modelos, 0x2006 = modelo suelto; 0x0004 = animaciones; los de mapa usan otros valores) |
| +0x08 | Posiciones de cada entrada, en unidades de 4 bytes (en los grupos) |
| Después | Identificador de cada entrada y luego los datos |

## La compresión SLZ

Dentro de cada paquete los datos están comprimidos con **SLZ**, el formato de tri-Ace. La cabecera mide 16 bytes: SLZ más un byte de modo, el tamaño comprimido en +4 y el tamaño real en +8.

| Modo | Cómo funciona |
| --- | --- |
| 0 | Sin comprimir |
| 1 | Repite trozos anteriores (tipo LZ): 12 bits de distancia y 4 de largo |
| 2 | Igual que el 1, con repetición de un mismo byte |
| 3 | Igual que el 1, pero de dos en dos bytes |

## La tabla de nodos

Ya descomprimido, cada modelo trae una tabla de nodos que lo une todo: huesos, mallas, piel y expresiones. Cada registro contiene:

| Campo | Contenido |
| --- | --- |
| +0x00 | Tamaño del registro (parte baja) y de su cabecera (parte alta, 0x90 o 0xC0) |
| +0x04 | Nodo padre |
| +0x08 | Posición de sus datos (malla, piel o expresión) |
| +0x0F | Tipo: 1 = malla, 9 = hueso, 0x40 = piel, 0x41 = expresión |
| +0x24 | Rotación (cuaternión), posición y escala respecto al padre |
| +0x54 | Segunda transformación, propia del nodo |
| Tras la cabecera | Nombre de 16 caracteres y lista de hijos |

El esqueleto es un **Biped de 3ds Max** (Bip01 Pelvis, Bip01 Spine, Bip01 Head…) y sus nombres son los originales. Lo único traducido es la palabra japonesa de coleta, que el programa muestra como Ponytail.

## Las mallas (bloques FPS)

La malla está guardada como las instrucciones que la PS2 mandaba a su procesador de vértices (VIF). Se leen en lotes, siempre en este orden:

| Dato | Formato |
| --- | --- |
| Tiras de triángulos | Cantidad de vértices de cada tira |
| Normales | 3 float, o 3 enteros de 16 bits divididos entre 4096 |
| UV | 2 enteros de 16 bits divididos entre 4096 |
| Color | RGBA de 8 bits, o un solo valor de gris |
| Posición | 3 float, o 3 enteros de 16 bits divididos entre 16 |
| Pesos | Pares de hueso y peso, dos por registro |

1. Las tiras se convierten en triángulos sueltos y se quitan los que no tienen área.
2. Cada malla dice qué huesos usa en su bloque de piel (marca IDOM), con una matriz por hueso. De esas matrices sale la pose de reposo real.
3. El juego repite cada vértice varias veces por las tiras. El programa los vuelve a unir para que la malla no se abra al animarla.
4. El juego tiene el eje Y hacia abajo. Se gira media vuelta, sin espejo, y se pasa a metros (escala 0.01).

## Las texturas (bloques FIS)

1. Cada textura es una subida de datos a la memoria de video de la PS2: primero la paleta y luego la imagen.
2. El juego las sube como si fueran de 32 bits, pero las lee como imágenes de 8 o 4 bits. Por eso, vistas directo, salen revueltas.
3. Para ordenarlas se imita la memoria de video: se escriben los datos en 32 bits y se vuelven a leer en 8 o 4 bits.
4. La paleta de 256 colores también viene desordenada en grupos de 8 y se acomoda.
5. En la PS2 la opacidad completa vale 128. Se pasa a 255 para el PNG.
6. Cada malla apunta a su textura por identificador (ra00, ra01…), por posición, o con un salto hacia la textura de otra malla.

## Las expresiones de la cara

Cada expresión es un nodo de tipo 0x41 que guarda solo los vértices que se mueven y cuánto se mueven. En el programa son deslizadores y en Blender llegan como shape keys con el .glb.

**El juego las trae sin nombre.** Se comprobó en 18 personajes (144 expresiones) y todos los nombres están vacíos. El programa se los pone según la parte de la cara que se mueve: Boca_A, Boca_I, Boca_O, Ojos_cerrados y Gesto_N.

## Los escenarios

1. Usan los mismos nodos, mallas y texturas que los personajes, así que se abren con el mismo lector.
2. Algunas mallas vienen con los triángulos al revés; se corrigen comparándolas con sus normales.
3. El cielo de día y el de noche vienen encimados, porque el juego los mezcla según la hora (piezas wld\_). El programa los separa en el menú Ver.

## Efectos, imágenes y videos

1. **Efectos:** se reconocen porque casi todas sus piezas suman o restan luz. El negro, que en el juego no se ve, se convierte en transparencia.
2. **Imágenes:** son texturas FIS sueltas que están antes de los modelos.
3. **Videos:** son MPEG-2 con una capa encima que los hace irreconocibles. Cada sector usa la misma clave de 2,048 bytes; al quitarla queda el video original.
4. El video se guarda en .mkv sin volver a comprimirlo. Si el sonido es PCM (48 kHz, estéreo), va incluido y también se puede guardar aparte en .wav.

## Los nombres de los personajes

Los modelos traen nombres internos cortos, como ridomina o gantz, y muchos no dicen quién es (seis personas distintas se llaman reino por dentro). El nombre bueno sale de cruzar tres datos del disco:

1. La tabla maestra dice en qué recurso está el modelo, y de ahí sale el número de la persona.
2. El recurso 18 tiene 305 fichas de 572 bytes, una por persona (la 0 está vacía). El byte 85 es el gremio y el 87 el lugar dentro del gremio; ordenadas así dan las 177 páginas del Libro de Amigos.
3. El recurso 204 trae los textos del libro: raza, sexo y biografía, en grupos de tres por persona. Con ellos se revisaron los casos dudosos.

Otros campos de la ficha: byte 16, sexo (1 = mujer); +38, u16 con el número de la persona.

## Los textos (bloques RMF1)

| Campo | Contenido |
| --- | --- |
| +0x00 | Marca RMF1 |
| +0x10 | Cantidad de textos |
| +0x14 | Tamaño total |
| +0x18 | Posición de cada texto |

Cada letra es un número de 16 bits: 1 es el espacio, 0x63 a 0x7C son A–Z y 0x7D a 0x96 son a–z. Entre las letras van órdenes de formato que todavía no se han estudiado.

## Las animaciones (bloques FAS)

Los personajes, las criaturas y algunos objetos traen paquetes Kods de tipo 0x0004: listas de casillas donde cada una guarda un movimiento con la marca FAS. Las básicas van junto al modelo; las de combate y las de escenas están en paquetes sueltos justo después.

Cada movimiento tiene una pista por hueso, identificada con el mismo nombre que en el esqueleto. El programa los reproduce a 30 cuadros por segundo, que es la velocidad que se ve natural; el archivo no la indica.

| Dato | Formato |
| --- | --- |
| Rotación normal | Cuadro y cuaternión en float (32 bytes por clave) |
| Rotación comprimida (0x135) | x, y, z en enteros de 16 bits y el cuadro (8 bytes por clave); la w se calcula |
| Posición | Posición, cuadro y dos tangentes: curva Hermite (48 bytes por clave) |
| Desplazamiento | Va en el nodo MoveBox, aparte del cuerpo |

1. Las casillas significan lo mismo en todos los personajes revisados: por ejemplo, 002 es de pie y 006 es caminar. El juego no les pone nombre; los nombres del programa se pusieron viendo cada movimiento.
2. Caminar y correr vienen partidos en dos pasos. El programa los une en un ciclo completo.
3. Al final de cada paso hay una cola que el juego usa para mezclar con el movimiento siguiente. Se corta para que el ciclo no brinque.
4. Se probaron 48 modelos (1,099 movimientos) de las zonas del disco disponibles, sin errores de lectura.

Las expresiones de la cara no vienen dentro de estos movimientos.

## Problemas y soluciones

| Problema | Causa | Solución |
| --- | --- | --- |
| Partes del rig mal acomodadas | La jerarquía se deducía por el nombre de los huesos | Se lee el padre real en la tabla de nodos |
| Cuerpo y cara en lugares distintos | El archivo guarda las piezas en poses diferentes | Cada hueso indica dónde va la malla y gana la posición más repetida |
| Personajes acostados o de espaldas | Así vienen guardados | Se busca el giro de 90° que los deja de pie; también hay botón Girar |
| Vértices sueltos al animar | El juego repite los vértices en cada tira | Se unen los que comparten lugar, con los mismos pesos y expresiones |
| Manchas en capas y faldas | Dos caras en el mismo sitio, una por lado | Se separa la cara trasera y se le da su propia normal |
| Texturas faltantes | Varias formas de apuntar a la textura, y piezas pintadas solo con color | Se agregaron todas las formas encontradas; las piezas de color reciben una textura pequeña con su degradado |
| Modelo repetido encima | Capa de destello o copia para transformaciones | Se deja apagado; se prende en Piezas |

Para encontrar errores sin abrir los modelos uno por uno se agregó **Revisar todos los modelos (F9)**. Con la v2.3 marcó 157 de 2,200, y con la v2.4 marcó 144. De esos 144 se estudiaron 79: la v2.7 abre 77 sin avisos de textura ni de pesos, y los otros 2 vienen vacíos en el disco porque solo marcan dónde salen partículas.
