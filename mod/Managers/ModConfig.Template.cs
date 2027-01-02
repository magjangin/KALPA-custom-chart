namespace KalpaCustomChartMod.Managers
{
    public static partial class ModConfig
    {
        /// <summary>새 항목을 더하거나 설명을 바꾸면 올린다. 옛 파일은 값만 옮겨 다시 쓴다.</summary>
        public const int TemplateVersion = 7;

        public const string DefaultTemplate =
@"# KALPA Custom Chart Mod 설정 파일 (SaveCustomKey/config.txt)
# Sixtar Gate: STARTRAIL / PIU RISE / DEFLATE 통합 규격과 호환됩니다.
# 저장하면 게임을 다시 켜지 않아도 다음 곡 진입 시 자동으로 반영됩니다.
# 켜기/끄기(불리언) 값:
#   참(켜짐): 1, true, t, on, yes, y, enable, enabled, 켜짐, 켜기, 사용, 활성화, 참, 트루
#   거짓(꺼짐): 0, false, f, off, no, n, disable, disabled, 꺼짐, 끄기, 미사용, 비활성화, 거짓, 폴스
# # 또는 // 로 시작하는 줄은 주석입니다. 값 뒤에 한 칸 띄우고 # 또는 // 메모를 붙일 수도 있습니다.

# 설정 파일 형식 버전 (모드가 자동 관리합니다. 임의로 바꾸지 마세요)
ConfigVersion=7

# ===== [플레이] =====

# 오토 플레이 - 일반 플레이에서만 적용, 고스트·멀티 플레이에서는 무시 (1 = 켜짐, 0 = 꺼짐)
AutoPlay=0

# 올 퍼펙트 판정 조작 - 모든 히트 판정을 최고 판정(PERFECT)으로 처리, 일반 플레이에서만 적용 (1 = 켜짐, 0 = 꺼짐)
AllPerfect=0

# 기록 저장 및 서버 업로드 차단 (1 = 차단, 0 = 허용)
# 참고: 커스텀 곡이거나 AutoPlay / AllPerfect가 켜져 있으면 항상 차단됩니다.
BlockSave=1

# 커스텀 곡 오디오·채보 싱크 오프셋 (ms, 정수). 예: -25 또는 30
AudioOffsetMs=0

# ===== [판정바] =====

# 실시간 판정바 표시 (1 = 켜짐, 0 = 꺼짐)
EnableJudgmentBar=1

# 판정바 방향 (1 = 세로, 0 = 가로)
JudgmentBarVertical=1

# 판정바 모양 (0 = 사각 바, 1 = 알약 캡슐, 2 = 삼각/다이아몬드)
JudgmentBarShape=0

# 판정바 안쪽 범위 박스 모양 (-1 = 판정바 모양 따라감, 0 = 사각, 1 = 알약, 2 = 삼각)
JudgmentBarRangeShape=-1

# 판정바 위치 (Left = 화면 왼쪽, Right = 화면 오른쪽, Center = 기본 위치)
# 기본 위치는 세로 판정바는 왼쪽, 가로 판정바는 화면 정중앙입니다.
JudgmentBarSide=Center

# ===== [키뷰어] =====

# 실시간 키뷰어 표시 (1 = 켜짐, 0 = 꺼짐)
EnableKeyViewer=1

# 키를 눌렀을 때 색 (일반 레인 키)
# 형식: #RRGGBB, #RRGGBBAA, R,G,B,A, 색 이름 (시안, 마젠타, 노랑, 빨강, 파랑, 초록, 흰색, 검정, 주황, 보라, 분홍, 하늘, 민트)
KeyViewerPressedColor=#26BFD9D9

# 누르지 않았을 때 색
KeyViewerNormalColor=#141414A6

# 5K 가운데 키(3번 레인)를 눌렀을 때 색
KeyViewerGatePressedColor=#FF4081E6

# ===== [노트 흔들림] =====
# [챌린지] 노트가 좌우로 흔들리며 내려옵니다. 판정에는 영향이 없습니다.

# 노트 흔들림 (1 = 켜짐, 0 = 꺼짐)
NoteSway=0

# 흔들림 폭 (픽셀, 기본값 20)
NoteSwayAmplitude=20

# 흔들림 속도 (Hz, 초당 왕복 횟수, 기본값 0.8)
NoteSwaySpeed=0.8

# 판정선 근처에서 흔들림 감쇠 (1 = 켜짐, 0 = 꺼짐)
NoteSwayDamping=1

# 감쇠 시작 시간 (초, 판정선 도달 전 몇 초부터 서서히 원래 위치로 정렬, 기본값 0.4)
NoteSwayDampingTime=0.4

# ===== [노트 속도 카오스] =====
# [챌린지] 노트마다 낙하 속도가 제각각이라 서로 추월합니다. 판정에는 영향이 없습니다.

# 속도 카오스 (1 = 켜짐, 0 = 꺼짐)
NoteSpeedChaos=0

# 속도 배율 최솟값 (1 = 원래 속도)
NoteSpeedChaosMin=0.6

# 속도 배율 최댓값
NoteSpeedChaosMax=1.8

# 1 = 레인마다 속도가 다름(같은 레인 안에서는 순서 유지), 0 = 노트마다 다름(완전 카오스)
NoteSpeedChaosPerLane=1

# ===== [서든 / 히든] =====
# [챌린지] 레인 위쪽(서든) 또는 판정선 쪽(히든)을 가립니다. 판정선 = 0%, 노트가 나오는 끝 = 100% 기준.
# Sudden / Hidden은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 게임 실행 후 값을 올리면 다음 곡부터 적용됩니다.

# 서든: 위쪽을 가릴 비율 (%, 0 = 끔, 최대 90)
Sudden=0

# 히든: 판정선 쪽을 가릴 비율 (%, 0 = 끔, 최대 90)
Hidden=0

# 가린 경계를 살짝 흐리는 폭 (픽셀, 0 = 칼같이 자름)
LaneCoverSoftness=24

# ===== [페이드 인 / 페이드 아웃] =====
# [챌린지] 노트가 서서히 나타나거나(페이드 인) 서서히 사라집니다(페이드 아웃).
# 위치·길이는 판정선 = 0%, 노트가 나오는 끝 = 100% 기준입니다.
# FadeIn / FadeOut은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 위치와 길이는 유지됩니다.

# 페이드 인: 내려오는 노트가 서서히 나타남 (1 = 켜짐, 0 = 꺼짐)
FadeIn=0

# 나타나기 시작하는 위치 (%). 100 = 화면 끝에서부터, 60 = 레인 60% 높이에서부터
FadeInStart=100

# 이 길이(%)만큼 내려오는 동안 투명 → 불투명. 예: 시작 100, 길이 20 → 80% 높이부터 완전히 보임
FadeInLength=20

# 페이드 아웃: 판정선에 다가가는 노트가 서서히 사라짐 (1 = 켜짐, 0 = 꺼짐)
FadeOut=0

# 사라지기 시작하는 위치 (%). 예: 40 = 레인 40% 높이부터 흐려지기 시작
FadeOutStart=20

# 이 길이(%)만큼 내려오는 동안 불투명 → 투명. 예: 시작 20, 길이 20 → 판정선에서 완전히 사라짐
FadeOutLength=20

# ===== [시네마 / BGA (배경 영상)] =====

# 커스텀 곡 배경 영상(시네마/BGA) 재생 (1 = 켜짐, 0 = 꺼짐)
# hwa\<곡 폴더>\ 안에 .mp4 / .webm / .mov / .m4v 파일이 있으면 인게임 배경으로 자동 재생합니다.
# 우선순위: cinema / bga / video / mv / pv / bg / movie 이름 우선, 없으면 폴더 내 가장 큰 영상 파일
EnableCinema=1

# 배경 영상 불투명도 / 밝기 (0.0 ~ 1.0, 기본값 1.0)
CinemaOpacity=1.0

# 배경 영상 싱크 오프셋 (ms, 정수). 양수(+)면 영상이 앞서고, 음수(-)면 늦게 시작합니다.
CinemaOffsetMs=0

# 배경 영상 반복 재생 (1 = 영상이 곡보다 짧을 때 반복, 0 = 한 번만 재생)
CinemaLoop=0

# ===== [커스텀 노트 스킨] =====

# 게임 폴더 CustomNotes 폴더의 PNG로 노트 모양을 바꿈 (1 = 켜짐, 0 = 꺼짐)
# 지원 파일명: Note.png / Short.png / Long.png / Head.png / Hold.png / Body.png / Tail.png / Odd.png / Even.png
# (Sixtar Gate 호환용 Blue.png / Red.png / Gate.png / BlueHold.png / RedHold.png 등도 폴백으로 인식)
CustomNotes=1

# ===== [커스텀 곡 마라톤] =====

# 마라톤 (1 = 켜짐, 0 = 꺼짐). 커스텀 곡 하나를 시작하면 결과창에서 목록으로 나갈 때(Enter 등) 아직 안 친 다음 커스텀 곡이 바로 시작됩니다.
# 모든 커스텀 곡을 한 번씩 돌면 목록으로 돌아갑니다. 고른 곡이 1번, 나머지는 매번 무작위(같은 곡은 다시 안 나옴).
# 결과창에서 Esc = 마라톤 그만하고 목록으로
CustomMarathon=0

# 결과창에서 몇 초 뒤 자동으로 다음 곡으로 넘어갈지 (0 = 수동으로 결과창을 나갈 때만)
CustomMarathonAutoNext=0

# ===== [진단] =====

# 상세 디버그 로그를 MelonLoader 콘솔/로그에 출력 (1 = 켜짐, 0 = 꺼짐)
DebugLog=0

# 무인 점검 (1 = 켜짐, 0 = 꺼짐). 게임을 켤 때만 읽습니다.
# 켜면 소리 없이 커스텀 곡 하나를 스스로 자동 연주하고 로그에 [SmokeTest] PASS 또는 FAIL을 남깁니다. 기록은 저장되지 않습니다.
# 모드가 잘 도는지 볼 때만 켜고, 다 보았으면 0으로 되돌리세요.
SmokeTest=0
";
    }
}
