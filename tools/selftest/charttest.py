"""시험 곡을 만들어 게임 안에서 자동으로 치고, 게임이 판정한 노트 시각을 따로 계산한 값과 비교한다.

  python charttest.py [--dll "<시험할 모드 DLL>"]      약 1분 반, 소리 없음, 다른 창을 써도 된다

화면을 넘기고 연주하는 일은 모드 안의 무인 점검(설정 SmokeTest=1, mod/Features/SmokeTest.cs)이 한다. v1.7.0 이하의 DLL 에는 이 기능이 없다.
시험 곡에는 변박(02)·변속(03·08)·정지(09)·갈래(#RANDOM)·이름으로 적은 롱노트와 한국어(949) 제목이 섞여 있다.
모드의 채보 해석 코드를 쓰지 않는 독립 계산이라, 같은 실수를 양쪽에서 하지 않는다.
시험 곡·설정은 끝나면(실패해도) 원래대로 되돌린다. --dll 로 넣은 모드 DLL 만 남는다.
"""
import argparse, os, pathlib, random, re, shutil, subprocess, sys, time, wave

GAME = pathlib.Path(os.environ.get('KALPA_GAME_DIR', r'H:\steam\steamapps\common\KALPA CosmicSymphony'))
EXE = 'KALPA CosmicSymphony.exe'
MOD_DLL = 'KalpaCustomChartMod.dll'
CONFIG = ['SaveCustomKey/config.txt', 'SaveCustomKey/config.txt.bak']
NAME = '000 charttest'
TITLE = '정지와 갈래 시험'
MAX_ERROR_MS = 1  # 게임은 정수 밀리초로 들고 있다
CHANNELS = ['16', '11', '12', '13']  # 4키, 왼쪽부터. 곡 목록이 4키 탭일 때만 5키 곡이 빠지므로 실제 곡과 같은 4키로 만든다


def make_song(folder):
    """채보를 쓰면서 노트 시각을 같은 순서로 더해 간다."""
    r = random.Random(7)
    bpms, stops = {1: 97.5, 2: 133.33, 3: 210.0}, {1: 24, 2: 48, 3: 96}
    bpm, t, notes = 150.0, 0.0, []
    lines = ['#PLAYER 1', f'#TITLE {TITLE}', '#ARTIST test', '#BPM 150', '#PLAYLEVEL 1', '#WAV01 touch.wav',
             '#WAV02 hold 시작.wav', '#WAV03 hold 끝.wav', '#WAV10 music.wav', '#00001:10']
    lines += [f'#BPM0{i} {v}' for i, v in bpms.items()] + [f'#STOP0{i} {v}' for i, v in stops.items()]
    held = {}  # 레인 -> 시작 시각
    for m in range(1, 18):
        scale = {4: 0.75, 8: 1.25, 12: 0.5}.get(m, 1.0)
        if scale != 1.0:
            lines.append(f'#{m:03}02:{scale}')
        grid = r.choice([4, 6, 8, 12])
        row = {c: ['00'] * grid for c in ('03', '08', '09', *CHANNELS)}
        t = t if m > 1 else 240 / bpm  # 0번 마디는 비워 둔다
        for k in range(grid):
            if r.randrange(grid * 2) == 0:
                bpm = r.randrange(100, 220)
                row['03'][k] = f'{bpm:02X}'
            elif r.randrange(grid * 2) == 0:
                i = r.randrange(1, 4)
                row['08'][k], bpm = f'0{i}', bpms[i]
            for lane, c in enumerate(CHANNELS):
                if lane in held:
                    if t - held[lane] > 0.4:
                        row[c][k] = '03'
                        notes.append((held.pop(lane), lane))
                elif m < 16 and r.randrange(7) == 0:
                    hold = r.randrange(4) == 0
                    row[c][k] = '02' if hold else '01'
                    if hold:
                        held[lane] = t
                    else:
                        notes.append((t, lane))
            if r.randrange(grid * 2) == 0:
                i = r.randrange(1, 4)
                row['09'][k] = f'0{i}'
                t += stops[i] / 192 * 240 / bpm
            t += scale / grid * 240 / bpm
        lines += [f'#{m:03}{c}:' + ''.join(v) for c, v in row.items() if any(x != '00' for x in v)]
    assert not held
    # 갈래: 모드는 늘 1번만 읽어야 한다. 2번까지 읽으면 아래 노트 여섯 개가 더 나온다.
    lines += ['#RANDOM 2', '#IF 1', '#01816:01', '#ENDIF', '#IF 2', '#01812:010101', '#01813:010101', '#ENDIF', '#ENDRANDOM']
    notes.append((t, 0))
    os.makedirs(folder)
    with open(os.path.join(folder, 'hwa.bms'), 'w', encoding='cp949', newline='\r\n') as f:
        f.write('\n'.join(lines) + '\n')
    with wave.open(os.path.join(folder, 'music.wav'), 'wb') as w:
        w.setparams((2, 2, 44100, 0, 'NONE', ''))
        w.writeframes(bytes(4 * 44100 * (int(t) + 5)))
    return sorted((round(s * 1000), lane) for s, lane in notes), t


def compare(path, want):
    """판정된 노트를 (시각, 레인)으로 모아 견준다."""
    rows = [tuple(map(int, line.split())) for line in path.read_text(encoding='utf-8').splitlines() if line.strip()]
    errors, missing, rest = [], [], {(ms, lane) for lane, ms, _ in rows}
    for ms, lane in want:
        near = min((s for s in rest if s[1] == lane), key=lambda s: abs(s[0] - ms), default=None)
        if near is None or abs(near[0] - ms) > 20:
            missing.append((ms, lane))
            continue
        rest.discard(near)
        errors.append(abs(near[0] - ms))
    return max(errors, default=999), missing, sorted(rest), sum(grade != 0 for _, _, grade in rows)


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument('--dll', help='점검 전에 Mods 에 넣을 모드 DLL')
    a.add_argument('--timeout', type=int, default=240)
    a = a.parse_args()
    if EXE.lower() in subprocess.run(['tasklist'], capture_output=True, text=True, errors='replace').stdout.lower():
        sys.exit('게임이 이미 실행 중입니다. 끄고 다시 실행하세요.')
    folder, notes, log = GAME / 'hwa' / NAME, GAME / 'UserData' / 'playtest-notes.txt', GAME / 'MelonLoader' / 'Latest.log'
    if folder.exists():
        sys.exit(f'{folder} 가 이미 있습니다. 지난 점검이 남긴 것이면 지우고 다시 실행하세요.')
    saved = {f: f.read_bytes() if f.exists() else None for f in (GAME / x for x in CONFIG)}
    config = GAME / CONFIG[0]
    if saved[config] is None:
        sys.exit(f'{config} 가 없습니다. 모드를 넣고 게임을 한 번 켜 주세요.')
    game, seen = None, ''
    try:
        want, _ = make_song(folder)
        text = re.sub(r'(?mi)^[ \t]*SmokeTest[ \t]*=.*\n?', '', saved[config].decode('utf-8-sig')).rstrip()
        config.write_bytes((text + '\r\nSmokeTest=1\r\n').encode('utf-8'))  # 옛 판의 설정 파일에는 이 줄이 없다
        if a.dll:
            shutil.copy2(a.dll, GAME / 'Mods' / MOD_DLL)
        notes.unlink(missing_ok=True)
        log.unlink(missing_ok=True)
        env = dict(os.environ, SteamAppId='2717010', SteamGameId='2717010')
        game = subprocess.Popen([str(GAME / EXE)], cwd=GAME, env=env, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x208)
        end = time.time() + a.timeout
        while time.time() < end and game.poll() is None and not re.search(r'\[SmokeTest\] (PASS|FAIL)', seen):
            time.sleep(1)
            seen = log.read_text(encoding='utf-8', errors='replace') if log.exists() else ''
        result = compare(notes, want) if notes.exists() else None
    finally:
        if game and game.poll() is None:
            game.kill()
            game.wait(20)
        for f, b in saved.items():
            f.unlink(missing_ok=True) if b is None else f.write_bytes(b)
        shutil.rmtree(folder, ignore_errors=True)
        notes.unlink(missing_ok=True)
    for line in re.findall(r'.*\[SmokeTest\].*', seen):
        print(line)
    if result is None:
        print('\n'.join(seen.splitlines()[-8:]))
        sys.exit('FAIL 결과 화면까지 가지 못했습니다(위는 로그 끝부분).')
    worst, missing, extra, not_best = result
    faults = re.findall(r'(?m)^.*(?:\[ERROR\]|Exception).*$', seen)
    errors = len(faults)
    titled = f"'{TITLE}'" in seen
    ok = worst <= MAX_ERROR_MS and not missing and not extra and not not_best and not errors and titled
    print(f'{"PASS" if ok else "FAIL"} 노트 {len(want)}개, 시각 오차 최대 {worst}ms, 안 나온 노트 {len(missing)}개, 계산에 없는 것 {len(extra)}개, '
          f'최고 판정이 아닌 것 {not_best}개, 로그 오류 {errors}줄{"" if titled else ", 제목이 깨짐"}')
    for line in faults[:6]:
        print('  ', line[:200])
    if missing or extra:
        print('안 나옴', missing[:8], '남음', extra[:8])
    return ok


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(0 if main() else 1)
