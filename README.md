<h1 align="center">Neon Abyss</h1>
<p align="center"><strong>Port por Dani · R36S y R36S Max</strong><br>PC · R7 · En pruebas · ≈ 29,5 FPS estimados</p>
<p align="center">
  <a href="https://github.com/Riosporteador124/neon-abyss-r36s/releases/tag/r36s-2026-12-27"><img src="portada.webp" width="620" alt="Dani · Neon Abyzs · R36S Port"></a>
</p>
<p align="center">
  <a href="https://github.com/Riosporteador124/neon-abyss-r36s/releases/download/r36s-2026-12-27/neon-abyss-r36s.zip"><img src="https://img.shields.io/badge/Descargar_port-ZIP-c81f35?style=for-the-badge" alt="Descargar port en ZIP"></a>
  <a href="https://riosporteador124.github.io/ports-by-dani/#ports"><img src="https://img.shields.io/badge/Ports_by_Dani-Catálogo-24292f?style=for-the-badge" alt="Catálogo de Ports by Dani"></a>
</p>
<p align="center"><a href="#instalación">Instalación</a> · <a href="#controles">Controles</a> · <a href="#partidas-y-diagnóstico">Ayuda</a> · <a href="https://github.com/Riosporteador124/neon-abyss-r36s/releases/tag/r36s-2026-12-27">Ver release</a></p>

**Sistemas compatibles según Dani** · dArkOSClone · ArkOSClone · dArkOSRE · dArkOSEN · DavOS

**Port de Dani · R7 experimental** · Adaptación experimental de la edición de Windows. Permite apuntar con el stick derecho o disparar con R2 en la dirección del movimiento.

> **PortsDani · 80 % · En revisión.** La guía indica que la versión anterior se retiró temporalmente de PortsDani por fallos durante las partidas. Aquí se ofrece R7 como descarga experimental para pruebas. [Consulta los resultados y las limitaciones](#pruebas-de-r7).

**[Comprar Neon Abyss en Steam](https://store.steampowered.com/app/788100/?l=spanish)**

> **Antes de comprar** · R7 es experimental y requiere la versión `1.5.3.1` de Windows x64. Comprueba que tienes acceso a esa versión y revisa las [pruebas pendientes](#pruebas-de-r7).

[Rendimiento](#compatibilidad-y-rendimiento) · [Código](#código-del-port) · [Contribuidores](#contribuidores) · [Licencias](#licencias-y-créditos)

> Necesitas tu propia copia del juego. Descarga **neon-abyss-r36s.zip** en Releases. Los archivos automáticos «Source code» de GitHub solo contienen el repositorio. Respalda tus partidas y datos originales antes de instalar.

| Requisito | Detalle |
|---|---|
| Edición de entrada | Windows x64 · versión 1.5.3.1 · Unity 2018.4.21f1 con Mono |
| Firmware compatible | **DavOS** · Compatibilidad indicada por Dani |
| Sistema | Linux AArch64, ARMv7, OpenGL ES 3 y texturas ASTC |
| Port | 146.3 MiB de descarga · 320.8 MiB descomprimido, sin contar tus datos |
| Espacio de preparación | 5 GiB adicionales a los originales |
| Carpeta de entrada | `ports/neonabyss/gamedata/` |

## Instalación

1. Descomprime el port en `ports/`. El archivo `.sh` y la carpeta `neonabyss/` deben quedar al mismo nivel.
2. Copia desde Windows **las dos carpetas completas** indicadas abajo. Respeta mayúsculas y minúsculas. El ejecutable de Windows y sus complementos no son necesarios.
3. Deja **5 GiB libres adicionales** a los datos originales en la unidad donde vas a preparar el juego. Elige uno de los dos métodos.

| Datos originales | Destino desde la carpeta del port |
|---|---|
| Recursos de Unity | `gamedata/NeonAbyss_Data/` |
| Mono | `gamedata/MonoBleedingEdge/` |

**Desde Windows** · Ejecuta `neonabyss/Preparar en Windows.cmd` con las herramientas incluidas. Espera la confirmación y copia el lanzador y la carpeta preparada a Ports. Es la opción recomendada si la consola tiene poco espacio.

**Desde la consola** · Abre el juego desde Ports. El preparador comprueba los datos, obtiene el módulo ARMv7, convierte los recursos y valida el resultado. Select + Start cancela la preparación. Al volver a abrir se aprovechan las etapas completadas.

**Sin conexión** · Coloca `UnitySetup-Android-Support-for-Editor-2018.4.21f1.exe` en `neonabyss/gamedata/`. El preparador comprueba la versión del módulo. Con conexión puede obtenerlo del servidor oficial de Unity.

## Controles

Las letras corresponden a la disposición habitual de R36S. Si tu firmware intercambia las letras, guíate por la posición física con el perfil predeterminado de PortMaster.

| Control | Acción |
|---|---|
| Cruceta o stick izquierdo | Moverse, incluidas diagonales. En los menús la cruceta tiene prioridad. |
| Stick derecho | Apuntar y disparar en cualquier dirección |
| R2 | Disparar en la dirección de movimiento. Si sueltas la dirección, conserva la última. |
| B · inferior | Aceptar en menús o saltar en partida |
| A · derecho | Volver en menús o lanzar una bomba en partida |
| Y · izquierdo | Interactuar |
| X · superior | Cambiar de objeto o activar la acción `Passive` según el contexto |
| L1 | Saltar en partida o ir a la pestaña anterior |
| R1 | Habilidad principal o pestaña siguiente |
| L2 | El port lo asigna a `Bomb` y `Ability2`. El efecto depende de la acción que consulte el juego. |
| Start | Pausa |
| Select | Mapa |
| R3 (pulsar el stick derecho) | Mostrar u ocultar los FPS. El contador empieza oculto. |
| Select + Start | Salir del juego. Guarda antes de cerrar. |

**Apuntar sin moverte** · Inclina el stick derecho hacia el objetivo. Tiene prioridad sobre R2 y el movimiento. Para seguir disparando en una dirección fija, mantenla con R2 y suelta la cruceta. En los menús, una pulsación avanza una opción y mantenerla repite el desplazamiento.

[Consultar el código del mando](src/neonabyss/source/NeonAbyssPad.cs)

## Compatibilidad y rendimiento

| Escena | Mediana en R36S Max |
|---|---|
| Nivel 2 | 25,55 FPS |
| Bar | 33,37 FPS |

El contador puede mostrar 60 FPS como límite. La primera cifra es el rendimiento medido.

### Pruebas de R7

- **Daño mortal** · Al llegar a cero de vida, el personaje regresó al bar.
- **Puerta de Ares** · Una prueba interna abrió la puerta y descontó medio corazón. Falta atravesarla durante una partida completa.
- **Cambio de nivel** · Al activar la transición del nivel 1 al 2 en una prueba interna, la generación tardó unos 58 segundos.
- **Regreso al bar** · Se corrigió la orientación de la imagen al cerrar el panel de mejoras.
- **Estabilidad** · Persisten picos de memoria y cortes de sonido. Falta repetir una sesión de al menos 46 minutos en la R36S con dArkOS RE donde se informó del cierre.

Las cifras de la guía de PortsDani corresponden a estas escenas. El rendimiento puede variar según la zona, la temperatura y el firmware.

**R7 experimental** · Se ajustó el manejo de logros sin conexión para evitar interrupciones al morir, abrir cofres o usar puertas de sacrificio. Antes de generar salas se liberan recursos. La primera carga puede tardar varios minutos.

- **Imagen** · La superficie es de 640 × 480. En la Max se estira a 720 × 720, por lo que los objetos se ven más altos. Se ampliaron las opciones del menú principal.
- **Memoria** · En equipos compatibles de poca RAM el script puede activar 768 MiB de zram temporal si el dispositivo está libre. Al cerrar retira la que creó. Mantiene las frecuencias del firmware.
- **Audio y vídeo** · Se usan las muestras de tu copia. Algunas transiciones de audio difieren de PC y puede haber cortes al cargar. Se omiten los vídeos de logotipos y la cinemática tras elegir dificultad.
- **Alcance** · Sin servicios de Steam, logros en línea ni DLC. La preparación completa en la consola, las fases posteriores y la R36S estándar siguen pendientes de pruebas.

En RK3326 con Linux 4.4, KMSDRM y Mali-G31 r13p0 compatible se seleccionan las bibliotecas gráficas ARMhf locales. Otros perfiles conservan los controladores del firmware. Busca `NEONABYSS_GRAPHICS` en `reports/ports.log` para identificar el perfil.

## Partidas y diagnóstico

Las rutas de esta sección parten de `ports/neonabyss/`. Conserva **`game/SavesDir/`** para las partidas y **`saves/`** para las preferencias. Para actualizar desde R6 deja 600 MiB libres, extrae R7 encima y mantén `game/` y `saves/`. La primera apertura actualiza el código local sin repetir toda la conversión.

| Síntoma | Qué revisar |
|---|---|
| Falta una carpeta de Windows | Comprueba que `NeonAbyss_Data/` está directamente en `gamedata/`. |
| El preparador rechaza un archivo | Revisa `reports/instalacion.log` y recupera el archivo de la compilación indicada. |
| Aparece «Unity incorrecto» | Comprueba el instalador ARMv7 de Unity 2018.4.21f1. |
| La preparación parece detenida | Consulta `reports/install.status` y el espacio libre antes de reiniciar. |
| El juego vuelve a Ports | Guarda `reports/ports.log` antes de volver a abrirlo. Comprueba ARMv7, GLES 3 y el perfil gráfico. |

Antes de abrir el juego de nuevo, copia `neonabyss/log.txt` y `neonabyss/reports/ports.log` para conservar el registro del fallo.

## Verificar la descarga

Compara el resultado con [SHA256SUMS.txt](SHA256SUMS.txt) antes de descomprimir. Si difiere, vuelve a descargar el ZIP de esta revisión.

<details>
<summary>Comandos para Windows y Linux</summary>

Desde la carpeta de descargas, en PowerShell

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\neon-abyss-r36s.zip'
```

En Linux

```bash
sha256sum neon-abyss-r36s.zip
```

SHA-256 del port · `12bfc63c2a9fb79894b125134397e0f688e86c13c089b52e0e3b95afd6cec7b0`

</details>

## Código del port

[Lanzador](src/Neon%20Abyss.sh) · [Preparador](src/neonabyss/preparar.py) · [Sesión](src/neonabyss/launch.sh) · [Memoria](src/neonabyss/compat/memory-session.sh) · [Compatibilidad](src/neonabyss/compat/portcompat.sh)

La carpeta [src/](src/) recoge archivos del port para consulta. El ZIP de Releases incluye además los ejecutables, bibliotecas y herramientas de esta revisión.

Para [informar de un problema](https://github.com/Riosporteador124/neon-abyss-r36s/issues), indica consola, firmware, versión del port, edición de entrada y pasos para reproducirlo. Adjunta solo el fragmento pertinente del registro después de quitar datos personales. Evita subir archivos del juego o partidas.

<details>
<summary>Plantilla para informar de un problema</summary>

```text
Juego y revisión del port —
Modelo de consola y firmware —
Versión del juego original —
Preparación en consola o Windows —
Instalación nueva o actualización —
Zona, misión o menú donde ocurrió —
Tiempo aproximado desde que abrí el juego —
Pasos para repetir el problema —
Resultado esperado y qué ocurrió —
FPS medidos, si corresponde —
Registro o captura adjunta —
```

</details>

## Contribuidores

- **[Dani](https://github.com/Riosporteador124)** · Autor y responsable de la adaptación.
- **ChatGPT (OpenAI)** · Asistencia con IA en la revisión técnica y la documentación.
- **Gemini (Google)** · Asistencia con IA durante el desarrollo del proyecto.

## Licencias y créditos

Este proyecto es independiente. Los nombres y recursos del juego pertenecen a sus respectivos titulares. Los avisos de cada componente se conservan por separado.

- **Herramientas** · [PortMaster-Unity](avisos/licenses/PortMaster-Unity.txt) de wild1walker y [Mono.Cecil](avisos/licenses/Mono.Cecil.txt) incluyen sus textos MIT. Consulta también [HLSLcc](avisos/licenses/HLSLcc.txt), [Python](avisos/licenses/Python.txt) y [7-Zip](avisos/licenses/7-Zip.txt).
- **Gráficos, entrada y sistema** · [SDL2](avisos/licenses/SDL2.txt), [ARM Mali](avisos/licenses/libMali.txt), [libdrm](avisos/licenses/libdrm2.txt), [glibc](avisos/licenses/glibc.txt) y [libstdc++](avisos/licenses/libstdc++-armhf.txt).
- **Otros avisos del ZIP** · Consulta `tools/windows/dotnet/ThirdPartyNotices.txt` y `console-preparer/CPYTHON-LICENSE.txt`.
- **Audio** · [python-fsb5](avisos/licenses/python-fsb5.txt), de Simon Pinfold, incluye la licencia MIT.

[Ver los avisos incluidos](avisos/) · [Volver a los controles](#controles)
