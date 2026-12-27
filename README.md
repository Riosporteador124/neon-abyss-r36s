# Neon Abyss · R36S y R36S Max

![Dani · Neon Abyzs · R36S Port](portada.webp)

**Adaptador de Dani · R7 experimental** · [Código del adaptador](src/) · [SHA-256 del ZIP](SHA256SUMS.txt)

> Necesitas tu propia copia del juego. Conserva los originales y una copia de tus partidas en el PC antes de preparar o actualizar el port.

**[Descargar neon-abyss-r36s.zip](https://github.com/Riosporteador124/neon-abyss-r36s/releases/download/r36s-2026-12-27/neon-abyss-r36s.zip)** · [Lanzamientos](https://github.com/Riosporteador124/neon-abyss-r36s/releases)

Neon Abyss 1.5.3.1 para Windows x64, Unity 2018.4.21f1 con Mono. Adaptador experimental R7 para R36S y R36S Max con Linux AArch64, soporte ARMv7 y GLES 3. No incluye el juego, sus partidas ni los bancos de sonido.

## Instalación

1. Descomprime Neon Abyss.sh y la carpeta neonabyss en el directorio de Ports.
2. Copia las carpetas originales NeonAbyss_Data y MonoBleedingEdge en neonabyss/gamedata. No hace falta copiar Plugins, el ejecutable de Windows ni las DLL de Steam. Se verifica la revisión exacta de los datos.
3. Deja al menos 5 GiB libres además de los originales. La primera apertura prepara los recursos y muestra el progreso. Select + Start cancela y al volver a abrir se reutilizan las etapas completas. El módulo de ejecución ARM de Unity se obtiene de su servidor oficial. Para prepararlo sin conexión, coloca UnitySetup-Android-Support-for-Editor-2018.4.21f1.exe en gamedata.
4. En Windows también puedes ejecutar Preparar en Windows.cmd desde la carpeta neonabyss y copiar el resultado a Ports. La preparación es más rápida en el PC y evita que la conversión use la memoria de la consola.
5. Para actualizar, extrae encima sin borrar game ni saves. Conserva las partidas en neonabyss/game/SavesDir y las preferencias en neonabyss/saves. Para una instalación R6 ya preparada, extrae el adaptador encima y deja 600 MiB libres. La primera apertura actualiza el código local sin volver a convertir el juego. Si tienes el paquete completo, también puedes extraer la versión completa R7 encima. Los registros están en reports.

## Cambios de R7

R7 conserva la navegación y el disparo de R6. En modo sin conexión se omiten los avisos de logros de Steam para que el daño mortal, las puertas de sacrificio y los cofres sigan su curso. Antes de generar las salas se liberan recursos que ya no se usan. Puede tardar al cambiar de nivel. Si se cierra, guarda reports/ports.log antes de abrir el juego otra vez.

## Gráficos de 32 bits

En RK3326 con Linux 4.4, KMSDRM y Mali-G31 r13p0 compatible, el juego carga las bibliotecas ARMhf incluidas de SDL2, EGL, GLES, GBM, libdrm y libstdc++. En los demás perfiles utiliza los gráficos del firmware. Los cambios solo afectan al proceso del juego. Si falla el arranque, envía neonabyss/log.txt o neonabyss/reports/ports.log antes de volver a abrirlo. La línea NEONABYSS_GRAPHICS identifica el perfil elegido.

## Controles de la R36S Max con el mapa de PortMaster

En los menús, la cruceta tiene prioridad sobre la palanca izquierda. Pulsa una vez para avanzar una opción o mantén la dirección para repetir. El botón inferior acepta y el derecho vuelve.
En partida, muévete con la cruceta o la palanca izquierda. La palanca derecha apunta y dispara en cualquier dirección. Con R2 también puedes disparar hacia donde te mueves, incluidas las diagonales. Si sueltas la dirección, R2 conserva la última. La palanca derecha tiene prioridad al apuntar.
Botón inferior o L1 para saltar. Botón derecho para lanzar una bomba. Botón izquierdo para interactuar. R1 activa la habilidad. Start abre la pausa. Select muestra el mapa. R3 activa u oculta los FPS reales y el límite, ocultos al iniciar. Select + Start sale.

## Pantalla y memoria

El port usa una superficie de 640 × 480 para la R36S. En la Max la salida se estira hasta 720 × 720 y los objetos se ven más altos. Las opciones principales del menú están ampliadas. En equipos compatibles con poca RAM se usa zram temporal durante la partida si el dispositivo está libre. El lanzador la retira al cerrar y deja intactos los ajustes de frecuencia y la memoria de intercambio del sistema. La primera carga al empezar la partida puede tardar varios minutos.

## Limitaciones de esta revisión experimental

Se omiten los vídeos de los logotipos y la cinemática de apertura tras elegir la dificultad. Sin servicios de Steam, logros en línea ni DLC. La adaptación del sonido utiliza las muestras de tu copia y no reproduce todas las transiciones dinámicas del mezclador de PC. Puede haber cortes al cargar. La preparación íntegra en la propia consola, las fases posteriores y la R36S estándar aún requieren pruebas.

## Código del adaptador

[Ver el lanzador](src/Neon%20Abyss.sh) · [Explorar los scripts y la configuración](src/)

La carpeta `src/` contiene los scripts del adaptador. Para instalarlo necesitas el ZIP completo con los binarios y las bibliotecas de ejecución.
