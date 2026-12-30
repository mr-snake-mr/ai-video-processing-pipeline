"""Bake reusable mesh instances and impact particles on the OpenCL GPU."""

from ctypes import POINTER, WinDLL, byref, c_char_p, c_float, c_int, c_size_t, c_uint, c_ulonglong, c_void_p
from pathlib import Path


ROOT = Path(__file__).resolve().parent
CL = WinDLL("OpenCL.dll")
PTR = c_void_p
SZ = c_size_t
U = c_uint
FLAGS = c_ulonglong


def api(name, result, *args):
    function = getattr(CL, name)
    function.restype, function.argtypes = result, args
    return function


def check(status):
    if status:
        raise RuntimeError(f"OpenCL call failed with status {status}")


SOURCE = r"""
__kernel void scales(__global float *out) {
    int k=get_global_id(0), ring=k/30, side=k%30;
    float a=(side+.5f*(ring%2))*6.2831853f/30;
    float displacement=sin(ring*.65f+side*.72f)*sin(side*1.1f);
    // Every sample instantiates the same scale glyph on a displaced tube.
    out[k*4]=cos(a);
    out[k*4+1]=sin(a);
    out[k*4+2]=fabs(sin(a+displacement*.7f))*.75f+.25f*fabs(cos(ring*.18f));
    out[k*4+3]=displacement;
}
__kernel void spray(__global float *out) {
    int k=get_global_id(0), i=k%182, frame=k/182;
    float t=frame/30.f, stagger=(i%91)/90.f;
    float born=i<91?4.1f+4.7f*stagger:6.86f+.52f*stagger;
    float age=t-born, span=.42f+.72f*sin(stagger*3.14f);
    float a=i*2.399963f, speed=.32f+(i%17)*.083f;
    out[k*4]=1.52f+cos(a)*speed*age;
    out[k*4+1]=(i<91?.07f:.12f)+sin(stagger*3.14f)*2.9f*age-2.15f*age*age;
    out[k*4+2]=.21f+sin(a)*speed*age;
    out[k*4+3]=(age>0 && age<span && out[k*4+1]>.04f)?1-age/span:0;
}
"""


def bake():
    platform, device, error = PTR(), PTR(), c_int()
    check(api("clGetPlatformIDs", c_int, U, POINTER(PTR), PTR)(1, byref(platform), None))
    check(api("clGetDeviceIDs", c_int, PTR, FLAGS, U, POINTER(PTR), PTR)(
        platform, 4, 1, byref(device), None))
    context = api("clCreateContext", PTR, PTR, U, POINTER(PTR), PTR, PTR, POINTER(c_int))(
        None, 1, byref(device), None, None, byref(error))
    check(error.value)
    queue = api("clCreateCommandQueue", PTR, PTR, PTR, FLAGS, POINTER(c_int))(
        context, device, 0, byref(error))
    check(error.value)
    lines = (c_char_p * 1)(SOURCE.encode())
    program = api("clCreateProgramWithSource", PTR, PTR, U, POINTER(c_char_p), PTR, POINTER(c_int))(
        context, 1, lines, None, byref(error))
    check(error.value)
    build = api("clBuildProgram", c_int, PTR, U, POINTER(PTR), PTR, PTR, PTR)(
        program, 1, byref(device), None, None, None)
    if build:
        from ctypes import create_string_buffer
        log = create_string_buffer(8192)
        api("clGetProgramBuildInfo", c_int, PTR, PTR, U, SZ, PTR, PTR)(
            program, device, 0x1183, len(log), log, None)
        raise RuntimeError(log.value.decode(errors="replace"))
    for name, count, stride in (("scales", 153 * 30, 4), ("spray", 420 * 182, 4)):
        kernel = api("clCreateKernel", PTR, PTR, c_char_p, POINTER(c_int))(
            program, name.encode(), byref(error))
        check(error.value)
        array = (c_float * (count * stride))()
        size = len(array) * 4
        buffer = PTR(api("clCreateBuffer", PTR, PTR, FLAGS, SZ, PTR, POINTER(c_int))(
            context, 1, size, None, byref(error)))
        check(error.value)
        check(api("clSetKernelArg", c_int, PTR, U, SZ, PTR)(kernel, 0, SZ(8), byref(buffer)))
        global_count = SZ(count)
        check(api("clEnqueueNDRangeKernel", c_int, PTR, PTR, U, PTR, POINTER(SZ), PTR, U, PTR, PTR)(
            queue, kernel, 1, None, byref(global_count), None, 0, None, None))
        check(api("clEnqueueReadBuffer", c_int, PTR, PTR, U, SZ, SZ, PTR, U, PTR, PTR)(
            queue, buffer, 1, 0, size, array, 0, None, None))
        (ROOT / f"{name}.bin").write_bytes(bytes(array))
        check(api("clReleaseMemObject", c_int, PTR)(buffer))
        check(api("clReleaseKernel", c_int, PTR)(kernel))
        print(f"OpenCL GPU {name}: {count} instances")
    check(api("clReleaseProgram", c_int, PTR)(program))
    check(api("clReleaseCommandQueue", c_int, PTR)(queue))
    check(api("clReleaseContext", c_int, PTR)(context))


if __name__ == "__main__":
    bake()



