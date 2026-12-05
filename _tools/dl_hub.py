import urllib.request, os, sys, time

URL = 'https://public-cdn.cloud.unity3d.com/hub/prod/UnityHubSetup.exe'
DST = r'C:\Users\yyb10\游戏开发\_tools\UnityHubSetup.exe'
os.makedirs(os.path.dirname(DST), exist_ok=True)

if os.path.exists(DST) and os.path.getsize(DST) > 100_000_000:
    print('already downloaded', os.path.getsize(DST))
    sys.exit(0)

req = urllib.request.Request(URL, headers={'User-Agent': 'Mozilla/5.0'})
t0 = time.time()
with urllib.request.urlopen(req, timeout=60) as r, open(DST, 'wb') as f:
    total = int(r.headers.get('Content-Length') or 0)
    got = 0
    last = 0
    while True:
        chunk = r.read(1024 * 512)
        if not chunk:
            break
        f.write(chunk)
        got += len(chunk)
        now = time.time()
        if now - last > 3:
            last = now
            sp = got / max(now - t0, 0.001) / 1e6
            print(f'{got/1e6:.0f}MB / {total/1e6:.0f}MB  {sp:.1f}MB/s', flush=True)
print('DONE', got, 'bytes in', round(time.time()-t0, 1), 's')
