"""Compare the released ZIP with a local rebuild. Python 3.9+."""
from pathlib import Path
import struct,sys,zipfile,hashlib
def normalized(raw):
    buf=bytearray(raw)
    def u32(i):return struct.unpack_from('<I',buf,i)[0]
    pe=u32(60)
    assert buf[pe:pe+4]==b'PE\0\0'
    md=buf.index(b'BSJB')
    guid=buf.index(b'#GUID\0',md)
    assert u32(guid-4)==16
    offset=md+u32(guid-8)
    assert offset+16<=len(buf)
    buf[pe+8:pe+12]=bytes(4)
    buf[offset:offset+16]=bytes(16)
    return buf
root=Path(__file__).resolve().parent
with zipfile.ZipFile(sys.argv[1]) as z:
    for name in ['WheelTuning.dll','S13Pilot.dll']:
        data=z.read('CarXFull/Plugins/'+name)
        print(name,hashlib.sha256(data).hexdigest())
        if normalized(data)!=normalized((root/'output'/name).read_bytes()):raise ValueError('Mismatch: '+name)
        print('Match excluding PE timestamp and module GUID')
    for f in (root/'Installer').rglob('*'):
        if f.is_file():assert f.read_bytes()==z.read(f.relative_to(root/'Installer').as_posix())
    print('Installer scripts and manifest match exactly')
