"""시험 곡을 만들어 게임 안에서 자동으로 치고, 게임이 쓴 노트 시각을 따로 계산한 값과 비교한다.

  python charttest.py      KalpaSelfTest.dll 을 빌드한 뒤 쓴다. 약 1분 반, 소리 없음, 다른 창을 써도 된다

시험 곡에는 변박(02)·변속(03·08)·정지(09)·갈래(#RANDOM)·이름으로 적은 롱노트와 한국어(949) 제목이 섞여 있다.
모드의 채보 해석 코드를 쓰지 않는 독립 계산이라, 같은 실수를 양쪽에서 하지 않는다.
시험 곡·점검 DLL·설정은 끝나면(실패해도) 원래대로 되돌린다.
"""
import csv, os, random, re, shutil, sys, time, wave
import drive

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
    """화면에 나온 노트를 (시각, 레인)으로 모아 견준다. 마디선도 같은 창구로 나오므로 상태 이름이 아니라 시각으로 짝을 짓는다."""
    with open(path, encoding='utf-8') as f:
        shown = {(int(x['noteMs']), int(x['lane'])) for x in csv.DictReader(f)}
    errors, missing, rest = [], [], set(shown)
    for ms, lane in want:
        near = min((s for s in rest if s[1] == lane), key=lambda s: abs(s[0] - ms), default=None)
        if near is None or abs(near[0] - ms) > 20:
            missing.append((ms, lane))
            continue
        rest.discard(near)
        errors.append(abs(near[0] - ms))
    return max(errors, default=999), missing, sorted(rest)


def main():
    folder = os.path.join(drive.GAME, 'hwa', NAME)
    if os.path.exists(folder) or drive.alive():
        sys.exit('시험 곡 폴더가 이미 있거나 게임이 켜져 있음')
    want, length = make_song(folder)
    try:
        drive.conf(['AutoPlay=1', 'BlockSave=1'])
        if not drive.boot():
            sys.exit('FAIL 곡 목록까지 가지 못함')
        titles = re.findall(r"\[CustomTrackRegistry\]   '(.*?)' - ", drive.log())
        if TITLE not in titles:
            sys.exit(f'FAIL 시험 곡이 목록에 없음: {titles}')
        drive.cmd('rec charttest')
        if not drive.play(titles.index(TITLE)):
            sys.exit('FAIL 곡이 시작되지 않음')
        drive.until(lambda: 'playing=True' not in drive.cmd('state'), length + 15, 1)
        print(drive.cmd('stop'))
        worst, missing, extra = compare(os.path.join(drive.RUN, 'charttest.csv'), want)
        errors = len(re.findall(r'(?m)^.*(?:\[ERROR\]|Exception).*$', drive.log()))
        ok = worst <= MAX_ERROR_MS and not missing and not extra and not errors
        print(f'{"PASS" if ok else "FAIL"} 노트 {len(want)}개, 시각 오차 최대 {worst}ms, 안 나온 노트 {len(missing)}개, 계산에 없는 것 {len(extra)}개, 로그 오류 {errors}줄')
        if missing or extra:
            print('안 나옴', missing[:8], '남음', extra[:8])
        return ok
    finally:
        drive.end()
        shutil.rmtree(folder)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(0 if main() else 1)
