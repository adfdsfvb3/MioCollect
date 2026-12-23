from pathlib import Path
from compression import zstd
from struct import unpack_from
import os, re

ROOT = Path(os.environ['MIO_GAME_DIR']) / 'flamby'

def sections(path):
    with (ROOT / (path+'.gin')).open('rb') as fp:
        header = fp.read(312)
        assert header[:4] == b'GIN\0'
        n, = unpack_from('<I', header, 292)
        index = fp.read(136*n)
        for i in range(n):
            name, offset, size, packed, flags = unpack_from('<64sQIII', index, 136*i)
            fp.seek(offset)
            assert flags == 16
            data = zstd.decompress(fp.read(packed))
            assert len(data) == size
            yield name.rstrip(b'\0').decode(), data
