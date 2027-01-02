"""칼파 실기 점검 구동기. KalpaSelfTest.dll 을 빌드한 뒤 쓴다(Pillow 필요).

  python drive.py boot            DLL 을 Mods 에 넣고 소리 없이 켜서 커스텀 곡 목록까지 간다(약 25초)
  python drive.py play 3          커스텀 곡 3번(0부터)을 시작한다. 설정을 바꾼 뒤 다시 불러도 된다
  python drive.py cmd "cinema"    점검 도구에 명령을 보내고 답을 보여 준다(명령은 SelfTest.cs 맨 위)
  python drive.py shot 이름       게임 창만 찍는다(다른 창에 가려져 있어도 된다)
  python drive.py conf CinemaOpacity=0.5 AutoPlay=1   설정을 바꾼다. 처음 바꿀 때 원본을 보관한다
  python drive.py end             게임을 끄고 DLL 을 지우고 설정을 원본으로 되돌린다

결과와 화면은 임시 폴더의 kalpa-selftest 에 남는다. 게임 폴더는 KALPA_GAME_DIR 로 바꾼다.
"""
import ctypes, os, re, shutil, subprocess, sys, tempfile, time
from ctypes import wintypes as w

GAME = os.environ.get('KALPA_GAME_DIR', r'H:\steam\steamapps\common\KALPA CosmicSymphony')
HERE = os.path.dirname(os.path.abspath(__file__))
RUN = os.path.join(tempfile.gettempdir(), 'kalpa-selftest')
LOG = os.path.join(GAME, 'MelonLoader', 'Latest.log')
DLL = os.path.join(GAME, 'Mods', 'KalpaSelfTest.dll')
CONF = os.path.join(GAME, 'SaveCustomKey', 'config.txt')
CONF_BACKUP = os.path.join(RUN, 'config.original.txt')
PID = os.path.join(RUN, 'pid.txt')


def log():
    try:
        with open(LOG, encoding='utf-8', errors='replace') as f:
            return f.read()
    except OSError:
        return ''


def read_pid():
    with open(PID, encoding='utf-8') as f:
        return f.read().strip()


def alive():
    if not os.path.exists(PID):
        return False
    pid = read_pid()
    out = subprocess.run(['tasklist', '/FI', f'PID eq {pid}', '/FI', 'IMAGENAME eq KALPA CosmicSymphony.exe', '/NH'],
                         capture_output=True, text=True, errors='replace').stdout
    return pid in out


def until(check, sec, step=0.3):
    end = time.time() + sec
    while time.time() < end:
        if check():
            return True
        time.sleep(step)
    return False


def cmd(line, sec=6):
    start, tmp = len(log()), os.path.join(RUN, 'cmd.tmp')
    with open(tmp, 'w', encoding='utf-8') as f:
        f.write(line)
    os.replace(tmp, os.path.join(RUN, 'cmd.txt'))
    pat, hit = re.compile(re.escape('[SelfTest] ' + line) + r' -> (.*)'), []

    def answered():
        m = pat.search(log()[start:])
        if m:
            hit.append(m.group(1))
        return bool(m)
    until(answered, sec, 0.1)
    return hit[0] if hit else '답 없음'


def boot():
    if alive():
        sys.exit('이미 켜져 있음')
    os.makedirs(RUN, exist_ok=True)
    shutil.copy(os.path.join(HERE, 'bin', 'Release', 'net6.0', 'KalpaSelfTest.dll'), DLL)
    old = os.path.getmtime(LOG) if os.path.exists(LOG) else 0
    env = dict(os.environ, SteamAppId='2717010', SteamGameId='2717010', KALPA_CC_SELFTEST='1', KALPA_CC_SELFTEST_DIR=RUN)
    p = subprocess.Popen([os.path.join(GAME, 'KALPA CosmicSymphony.exe')], cwd=GAME, env=env, stdin=subprocess.DEVNULL,
                         stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x208)
    with open(PID, 'w') as f:
        f.write(str(p.pid))
    until(lambda: os.path.exists(LOG) and os.path.getmtime(LOG) != old and '[SelfTest] 무음' in log(), 40)

    def title():
        if 'SceneLobby' in cmd('state'):
            return True
        cmd('skip')
        return False
    # 타이틀이 준비되기 전에 누르면 예외가 나므로 받아들여질 때까지 다시 누른다.
    ok = until(title, 30) and until(lambda: cmd('key') == 'ok', 20, 1)
    time.sleep(3.5)   # 로비로 넘어가는 동안 곡 데이터를 읽는다. 그 전에 목록으로 가면 빈 목록이 뜬다.
    return ok and song_list()


def song_list():
    cmd('list')
    ok = until(lambda: 'ScenePlayList' in cmd('state'), 15)
    time.sleep(2.5)
    cmd('hide')
    return ok


def play(n):
    if 'ScenePlayList' not in cmd('state'):
        song_list()
    cmd(f'start {n}')
    return until(lambda: re.search(r'playing=True t=[1-9]', cmd('state')), 30)


def conf(pairs):
    os.makedirs(RUN, exist_ok=True)
    if not os.path.exists(CONF_BACKUP):
        shutil.copy(CONF, CONF_BACKUP)
    with open(CONF, encoding='utf-8', newline='') as f:
        s = f.read()
    for pair in pairs:
        key, value = pair.split('=', 1)
        s, n = re.subn(rf'(?m)^{re.escape(key)}=[^\r\n]*', f'{key}={value}', s)
        if n != 1:
            sys.exit(f'설정에 {key} 항목이 {n}개')
    with open(CONF, 'w', encoding='utf-8', newline='') as f:
        f.write(s)


def end():
    if alive():
        cmd('quit', 3)
        if not until(lambda: not alive(), 15):
            sys.exit('게임이 꺼지지 않음. 설정은 아직 되돌리지 않았음')
    if os.path.exists(DLL):
        os.remove(DLL)
    if os.path.exists(CONF_BACKUP):
        shutil.copy(CONF_BACKUP, CONF)
        os.remove(CONF_BACKUP)


def shot(name):
    from PIL import Image
    u, g = ctypes.WinDLL('user32'), ctypes.WinDLL('gdi32')
    u.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
    vp = ctypes.c_void_p
    for f in (u.GetDC, g.CreateCompatibleDC, g.CreateCompatibleBitmap, g.SelectObject):
        f.restype = vp
    g.CreateCompatibleDC.argtypes = g.DeleteDC.argtypes = g.DeleteObject.argtypes = [vp]
    g.CreateCompatibleBitmap.argtypes = [vp, ctypes.c_int, ctypes.c_int]
    g.SelectObject.argtypes = [vp, vp]
    u.PrintWindow.argtypes, u.ReleaseDC.argtypes = [w.HWND, vp, w.UINT], [w.HWND, vp]
    g.GetDIBits.argtypes = [vp, vp, w.UINT, w.UINT, vp, vp, w.UINT]
    pid, found = int(read_pid()), []

    @ctypes.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)
    def each(h, _):
        owner, cls = w.DWORD(), ctypes.create_unicode_buffer(64)
        u.GetWindowThreadProcessId(h, ctypes.byref(owner))
        u.GetClassNameW(h, cls, 64)
        if owner.value == pid and cls.value == 'UnityWndClass':
            found.append(h)
        return True
    u.EnumWindows(each, 0)
    if not found:
        sys.exit('게임 창이 없음')
    h, r = found[0], w.RECT()
    u.GetClientRect(h, ctypes.byref(r))
    dc = u.GetDC(h)
    mem = g.CreateCompatibleDC(dc)
    bmp = g.CreateCompatibleBitmap(dc, r.right, r.bottom)
    g.SelectObject(mem, bmp)
    u.PrintWindow(h, mem, 3)
    head = ctypes.create_string_buffer((40).to_bytes(4, 'little') + r.right.to_bytes(4, 'little')
                                       + (-r.bottom).to_bytes(4, 'little', signed=True) + b'\1\0\x20\0' + bytes(24), 40)
    buf = ctypes.create_string_buffer(r.right * r.bottom * 4)
    g.GetDIBits(mem, bmp, 0, r.bottom, buf, head, 0)
    g.DeleteDC(mem), g.DeleteObject(bmp), u.ReleaseDC(h, dc)
    path = os.path.join(RUN, name + '.png')
    Image.frombuffer('RGB', (r.right, r.bottom), buf, 'raw', 'BGRX', 0, 1).save(path)
    return path


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    act, rest = (sys.argv[1] if len(sys.argv) > 1 else ''), sys.argv[2:]
    acts = {'boot': boot, 'play': lambda: play(int(rest[0])), 'cmd': lambda: cmd(' '.join(rest)),
            'shot': lambda: shot(rest[0]), 'conf': lambda: conf(rest), 'end': end}
    if act not in acts:
        sys.exit(__doc__)
    t, result = time.time(), acts[act]()
    print(act, *rest, '->', '완료' if result is None else result, f'({time.time() - t:.0f}초)')
    if result is False:
        sys.exit(1)
