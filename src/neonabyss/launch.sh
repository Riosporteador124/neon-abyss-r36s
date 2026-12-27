#!/bin/bash
set -euo pipefail
port=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd -P)
cd -- "$port"
mkdir -p reports saves/state saves/config
exec 9>"/tmp/portlandia-session-${port##*/}.lock"
if command -v flock >/dev/null 2>&1; then flock -n 9 2>/dev/null || exit 0; fi
exec > reports/ports.log 2>&1
[[ $(uname -m) == aarch64 ]] || { echo 'Este adaptador requiere Linux AArch64.'; exit 4; }
source "$port/compat/portcompat.sh"
if [[ -r $port/compat/memory-session.sh ]]; then source "$port/compat/memory-session.sh"; fi
portcompat_detect
kn_base=$port
portcompat_load_control Y
port=$kn_base
cd -- "$port"
portcompat_controls /opt/inttools/gamecontrollerdb.txt
portcompat_apply_backends
firmware_graphics_dir=
na_gpu_dir=
restore=0
child=
guard_pid=
prefetch_pid=
cleanup() {
    local rc=$?
    trap - EXIT HUP INT TERM
    if [[ -n $guard_pid ]]; then kill -TERM "$guard_pid" 2>/dev/null || true; wait "$guard_pid" 2>/dev/null || true; fi
    if [[ -n $child ]]; then kill -TERM "$child" 2>/dev/null || true; wait "$child" 2>/dev/null || true; fi
    if [[ -n $prefetch_pid ]]; then kill -TERM "$prefetch_pid" 2>/dev/null || true; wait "$prefetch_pid" 2>/dev/null || true; fi
    if [[ -n $na_gpu_dir ]]; then na_release_graphics; fi
    if [[ $firmware_graphics_dir == /tmp/portlandia-graphics.* ]]; then
        rm -f -- "$firmware_graphics_dir/libEGL.so.1" "$firmware_graphics_dir/libGLESv2.so.2" \
            "$firmware_graphics_dir/libgbm.so.1" "$firmware_graphics_dir/libMali.so"
        rmdir -- "$firmware_graphics_dir" || true
    fi
    if declare -F portcompat_memory_stop >/dev/null 2>&1; then portcompat_memory_stop || true; fi
    # Some frontends stop the outer wrapper when the systemd unit takes over.
    if [[ ! -L $port/log.txt && -s $port/reports/ports.log ]]; then
        tail -n 160 "$port/reports/ports.log" > "$port/log.txt" 2>/dev/null || true
    fi
    portcompat_finish
    [[ $restore != 1 ]] || portcompat_priv systemctl start emulationstation.service || true
    exit "$rc"
}
trap cleanup EXIT
trap 'exit 143' INT TERM HUP
if [[ ${PORTLANDIA_STOP_ES:-auto} != 0 ]] && portcompat_is_r36_validated &&
   command -v systemctl >/dev/null 2>&1 && systemctl is-active --quiet emulationstation.service 2>/dev/null; then
    portcompat_priv systemctl stop emulationstation.service && restore=1 || true
fi
neonabyss_egl_driver=${SDL_VIDEO_EGL_DRIVER:-}
neonabyss_gl_driver=${SDL_VIDEO_GL_DRIVER:-}
unset LD_PRELOAD LD_LIBRARY_PATH PYTHONHOME PYTHONPATH
if [[ -r $port/compat/native-graphics.sh ]]; then source "$port/compat/native-graphics.sh"; fi
if [[ -r $port/preflight.sh ]]; then source "$port/preflight.sh"; fi
export PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
[[ ! -r /etc/ssl/certs/ca-certificates.crt ]] || export SSL_CERT_FILE=/etc/ssl/certs/ca-certificates.crt
python="$port/console-preparer/python/bin/python3.12"
loader="$port/runtime/ld-linux-aarch64.so.1"
run_python() {
    PYTHONHOME="$port/console-preparer/python" PYTHONPATH="$port:$port/console-preparer/python/lib/python3.12/site-packages" \
        "$loader" --library-path "$port/console-preparer/python/lib:$port/runtime/lib" "$python" -B -s "$port/preparar.py" --root "$port" "$@"
}
# The preparer is AArch64. Select the ARMhf game libraries only after it exits.
if ! run_python --check; then
    status="$port/reports/install.status"
    export DANI_PREP_STATUS="$status"
    printf '1\nCOMPROBANDO ARCHIVOS ORIGINALES\nSELECT Y START PARA CANCELAR\n0\n' > "$status"
    sha256sum -c preparador.sha256 >/dev/null || exit 4
    PYTHONHOME="$port/console-preparer/python" PYTHONPATH="$port:$port/console-preparer/python/lib/python3.12/site-packages" \
        "$loader" --library-path "$port/console-preparer/python/lib:$port/runtime/lib" "$python" -B -s "$port/preparar.py" --root "$port" \
        > "$port/reports/instalacion.log" 2>&1 &
    child=$!
    if ! "$port/console-preparer/progress" "$status" "$child" 'NEONABYSS'; then
        kill -TERM "$child" 2>/dev/null || true
        wait "$child" || true
        child=
        exit 2
    fi
    wait "$child" || { child=; exit 2; }
    child=
    run_python --check || exit 4
fi

unset PYTHONHOME PYTHONPATH DANI_PREP_STATUS
ulimit -c 0
arm_libs=$(portcompat_arm32_libdirs)
if [[ -z ${DISPLAY:-} && -z ${WAYLAND_DISPLAY:-} && -z ${SDL_VIDEODRIVER:-} ]]; then export SDL_VIDEODRIVER=kmsdrm; fi
export UA_FMOD_DATA="$port/game/fmod" NEON_DATA="$port/game/Game_Data/StreamingAssets"
export UA_DISPLAY=sdl UA_SDK_INT=22 UA_FPS=1
export UA_GC_HEAP=16777216
export UA_FRAME_RATE=${UA_FRAME_RATE:-60}
export UA_SWAP_INTERVAL=${UA_SWAP_INTERVAL:-0}
export UA_GL_MEMO=${UA_GL_MEMO:-0}
export UA_GL_DSCLEAR=${UA_GL_DSCLEAR:-0}
export UA_GL_FBO_INVAL=${UA_GL_FBO_INVAL:-0}
export UA_ONE_BLIT=${UA_ONE_BLIT:-1}
export UA_OB_INVAL=${UA_OB_INVAL:-1}
export UA_GL_RANGE=${UA_GL_RANGE:-1}
export UA_AFFINITY=${UA_AFFINITY:-'UnityMain:3 UnityGfxDeviceW:2 Job.Worker*:0-1 *:0-1'}

export UA_PAD_NAME='Xbox 360 Controller'
export UA_KEEP_LOGS=0
export SDL_GAMECONTROLLER_USE_BUTTON_LABELS=0
export XDG_CONFIG_HOME="$port/saves/config"
export UA_STATE_DIR="$port/saves/state"
unset UA_KEYMAP
export NEONABYSS_VIEW=1 UA_RENDER_SIZE=${UA_RENDER_SIZE:-640x480}
if [[ $(uname -r) == 4.4.* && -z ${ANDROID_SLES_OUTPUT:-} ]] && command -v aplay >/dev/null && command -v python3 >/dev/null; then
    export ANDROID_SLES_OUTPUT=pipe
    export ANDROID_SLES_PIPE_CMD='python3 -I -S ../tools/pace_pcm.py | { aplay -q -t raw -f S16_LE -r 48000 -c 2 --buffer-time=85333 --period-time=10667 - || exec aplay -q -D plughw:0,0 -t raw -f S16_LE -r 48000 -c 2 --buffer-time=85333 --period-time=10667 -; }'
fi
if [[ ${NEONABYSS_ZRAM:-1} == 1 ]] && declare -F portcompat_memory_start >/dev/null 2>&1; then
    portcompat_memory_start || true
fi
source "$port/compat/portlibs.sh" || exit 4
source "$port/compat/armhf-graphics.sh" || exit 4
na_game_path="$port/game/lib${arm_libs:+:$arm_libs}"
portcompat_before_exec "$port/ua_host" || true
na_select_graphics || exit 4
cd -- "$port/game"
na_memory_snapshot() {
    awk '/^(MemAvailable:|SwapTotal:|SwapFree:|oom_kill )/ {printf "%s %s ",$1,$2} END{print ""}' /proc/meminfo /proc/vmstat 2>/dev/null || true
}
echo "[neonabyss/R7] start KiB $(na_memory_snapshot)"
HOME="$port/saves" LD_LIBRARY_PATH="$na_game_path" "${PORTLIBS_RUN[@]}" "$port/game" 9>&- &
child=$!
printf '200\n' >"/proc/$child/oom_score_adj" 2>/dev/null || true
result=0
wait "$child" || result=$?
if [[ $result == 137 ]]; then
    echo "[neonabyss/R7] SIGKILL pid=$child KiB $(na_memory_snapshot)"
    if command -v dmesg >/dev/null 2>&1; then
        dmesg 2>/dev/null | grep -Ei "(kill(ed)? process |pid=)$child([^0-9]|$)" | tail -n 4 || true
    fi
fi
child=
printf 'NEONABYSS_EXIT=%s\n' "$result"
exit "$result"
