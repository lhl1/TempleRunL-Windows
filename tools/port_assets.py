#!/usr/bin/env python3
"""
Port Temple Run (APK v1.6.1, Unity 4.5.5f1) assets -> Windows Standalone (TempleRun_PC/dist/)
- Merges sharedassets0.assets.split0..53
- Copies Unity 4.5.5f1 Windows Standalone win64 player runtime + Mono + BCL
- Converts 12 ETC_RGB4 textures (format 34) to RGBA32 (format 4)
- Updates m_TargetPlatform (13 Android -> 19 StandaloneWindows64) & PlayerSettings
- Replaces 20 built-in shaders with desktop d3d9/d3d11/opengl versions
- Compiles/emits desktop d3d9 (vs_2_0/ps_2_0) & opengl (ARBvp1/ARBfp1) for custom WP8 Fog & NGUI clip shaders
"""
import os, shutil, struct
import UnityPy
from PIL import Image
from d3d11_compiler import compile_d3d11_nibble

APK_DATA = r"d:\3DS_MAX\2026120_templerun\Temple Run\assets\bin\Data"
WIN_EXTRACTED = r"C:\Users\Administrator\.gemini\antigravity\brain\8095343c-a8b3-4e9e-a489-7a0389350df4\scratch\unity455\extracted\Data"
WIN_VAR = os.path.join(WIN_EXTRACTED, "PlaybackEngines", "windowsstandalonesupport", "Variations", "win64_nondevelopment")
OUT_ROOT = r"d:\3DS_MAX\2026120_templerun\TempleRun_PC\dist"
OUT_DATA = os.path.join(OUT_ROOT, "TempleRun_Data")

TARGET_PLATFORM_WIN64 = 19  # StandaloneWindows64

for d in [OUT_ROOT, OUT_DATA, os.path.join(OUT_DATA, "Managed"), os.path.join(OUT_DATA, "Resources"), os.path.join(OUT_DATA, "Mono")]:
    os.makedirs(d, exist_ok=True)

# 1. Copy Windows Standalone Player executable, Mono runtime, and desktop Resources
shutil.copy2(os.path.join(WIN_VAR, "player_win.exe"), os.path.join(OUT_ROOT, "TempleRun.exe"))

# Mono EmbedRuntime + etc
mono_dst = os.path.join(OUT_DATA, "Mono")
if os.path.exists(mono_dst):
    shutil.rmtree(mono_dst)
shutil.copytree(os.path.join(WIN_VAR, "Data", "Mono"), mono_dst)

# Desktop built-in shaders / resources
shutil.copy2(os.path.join(WIN_VAR, "Data", "Resources", "unity default resources"),
             os.path.join(OUT_DATA, "Resources", "unity default resources"))
shutil.copy2(os.path.join(WIN_EXTRACTED, "Resources", "unity_builtin_extra"),
             os.path.join(OUT_DATA, "Resources", "unity_builtin_extra"))

# Copy BCL Managed DLLs from Unity 4.5.5 + Windows Standalone UnityEngine.dll + APK game Managed DLLs
bcl_dir = os.path.join(WIN_EXTRACTED, "Mono", "lib", "mono", "unity")
managed_dst = os.path.join(OUT_DATA, "Managed")
apk_managed = os.path.join(APK_DATA, "Managed")
for fn in os.listdir(apk_managed):
    if fn.lower() == "unityengine.dll":
        continue
    # Prefer desktop BCL DLL if it exists in Unity 4.5.5 mono/unity, else take APK DLL (game code)
    cand = os.path.join(bcl_dir, fn)
    src = cand if os.path.exists(cand) else os.path.join(apk_managed, fn)
    shutil.copy2(src, os.path.join(managed_dst, fn))
# Add Mono.Security.dll if needed by System.dll
ms_dll = os.path.join(bcl_dir, "Mono.Security.dll")
if os.path.exists(ms_dll):
    shutil.copy2(ms_dll, os.path.join(managed_dst, "Mono.Security.dll"))
shutil.copy2(os.path.join(WIN_VAR, "Data", "Managed", "UnityEngine.dll"),
             os.path.join(managed_dst, "UnityEngine.dll"))
print("Copied Standalone player, Mono, Resources, and Managed DLLs.")

# 2. Copy all APK Data files & merge split files into OUT_DATA
splits = {}
for fn in sorted(os.listdir(APK_DATA)):
    fp = os.path.join(APK_DATA, fn)
    if not os.path.isfile(fp):
        continue
    if ".split" in fn:
        base, idx = fn.rsplit(".split", 1)
        splits.setdefault(base, []).append((int(idx), fp))
    else:
        shutil.copy2(fp, os.path.join(OUT_DATA, fn))

for base, parts in splits.items():
    parts.sort(key=lambda x: x[0])
    with open(os.path.join(OUT_DATA, base), "wb") as out:
        for _, p in parts:
            with open(p, "rb") as src:
                out.write(src.read())
    print(f"Merged {base} ({len(parts)} parts)")

# Re-assert Desktop unity default resources (already target=5) AFTER copying APK_DATA,
# and copy APK's unity_builtin_extra so we preserve exact PathIDs while patching its target_platform & shaders!
shutil.copy2(os.path.join(WIN_VAR, "Data", "Resources", "unity default resources"),
             os.path.join(OUT_DATA, "unity default resources"))
shutil.copy2(os.path.join(WIN_VAR, "Data", "Resources", "unity default resources"),
             os.path.join(OUT_DATA, "Resources", "unity default resources"))
shutil.copy2(os.path.join(APK_DATA, "Resources", "unity_builtin_extra"),
             os.path.join(OUT_DATA, "Resources", "unity_builtin_extra"))

# 3. Build Desktop Shader dictionary from win_default & builtin_extra
def shader_title(sc):
    if not sc:
        return ""
    first = sc.splitlines()[0]
    if '"' in first:
        return first.split('"', 2)[1]
    return ""

desktop_shaders = {}
for rp in [
    os.path.join(WIN_VAR, "Data", "Resources", "unity default resources"),
    os.path.join(WIN_EXTRACTED, "Resources", "unity_builtin_extra"),
]:
    env_r = UnityPy.load(rp)
    for o in env_r.objects:
        if o.type.name == "Shader":
            d = o.read_typetree(check_read=False)
            t = shader_title(d.get("m_Script", ""))
            if t:
                desktop_shaders[t] = d["m_Script"]

# Custom Desktop Shaders (d3d9 vs_2_0/ps_2_0 + opengl ARBvp1/ARBfp1) for the APK's custom GLES shaders!
CUSTOM_SHADERS = {}

# 3a. Temple Run/WP8 (Custom Fog) — exact MainTex * Lightmap + Ambient SH + Linear Fog
CUSTOM_SHADERS["Temple Run/WP8 (Custom Fog)"] = r'''Shader "Temple Run/WP8 (Custom Fog)" {
Properties {
 _MainTex ("Base (RGB)", 2D) = "white" {}
 _Lightmap ("Lightmap", 2D) = "white" {}
}
SubShader {
 LOD 200
 Tags { "RenderType"="Opaque" }
 Pass {
  Name "FORWARD"
  Tags { "LIGHTMODE"="ForwardBase" "SHADOWSUPPORT"="true" "RenderType"="Opaque" }
Program "vp" {
SubProgram "opengl " {
Keywords { "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }
Bind "vertex" Vertex
Bind "normal" Normal
Bind "texcoord" TexCoord0
Bind "texcoord1" TexCoord1
Matrix 5 [_Object2World]
Matrix 9 [glstate_matrix_modelview0]
Vector 13 [unity_SHAr]
Vector 14 [unity_SHAg]
Vector 15 [unity_SHAb]
Vector 16 [unity_SHBr]
Vector 17 [unity_SHBg]
Vector 18 [unity_SHBb]
Vector 19 [unity_SHC]
Vector 20 [unity_Scale]
Vector 21 [unity_FogStart]
Vector 22 [unity_FogEnd]
Vector 23 [_MainTex_ST]
Vector 24 [_Lightmap_ST]
"!!ARBvp1.0
PARAM c[25] = { { 1, 0 },
		state.matrix.mvp,
		program.local[5..24] };
TEMP R0;
TEMP R1;
TEMP R2;
TEMP R3;
DP4 R0.x, vertex.position, c[9];
DP4 R0.y, vertex.position, c[10];
DP4 R0.z, vertex.position, c[11];
DP3 R0.x, R0, R0;
RSQ R0.x, R0.x;
RCP R0.x, R0.x;
ADD R0.y, c[22].x, -R0.x;
ADD R0.z, c[22].x, -c[21].x;
RCP R0.z, R0.z;
MUL_SAT result.texcoord[1].x, R0.y, R0.z;
MUL R1.xyz, vertex.normal, c[20].w;
DP3 R3.w, R1, c[6];
DP3 R2.w, R1, c[7];
DP3 R0.x, R1, c[5];
MOV R0.y, R3.w;
MOV R0.z, R2.w;
MUL R1, R0.xyzz, R0.yzzx;
MOV R0.w, c[0].x;
DP4 R2.z, R0, c[15];
DP4 R2.y, R0, c[14];
DP4 R2.x, R0, c[13];
MUL R0.y, R3.w, R3.w;
DP4 R3.z, R1, c[18];
DP4 R3.y, R1, c[17];
DP4 R3.x, R1, c[16];
MAD R0.y, R0.x, R0.x, -R0;
MUL R1.xyz, R0.y, c[19];
ADD R2.xyz, R2, R3;
ADD result.texcoord[3].xyz, R2, R1;
MOV result.texcoord[2].z, R2.w;
MOV result.texcoord[2].y, R3.w;
MOV result.texcoord[2].x, R0;
MAD result.texcoord[0].zw, vertex.texcoord[1].xyxy, c[24].xyxy, c[24];
MAD result.texcoord[0].xy, vertex.texcoord[0], c[23], c[23].zwzw;
DP4 result.position.w, vertex.position, c[4];
DP4 result.position.z, vertex.position, c[3];
DP4 result.position.y, vertex.position, c[2];
DP4 result.position.x, vertex.position, c[1];
END
"
}
SubProgram "d3d9 " {
Keywords { "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }
Bind "vertex" Vertex
Bind "normal" Normal
Bind "texcoord" TexCoord0
Bind "texcoord1" TexCoord1
Matrix 0 [glstate_matrix_mvp]
Matrix 4 [_Object2World]
Matrix 8 [glstate_matrix_modelview0]
Vector 12 [unity_SHAr]
Vector 13 [unity_SHAg]
Vector 14 [unity_SHAb]
Vector 15 [unity_SHBr]
Vector 16 [unity_SHBg]
Vector 17 [unity_SHBb]
Vector 18 [unity_SHC]
Vector 19 [unity_Scale]
Vector 20 [unity_FogStart]
Vector 21 [unity_FogEnd]
Vector 22 [_MainTex_ST]
Vector 23 [_Lightmap_ST]
"vs_2_0
def c24, 1.00000000, 0, 0, 0
dcl_position0 v0
dcl_normal0 v1
dcl_texcoord0 v2
dcl_texcoord1 v3
dp4 r0.x, v0, c8
dp4 r0.y, v0, c9
dp4 r0.z, v0, c10
dp3 r0.x, r0, r0
rsq r0.x, r0.x
rcp r0.x, r0.x
add r0.y, c21.x, -r0.x
add r0.z, c21.x, -c20.x
rcp r0.z, r0.z
mul_sat oT1.x, r0.y, r0.z
mul r1.xyz, v1, c19.w
dp3 r3.w, r1, c5
dp3 r2.w, r1, c6
dp3 r0.x, r1, c4
mov r0.y, r3.w
mov r0.z, r2.w
mul r1, r0.xyzz, r0.yzzx
mov r0.w, c24.x
dp4 r2.z, r0, c14
dp4 r2.y, r0, c13
dp4 r2.x, r0, c12
mul r0.y, r3.w, r3.w
dp4 r3.z, r1, c17
dp4 r3.y, r1, c16
dp4 r3.x, r1, c15
mad r0.y, r0.x, r0.x, -r0
mul r1.xyz, r0.y, c18
add r2.xyz, r2, r3
add oT3.xyz, r2, r1
mov oT2.z, r2.w
mov oT2.y, r3.w
mov oT2.x, r0
mad oT0.zw, v3.xyxy, c23.xyxy, c23
mad oT0.xy, v2, c22, c22.zwzw
dp4 oPos.w, v0, c3
dp4 oPos.z, v0, c2
dp4 oPos.y, v0, c1
dp4 oPos.x, v0, c0
"
}
}
Program "fp" {
SubProgram "opengl " {
Keywords { "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }
Vector 0 [_WorldSpaceLightPos0]
Vector 1 [_LightColor0]
Vector 2 [unity_FogColor]
SetTexture 0 [_MainTex] 2D 0
SetTexture 1 [_Lightmap] 2D 1
"!!ARBfp1.0
PARAM c[4] = { program.local[0..2],
		{ 0, 2 } };
TEMP R0;
TEMP R1;
TEMP R2;
TEX R0, fragment.texcoord[0], texture[0], 2D;
TEX R1.xyz, fragment.texcoord[0].zwzw, texture[1], 2D;
MUL R0.xyz, R0, R1;
DP3 R1.w, fragment.texcoord[2], c[0];
MAX R1.w, R1.w, c[3].x;
MUL R1.xyz, R0, c[1];
MUL R1.xyz, R1, R1.w;
MUL R2.xyz, R0, fragment.texcoord[3];
MAD R0.xyz, R1, c[3].y, R2;
LRP result.color.xyz, fragment.texcoord[1].x, R0, c[2];
MOV result.color.w, R0.w;
END
"
}
SubProgram "d3d9 " {
Keywords { "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }
Vector 0 [_WorldSpaceLightPos0]
Vector 1 [_LightColor0]
Vector 2 [unity_FogColor]
SetTexture 0 [_MainTex] 2D 0
SetTexture 1 [_Lightmap] 2D 1
"ps_2_0
dcl_2d s0
dcl_2d s1
def c3, 0.00000000, 2.00000000, 0, 0
dcl t0
dcl t1.x
dcl t2.xyz
dcl t3.xyz
mov r0.y, t0.w
mov r0.x, t0.z
mov r1.xy, r0
texld r0, t0, s0
texld r1, r1, s1
mul r2.xyz, r0, r1
dp3_pp r1.x, t2, c0
max_pp r1.x, r1.x, c3.x
mul_pp r3.xyz, r2, c1
mul_pp r3.xyz, r3, r1.x
mul_pp r4.xyz, r2, t3
mad_pp r3.xyz, r3, c3.y, r4
lrp_pp r2.xyz, t1.x, r3, c2
mov_pp r2.w, r0.w
mov_pp oC0, r2
"
}
}
 }
}
Fallback "VertexLit"
}
'''

# 3b. NGUI SoftClip Shader (Store / Objectives scrolling clip!)
CUSTOM_SHADERS["Unlit/Transparent Colored (SoftClip)"] = r'''Shader "Unlit/Transparent Colored (SoftClip)" {
Properties {
 _MainTex ("Base (RGB), Alpha (A)", 2D) = "white" {}
}
SubShader {
 LOD 200
 Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
 Pass {
  Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
  ZWrite Off
  Cull Off
  Fog { Mode Off }
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask RGB
  Offset -1, -1
Program "vp" {
SubProgram "opengl " {
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
Vector 5 [_MainTex_ST]
"!!ARBvp1.0
PARAM c[6] = { program.local[0],
		state.matrix.mvp,
		program.local[5] };
MOV result.color, vertex.color;
MOV result.texcoord[0].xy, vertex.texcoord[0];
MAD result.texcoord[1].xy, vertex.position.xyxy, c[5].xyxy, c[5].zwzw;
DP4 result.position.w, vertex.position, c[4];
DP4 result.position.z, vertex.position, c[3];
DP4 result.position.y, vertex.position, c[2];
DP4 result.position.x, vertex.position, c[1];
END
"
}
SubProgram "d3d9 " {
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
Matrix 0 [glstate_matrix_mvp]
Vector 4 [_MainTex_ST]
"vs_2_0
dcl_position0 v0
dcl_color0 v1
dcl_texcoord0 v2
mov oD0, v1
mov oT0.xy, v2
mad oT1.xy, v0.xy, c4.xy, c4.zw
dp4 oPos.w, v0, c3
dp4 oPos.z, v0, c2
dp4 oPos.y, v0, c1
dp4 oPos.x, v0, c0
"
}
}
Program "fp" {
SubProgram "opengl " {
Vector 0 [_ClipSharpness]
SetTexture 0 [_MainTex] 2D 0
"!!ARBfp1.0
PARAM c[2] = { program.local[0],
		{ 1, 0 } };
TEMP R0;
TEMP R1;
ABS R0.xy, fragment.texcoord[1];
ADD R0.xy, c[1].x, -R0;
MUL R0.xy, R0, c[0];
MIN R0.x, R0.x, R0.y;
MOV_SAT R0.w, R0.x;
TEX R1, fragment.texcoord[0], texture[0], 2D;
MUL R1, R1, fragment.color;
MUL result.color.w, R1.w, R0.w;
MOV result.color.xyz, R1;
END
"
}
SubProgram "d3d9 " {
Vector 0 [_ClipSharpness]
SetTexture 0 [_MainTex] 2D 0
"ps_2_0
dcl_2d s0
def c1, 1.00000000, 0.00000000, 0, 0
dcl t0.xy
dcl t1.xy
dcl v0
abs r0.xy, t1
add r0.xy, c1.x, -r0
mul r0.xy, r0, c0
min r0.x, r0.x, r0.y
mov_sat r0.w, r0.x
texld r1, t0, s0
mul r1, r1, v0
mul r1.w, r1.w, r0.w
mov oC0, r1
"
}
}
 }
}
SubShader {
 LOD 100
 Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
 Pass {
  ZWrite Off
  Cull Off
  Fog { Mode Off }
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask RGB
  ColorMaterial AmbientAndDiffuse
  SetTexture [_MainTex] { combine texture * primary }
 }
}
}
'''

# 3c. NGUI AlphaClip & HardClip (share exact clip math; SoftClip-style with sharp cutoff)
CUSTOM_SHADERS["Unlit/Transparent Colored (AlphaClip)"] = CUSTOM_SHADERS["Unlit/Transparent Colored (SoftClip)"].replace(
    'Shader "Unlit/Transparent Colored (SoftClip)"', 'Shader "Unlit/Transparent Colored (AlphaClip)"'
).replace(
    "PARAM c[2] = { program.local[0],\n\t\t{ 1, 0 } };",
    "PARAM c[2] = { program.local[0],\n\t\t{ 1, 1000 } };"
).replace(
    "MIN R0.x, R0.x, R0.y;",
    "MIN R0.x, R0.x, R0.y;\nMUL R0.x, R0.x, c[1].y;"
).replace(
    "def c1, 1.00000000, 0.00000000, 0, 0",
    "def c1, 1.00000000, 1000.00000000, 0, 0"
).replace(
    "mul r0.xy, r0, c0",
    "mul r0.xy, r0, c1.y"
)

CUSTOM_SHADERS["Unlit/Premultiplied Alpha/Transparent Colored (AlphaClip)"] = CUSTOM_SHADERS["Unlit/Transparent Colored (AlphaClip)"].replace(
    'Shader "Unlit/Transparent Colored (AlphaClip)"', 'Shader "Unlit/Premultiplied Alpha/Transparent Colored (AlphaClip)"'
).replace("Blend SrcAlpha OneMinusSrcAlpha", "Blend One OneMinusSrcAlpha")

CUSTOM_SHADERS["Unlit/Transparent Colored (HardClip)"] = CUSTOM_SHADERS["Unlit/Transparent Colored (AlphaClip)"].replace(
    'Shader "Unlit/Transparent Colored (AlphaClip)"', 'Shader "Unlit/Transparent Colored (HardClip)"'
)

CUSTOM_SHADERS["Unlit/Masked Colored"] = r'''Shader "Unlit/Masked Colored" {
Properties {
 _MainTex ("Base (RGB) Mask (A)", 2D) = "white" {}
 _Color ("Tint Color", Color) = (1,1,1,1)
}
SubShader {
 LOD 100
 Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
 Pass {
  Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
  ZWrite Off
  Cull Off
  Fog { Mode Off }
  ColorMask RGB
  ColorMaterial AmbientAndDiffuse
  SetTexture [_MainTex] { combine texture * primary }
  SetTexture [_MainTex] { ConstantColor [_Color] combine previous * constant }
 }
}
}
'''

CUSTOM_SHADERS["Unlit/Transparent Colored (Packed)"] = r'''Shader "Unlit/Transparent Colored (Packed)" {
Properties {
 _MainTex ("Base (RGB), Alpha (A)", 2D) = "white" {}
}
SubShader {
 LOD 200
 Tags { "QUEUE"="Transparent" "IGNOREPROJECTOR"="true" "RenderType"="Transparent" }
 Pass {
  ZWrite Off
  Cull Off
  Fog { Mode Off }
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask RGB
  Offset -1, -1
Program "vp" {
SubProgram "opengl " {
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
"!!ARBvp1.0
PARAM c[5] = { program.local[0], state.matrix.mvp };
MOV result.color, vertex.color;
MOV result.texcoord[0].xy, vertex.texcoord[0];
DP4 result.position.w, vertex.position, c[4];
DP4 result.position.z, vertex.position, c[3];
DP4 result.position.y, vertex.position, c[2];
DP4 result.position.x, vertex.position, c[1];
END
"
}
SubProgram "d3d9 " {
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
Matrix 0 [glstate_matrix_mvp]
"vs_2_0
dcl_position0 v0
dcl_color0 v1
dcl_texcoord0 v2
mov oD0, v1
mov oT0.xy, v2
dp4 oPos.w, v0, c3
dp4 oPos.z, v0, c2
dp4 oPos.y, v0, c1
dp4 oPos.x, v0, c0
"
}
}
Program "fp" {
SubProgram "opengl " {
SetTexture 0 [_MainTex] 2D 0
"!!ARBfp1.0
PARAM c[1] = { { 4, 1, 2, 3 } };
TEMP R0;
TEMP R1;
TEX R0, fragment.texcoord[0], texture[0], 2D;
MAD_SAT R1.x, fragment.color.w, c[0].x, -c[0].y;
MAD_SAT R1.y, fragment.color.w, c[0].x, -c[0].z;
MAD_SAT R1.z, fragment.color.w, c[0].x, -c[0].w;
LRP R0.x, R1.x, R0.y, R0.x;
LRP R0.x, R1.y, R0.z, R0.x;
LRP result.color.w, R1.z, R0.w, R0.x;
MOV result.color.xyz, fragment.color;
END
"
}
SubProgram "d3d9 " {
SetTexture 0 [_MainTex] 2D 0
"ps_2_0
dcl_2d s0
def c0, 4.00000000, -1.00000000, -2.00000000, -3.00000000
dcl t0.xy
dcl v0
texld r0, t0, s0
mad_sat r1.x, v0.w, c0.x, c0.y
mad_sat r1.y, v0.w, c0.x, c0.z
mad_sat r1.z, v0.w, c0.x, c0.w
lrp r0.x, r1.x, r0.y, r0.x
lrp r0.x, r1.y, r0.z, r0.x
lrp r0.w, r1.z, r0.w, r0.x
mov r0.xyz, v0
mov oC0, r0
"
}
}
 }
}
Fallback Off
}
'''

def patch_shader_script_raw(o, new_script):
    raw = bytearray(o.get_raw_data())
    nlen = struct.unpack_from("<i", raw, 0)[0]
    off = 4 + ((nlen + 3) & ~3)
    slen = struct.unpack_from("<i", raw, off)[0]
    off2 = off + 4 + ((slen + 3) & ~3)
    sb = new_script.encode("utf-8")
    pad = (-len(sb)) & 3
    new_raw = bytes(raw[:off]) + struct.pack("<i", len(sb)) + sb + (b"\x00" * pad) + bytes(raw[off2:])
    o.set_raw_data(new_raw)

# Compile D3D11 vs_4_0 / ps_4_0 bytecode (nibble-encoded DXBC) for Windows DX11!
wp8_d3d11_vs = compile_d3d11_nibble(r"""
cbuffer Globals : register(b0) {
    float4 _Pad0[4];
    float4 _MainTex_ST;
    float4 _Lightmap_ST;
    float4 unity_FogStart;
    float4 unity_FogEnd;
};
cbuffer UnityLighting : register(b1) {
    float4 _PadL[38];
    float4 unity_SHAr;
    float4 unity_SHAg;
    float4 unity_SHAb;
    float4 unity_SHBr;
    float4 unity_SHBg;
    float4 unity_SHBb;
    float4 unity_SHC;
};
cbuffer UnityPerDraw : register(b2) {
    float4x4 glstate_matrix_mvp;
    float4x4 glstate_matrix_modelview0;
    float4x4 _PadD;
    float4x4 _Object2World;
    float4 unity_Scale;
};
struct VSIn {
    float4 pos : POSITION;
    float3 norm : NORMAL;
    float2 uv0 : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
};
struct VSOut {
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float fog : TEXCOORD1;
    float3 wnorm : TEXCOORD2;
    float3 sh : TEXCOORD3;
};
VSOut main(VSIn v) {
    VSOut o;
    o.pos = mul(glstate_matrix_mvp, v.pos);
    float3 vp = mul(glstate_matrix_modelview0, v.pos).xyz;
    float dist = length(vp);
    float fs = (unity_FogEnd.x > unity_FogStart.x + 1.0) ? unity_FogStart.x : 100.0;
    float fe = (unity_FogEnd.x > unity_FogStart.x + 1.0) ? unity_FogEnd.x : 400.0;
    o.fog = saturate((fe - dist) / (fe - fs));
    o.uv.xy = v.uv0 * _MainTex_ST.xy + _MainTex_ST.zw;
    o.uv.zw = v.uv1 * _Lightmap_ST.xy + _Lightmap_ST.zw;
    float3 n = v.norm * unity_Scale.w;
    float3 wn = float3(dot(n, _Object2World[0].xyz), dot(n, _Object2World[1].xyz), dot(n, _Object2World[2].xyz));
    o.wnorm = wn;
    float4 n4 = float4(wn, 1.0);
    float3 x1 = float3(dot(unity_SHAr, n4), dot(unity_SHAg, n4), dot(unity_SHAb, n4));
    float4 vb = n4.xyzz * n4.yzzx;
    float3 x2 = float3(dot(unity_SHBr, vb), dot(unity_SHBg, vb), dot(unity_SHBb, vb));
    float vc = wn.x * wn.x - wn.y * wn.y;
    o.sh = max(x1 + x2 + unity_SHC.xyz * vc, float3(0.0, 0.0, 0.0));
    return o;
}
""", "main", "vs_4_0")

wp8_d3d11_ps = compile_d3d11_nibble(r"""
Texture2D _MainTex : register(t0);
SamplerState sampler_MainTex : register(s0);
Texture2D _Lightmap : register(t1);
SamplerState sampler_Lightmap : register(s1);
cbuffer Globals : register(b0) {
    float4 _Pad0;
    float4 _LightColor0;
    float4 unity_FogColor;
};
cbuffer UnityLighting : register(b1) {
    float4 _WorldSpaceLightPos0;
};
struct PSIn {
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float fog : TEXCOORD1;
    float3 wnorm : TEXCOORD2;
    float3 sh : TEXCOORD3;
};
float4 main(PSIn i) : SV_Target {
    float4 tex = _MainTex.Sample(sampler_MainTex, i.uv.xy);
    float3 lm = _Lightmap.Sample(sampler_Lightmap, i.uv.zw).rgb;
    float3 albedo = tex.rgb * lm;
    float ndotl = max(0.0, dot(i.wnorm, _WorldSpaceLightPos0.xyz)) * 2.0;
    float3 c = albedo * i.sh + (albedo * _LightColor0.rgb) * ndotl;
    float3 fc = (dot(unity_FogColor.rgb, float3(1,1,1)) > 0.001) ? unity_FogColor.rgb : float3(0.196078, 0.321569, 0.337255);
    c = lerp(fc, c, i.fog);
    return float4(c, tex.a);
}
""", "main", "ps_4_0")

softclip_d3d11_vs = compile_d3d11_nibble(r"""
cbuffer Globals : register(b0) { float4 _MainTex_ST; };
cbuffer UnityPerDraw : register(b1) { float4x4 glstate_matrix_mvp; };
struct VSIn { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
struct VSOut { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 clipUV : TEXCOORD1; };
VSOut main(VSIn v) {
    VSOut o;
    o.pos = mul(glstate_matrix_mvp, v.pos);
    o.col = v.col;
    o.uv = v.uv;
    o.clipUV = v.pos.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    return o;
}
""", "main", "vs_4_0")

softclip_d3d11_ps = compile_d3d11_nibble(r"""
Texture2D _MainTex : register(t0);
SamplerState sampler_MainTex : register(s0);
cbuffer Globals : register(b0) { float4 _ClipSharpness; };
struct PSIn { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 clipUV : TEXCOORD1; };
float4 main(PSIn i) : SV_Target {
    float2 factor = (float2(1.0, 1.0) - abs(i.clipUV)) * _ClipSharpness.xy;
    float4 c = _MainTex.Sample(sampler_MainTex, i.uv) * i.col;
    c.a *= saturate(min(factor.x, factor.y));
    return c;
}
""", "main", "ps_4_0")

alphaclip_d3d11_ps = compile_d3d11_nibble(r"""
Texture2D _MainTex : register(t0);
SamplerState sampler_MainTex : register(s0);
struct PSIn { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 clipUV : TEXCOORD1; };
float4 main(PSIn i) : SV_Target {
    float2 f = abs(i.clipUV);
    float4 c = _MainTex.Sample(sampler_MainTex, i.uv) * i.col;
    if (max(f.x, f.y) > 1.0) c.a = 0.0;
    return c;
}
""", "main", "ps_4_0")

hardclip_d3d11_ps = compile_d3d11_nibble(r"""
Texture2D _MainTex : register(t0);
SamplerState sampler_MainTex : register(s0);
struct PSIn { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 clipUV : TEXCOORD1; };
float4 main(PSIn i) : SV_Target {
    float2 f = abs(i.clipUV);
    if (max(f.x, f.y) > 1.0) discard;
    return _MainTex.Sample(sampler_MainTex, i.uv) * i.col;
}
""", "main", "ps_4_0")

packed_d3d11_vs = compile_d3d11_nibble(r"""
cbuffer UnityPerDraw : register(b0) { float4x4 glstate_matrix_mvp; };
struct VSIn { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
struct VSOut { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
VSOut main(VSIn v) { VSOut o; o.pos = mul(glstate_matrix_mvp, v.pos); o.col = v.col; o.uv = v.uv; return o; }
""", "main", "vs_4_0")

packed_d3d11_ps = compile_d3d11_nibble(r"""
Texture2D _MainTex : register(t0);
SamplerState sampler_MainTex : register(s0);
struct PSIn { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
float4 main(PSIn i) : SV_Target {
    float4 m = _MainTex.Sample(sampler_MainTex, i.uv);
    float4 c = i.col;
    float a1 = saturate(c.a * 4.0 - 1.0);
    float a2 = saturate(c.a * 4.0 - 2.0);
    float a3 = saturate(c.a * 4.0 - 3.0);
    float w = lerp(lerp(lerp(m.r, m.g, a1), m.b, a2), m.a, a3);
    return float4(c.rgb, w);
}
""", "main", "ps_4_0")

# Inject SubProgram "d3d11 " into CUSTOM_SHADERS!
CUSTOM_SHADERS["Temple Run/WP8 (Custom Fog)"] = CUSTOM_SHADERS["Temple Run/WP8 (Custom Fog)"].replace(
    '}\n}\nProgram "fp" {',
    f'''}}
SubProgram "d3d11 " {{
Keywords {{ "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }}
Bind "vertex" Vertex
Bind "normal" Normal
Bind "texcoord" TexCoord0
Bind "texcoord1" TexCoord1
ConstBuffer "$Globals" 128
Vector 64 [_MainTex_ST]
Vector 80 [_Lightmap_ST]
Vector 96 [unity_FogStart]
Vector 112 [unity_FogEnd]
ConstBuffer "UnityLighting" 720
Vector 608 [unity_SHAr]
Vector 624 [unity_SHAg]
Vector 640 [unity_SHAb]
Vector 656 [unity_SHBr]
Vector 672 [unity_SHBg]
Vector 688 [unity_SHBb]
Vector 704 [unity_SHC]
ConstBuffer "UnityPerDraw" 336
Matrix 0 [glstate_matrix_mvp]
Matrix 64 [glstate_matrix_modelview0]
Matrix 192 [_Object2World]
Vector 320 [unity_Scale]
BindCB  "$Globals" 0
BindCB  "UnityLighting" 1
BindCB  "UnityPerDraw" 2
"{wp8_d3d11_vs}
"
}}
}}
Program "fp" {{'''
).replace(
    '}\n}\n }\n}\nFallback "VertexLit"',
    f'''}}
SubProgram "d3d11 " {{
Keywords {{ "DIRECTIONAL" "SHADOWS_OFF" "LIGHTMAP_OFF" "DIRLIGHTMAP_OFF" }}
SetTexture 0 [_MainTex] 2D 0
SetTexture 1 [_Lightmap] 2D 1
ConstBuffer "$Globals" 128
Vector 16 [_LightColor0]
Vector 32 [unity_FogColor]
ConstBuffer "UnityLighting" 720
Vector 0 [_WorldSpaceLightPos0]
BindCB  "$Globals" 0
BindCB  "UnityLighting" 1
"{wp8_d3d11_ps}
"
}}
}}
 }}
}}
Fallback "VertexLit"'''
)

def inject_ngui_d3d11(shader_src, fp_cb_decl, ps_blob):
    s = shader_src.replace(
        '}\n}\nProgram "fp" {',
        f'''}}
SubProgram "d3d11 " {{
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
ConstBuffer "$Globals" 16
Vector 0 [_MainTex_ST]
ConstBuffer "UnityPerDraw" 336
Matrix 0 [glstate_matrix_mvp]
BindCB  "$Globals" 0
BindCB  "UnityPerDraw" 1
"{softclip_d3d11_vs}
"
}}
}}
Program "fp" {{'''
    ).replace(
        '}\n}\n }\n}\nSubShader {',
        f'''}}
SubProgram "d3d11 " {{
SetTexture 0 [_MainTex] 2D 0
{fp_cb_decl}"{ps_blob}
"
}}
}}
 }}
}}
SubShader {{'''
    )
    return s

CUSTOM_SHADERS["Unlit/Transparent Colored (SoftClip)"] = inject_ngui_d3d11(
    CUSTOM_SHADERS["Unlit/Transparent Colored (SoftClip)"],
    'ConstBuffer "$Globals" 16\nVector 0 [_ClipSharpness]\nBindCB  "$Globals" 0\n',
    softclip_d3d11_ps
)
CUSTOM_SHADERS["Unlit/Transparent Colored (AlphaClip)"] = inject_ngui_d3d11(
    CUSTOM_SHADERS["Unlit/Transparent Colored (AlphaClip)"], "", alphaclip_d3d11_ps
)
CUSTOM_SHADERS["Unlit/Premultiplied Alpha/Transparent Colored (AlphaClip)"] = inject_ngui_d3d11(
    CUSTOM_SHADERS["Unlit/Premultiplied Alpha/Transparent Colored (AlphaClip)"], "", alphaclip_d3d11_ps
)
CUSTOM_SHADERS["Unlit/Transparent Colored (HardClip)"] = inject_ngui_d3d11(
    CUSTOM_SHADERS["Unlit/Transparent Colored (HardClip)"], "", hardclip_d3d11_ps
)
CUSTOM_SHADERS["Unlit/Transparent Colored (Packed)"] = CUSTOM_SHADERS["Unlit/Transparent Colored (Packed)"].replace(
    '}\n}\nProgram "fp" {',
    f'''}}
SubProgram "d3d11 " {{
Bind "vertex" Vertex
Bind "color" Color
Bind "texcoord" TexCoord0
ConstBuffer "UnityPerDraw" 336
Matrix 0 [glstate_matrix_mvp]
BindCB  "UnityPerDraw" 0
"{packed_d3d11_vs}
"
}}
}}
Program "fp" {{'''
).replace(
    '}\n}\n }\n}\nFallback Off',
    f'''}}
SubProgram "d3d11 " {{
SetTexture 0 [_MainTex] 2D 0
"{packed_d3d11_ps}
"
}}
}}
 }}
}}
Fallback Off'''
)

# 4. Iterate all serialized files in OUT_DATA: retarget platform, convert ETC1 textures, replace Shaders, patch mainData
etc_converted = 0
shaders_replaced = 0
files_retargeted = 0

env = UnityPy.load(OUT_DATA)
for fname, af in env.files.items():
    if "unity default resources" in fname.lower():
        continue
    if not hasattr(af, "objects") or not hasattr(af, "save"):
        continue

    changed = False
    if hasattr(af, "_m_target_platform") and int(af._m_target_platform) != TARGET_PLATFORM_WIN64:
        af._m_target_platform = TARGET_PLATFORM_WIN64
        af.target_platform = UnityPy.enums.BuildTarget.StandaloneWindows64
        files_retargeted += 1
        changed = True

    for _, o in af.objects.items():
        if o.type.name == "Texture2D":
            try:
                t = o.read()
                if int(t.m_TextureFormat) == 34:  # ETC_RGB4 -> RGBA32
                    img = t.image.convert("RGBA")
                    t.set_image(img, target_format=UnityPy.enums.TextureFormat.RGBA32)
                    t.save()
                    etc_converted += 1
                    changed = True
            except Exception as e:
                print(f"  WARN tex convert {fname} pid={o.path_id}: {e}")

        elif o.type.name == "Shader":
            try:
                d = o.read_typetree(check_read=False)
                sc = d.get("m_Script", "")
                title = shader_title(sc)
                if title in CUSTOM_SHADERS:
                    patch_shader_script_raw(o, CUSTOM_SHADERS[title])
                    shaders_replaced += 1
                    changed = True
                elif title in desktop_shaders and "gles" in sc:
                    patch_shader_script_raw(o, desktop_shaders[title])
                    shaders_replaced += 1
                    changed = True
            except Exception as e:
                print(f"  WARN shader {fname} pid={o.path_id}: {e}")

        elif af.name == "mainData" and o.type.name == "PlayerSettings":
            try:
                ps = o.read_typetree(check_read=False)
                ps["productName"] = "Temple Run"
                ps["defaultScreenWidth"] = 540
                ps["defaultScreenHeight"] = 960
                ps["defaultIsFullScreen"] = False
                ps["defaultIsNativeResolution"] = False
                ps["resizableWindow"] = True
                ps["displayResolutionDialog"] = 0  # Disabled launcher popup; straight into game!
                ps["runInBackground"] = True
                ps["usePlayerLog"] = True
                ps["m_UseDX11"] = True
                o.save_typetree(ps)
                changed = True
                print("Patched mainData PlayerSettings (540x960 Windowed, Direct3D11)")
            except Exception as e:
                print("  WARN PlayerSettings:", e)

    if changed:
        out_fp = fname if os.path.exists(fname) else os.path.join(OUT_DATA, af.name)
        saved_bytes = af.save()
        with open(out_fp, "wb") as f:
            f.write(saved_bytes)

print(f"Done! Retargeted={files_retargeted} files, ETC1->RGBA32={etc_converted}, Shaders desktopized={shaders_replaced}")
