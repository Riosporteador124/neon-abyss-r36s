#!/bin/bash
# ua_host is ARMhf even when PortMaster and the preparer are AArch64.
# Resolve aliases on tmpfs, since the ROMs partition is often exFAT.
na_aliases=(libMali.so libmali.so libEGL.so libEGL.so.1 libGLESv1_CM.so libGLESv1_CM.so.1
             libGLESv2.so libGLESv2.so.2 libGLESv3.so libgbm.so libgbm.so.1)
na_release_graphics() {
    local alias
    if [[ ${na_gpu_dir:-} == /tmp/neonabyss-gpu.???????? && -d $na_gpu_dir ]]; then
        for alias in "${na_aliases[@]}"; do rm -f -- "$na_gpu_dir/$alias" || true; done
        rmdir -- "$na_gpu_dir" || true
    fi
    na_gpu_dir=
}

na_hash_ok() {
    local sum
    [[ -s $1 ]] || return 1
    sum=$(sha256sum < "$1") || return 1
    [[ ${sum%% *} == "$2" ]]
}

na_profile_matches() {
    # native-graphics has already identified RK3326, Linux 4.4 and /dev/mali0.
    local id='v1.r13p0-01rel0.8747d14aec16ec21ac2b2da252c4ec5f' video=${SDL_VIDEODRIVER:-}
    [[ ${video,,} == kmsdrm && -n $firmware_graphics_dir &&
       -r $firmware_graphics_dir/libMali.so && -z ${DISPLAY:-} && -z ${WAYLAND_DISPLAY:-} ]] || return 1
    LC_ALL=C grep -aFq -- "$id" "$firmware_graphics_dir/libMali.so" 2>/dev/null ||
        na_hash_ok /boot/Image 74fc69c7cf63fd54062cb8cba0c0e1f2ce90a62a8591fe97d34b51066d305b71
}

na_use_included() {
    local profile="$port/compat/rk3326-armhf" runtime="$port/compat/portlibs"
    local driver="$profile/libMali.so" loader="$runtime/ld-linux-armhf.so.3"
    local alias path obj
    if ! na_hash_ok "$driver" c02265ed3168d0be1313bc61f9e6832bf148a5e49bf4090d01e1626bfb17632c ||
       ! na_hash_ok "$profile/libdrm.so.2" a7da1dda85e6396fbcae9d8dad913118d5303a7970fa1eec7078ac33b0325beb ||
       ! na_hash_ok "$profile/libstdc++.so.6" d645196f285c921ad51fb34ab60f83e62c8f7189a3e9505f087395d6de8996e3; then
        echo '[neonabyss] Perfil ARMhf incompleto o dañado en compat/rk3326-armhf.'
        return 1
    fi
    [[ -x $loader ]] || chmod u+x "$loader" 2>/dev/null || return 1
    na_gpu_dir=$(mktemp -d /tmp/neonabyss-gpu.XXXXXXXX) || return 1
    for alias in "${na_aliases[@]}"; do
        ln -s -- "$driver" "$na_gpu_dir/$alias" || return 1
    done
    path="$na_gpu_dir:$profile:$runtime:$na_game_path"
    for obj in "$port/ua_host" "$driver"; do
        portlibs_probe "$loader" "$path" "$obj" || return 1
    done
    PORTLIBS_RUN=("$loader" --library-path "$path" "$port/ua_host")
    export SDL_VIDEO_EGL_DRIVER="$driver" SDL_VIDEO_GL_DRIVER="$driver" ANDROID_SHIM_LIBEGL="$driver"
    printf 'NEONABYSS_GRAPHICS=included-rk3326-g31-r13p0 abi=armhf SDL=private EGL=%s\n' "$driver"
}

na_select_graphics() {
    local key file hdr
    unset LD_LIBRARY_PATH SDL_VIDEO_EGL_DRIVER SDL_VIDEO_GL_DRIVER
    if na_profile_matches; then
        if na_use_included; then return 0; fi
        na_release_graphics
        echo '[neonabyss] No se pudo iniciar el perfil incluido. Probando el firmware.'
    fi
    if [[ -n $neonabyss_egl_driver ]]; then export SDL_VIDEO_EGL_DRIVER="$neonabyss_egl_driver"; fi
    if [[ -n $neonabyss_gl_driver ]]; then export SDL_VIDEO_GL_DRIVER="$neonabyss_gl_driver"; fi
    for key in SDL_VIDEO_EGL_DRIVER SDL_VIDEO_GL_DRIVER ANDROID_SHIM_LIBEGL; do
        file=${!key:-}
        [[ $file == /* ]] || continue
        hdr=$(od -An -tx1 -N20 "$file" 2>/dev/null | tr -d '[:space:]') || hdr=
        if [[ $hdr != 7f454c460101* || ${hdr:36:4} != 2800 ]]; then unset "$key"; fi
    done
    printf 'NEONABYSS_GRAPHICS=firmware abi=armhf video=%s\n' "${SDL_VIDEODRIVER:-auto}"
    portlibs_select "$port" "$port/ua_host" "$na_game_path"
}
