import ctypes, struct

d3dc = ctypes.windll.LoadLibrary("D3Dcompiler_47.dll")
class _ID3DBlobVtbl(ctypes.Structure):
    _fields_ = [
        ("QueryInterface", ctypes.c_void_p),
        ("AddRef", ctypes.c_void_p),
        ("Release", ctypes.c_void_p),
        ("GetBufferPointer", ctypes.CFUNCTYPE(ctypes.c_void_p, ctypes.c_void_p)),
        ("GetBufferSize", ctypes.CFUNCTYPE(ctypes.c_size_t, ctypes.c_void_p)),
    ]

def _blob_bytes(ptr):
    vt = ctypes.cast(ctypes.cast(ptr, ctypes.POINTER(ctypes.c_void_p))[0], ctypes.POINTER(_ID3DBlobVtbl)).contents
    return ctypes.string_at(vt.GetBufferPointer(ptr), vt.GetBufferSize(ptr))

def compile_d3d11_nibble(hlsl_src: str, entry: str, target: str) -> str:
    src_b = hlsl_src.encode("utf-8")
    code = ctypes.c_void_p()
    err = ctypes.c_void_p()
    hr = d3dc.D3DCompile(src_b, len(src_b), b"shader.hlsl", None, None, entry.encode("ascii"), target.encode("ascii"), 1 << 15, 0, ctypes.byref(code), ctypes.byref(err))
    if hr != 0:
        msg = _blob_bytes(err.value).decode("utf-8", "ignore") if err.value else f"hr={hr:#x}"
        raise RuntimeError(f"D3DCompile {target} {entry} failed: {msg}")
    dxbc = _blob_bytes(code.value)
    enc = "".join(chr(97 + (b >> 4)) + chr(97 + (b & 0xF)) for b in dxbc)
    lines = [enc[i:i+64] for i in range(0, len(enc), 64)]
    return target + "\n" + "\n".join(lines)
