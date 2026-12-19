using KalpaCustomChartMod.Features;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    public class NoteCoverMathTests
    {
        private const float Lane = 1000f;

        private static float Alpha(float head, float sudden = 0f, float hidden = 0f, bool fadeIn = false, bool fadeOut = false) =>
            NoteCoverMath.ComputeAlpha(head, Lane, sudden, hidden, 0f, fadeIn, 100f, 20f, fadeOut, 20f, 20f);

        private static float Held(float head, float tail, float sudden = 0f, float hidden = 0f, bool fadeIn = false, bool fadeOut = false) =>
            NoteCoverMath.ComputeHeldAlpha(head, tail, Lane, sudden, hidden, 0f, fadeIn, 100f, 20f, fadeOut, 20f, 20f);

        [Fact]
        public void Distance_CombinesAbsoluteNotePositionWithPanelScroll()
        {
            // 60초 노트, 59.5초 시점, 1000px/s: 노트 위치는 늘 60000이고 패널이 -59500까지 내려와 있다.
            Assert.Equal(500f, NoteCoverMath.DistanceToJudgmentLine(60000f, -59500f), 3);
            Assert.Equal(0f, NoteCoverMath.DistanceToJudgmentLine(60000f, -60000f), 3);
        }

        [Fact]
        public void AbsoluteNotePositionAlone_IsAlwaysTreatedAsLaneTop()
        {
            // 예전 계산: 절대 위치를 그대로 쓰면 어디에 있든 100%라 히든은 안 걸리고 서든은 늘 걸린다.
            Assert.Equal(1f, Alpha(60000f, hidden: 30f), 3);
            Assert.Equal(0f, Alpha(60000f, sudden: 30f), 3);

            float nearLine = NoteCoverMath.DistanceToJudgmentLine(60000f, -59900f);
            Assert.Equal(0f, Alpha(nearLine, hidden: 30f), 3);
            Assert.Equal(1f, Alpha(nearLine, sudden: 30f), 3);
        }

        [Fact]
        public void HeldNote_StaysVisible_WhileTailIsStillAbove()
        {
            Assert.Equal(0f, Alpha(0f, hidden: 30f), 3);
            Assert.Equal(1f, Held(0f, 800f, hidden: 30f), 3);
            Assert.Equal(0f, Alpha(0f, fadeOut: true), 3);
            Assert.Equal(1f, Held(0f, 800f, fadeOut: true), 3);
        }

        [Fact]
        public void HeldNote_Disappears_WhenTailEntersTheCover()
        {
            Assert.Equal(0f, Held(0f, 200f, hidden: 30f), 3);
            Assert.Equal(0.5f, Held(0f, 100f, fadeOut: true), 3);
        }

        [Fact]
        public void HeldNote_IsNeverFainterThanTheSameNoteFalling()
        {
            // NoteEffects는 이 성질을 믿고, 이미 다 보이는 노트는 누름 상태를 읽지 않는다.
            for (float head = -50f; head <= 1000f; head += 50f)
                for (float length = 0f; length <= 1500f; length += 250f)
                    Assert.True(Held(head, head + length, 20f, 30f, true, true) >= Alpha(head, 20f, 30f, true, true), $"head={head}, length={length}");
        }

        [Fact]
        public void HeldNote_SuddenAndFadeIn_FollowHeadNotTail()
        {
            // 꼬리가 아직 화면 위(서든에 가려지는 구간)에 있어도 누르는 노트는 보인다.
            Assert.Equal(1f, Held(0f, 5000f, sudden: 30f), 3);
            Assert.Equal(1f, Held(0f, 5000f, fadeIn: true), 3);
        }

        // 60초 노트, 1000px/s: 노트의 절대 위치는 60000이고 패널이 -1000px/s로 내려온다.
        private static float DrawnDistance(float seconds, float factor) =>
            NoteCoverMath.ApplySpeed(NoteCoverMath.DistanceToJudgmentLine(60000f, -seconds * 1000f), factor);

        [Theory]
        [InlineData(0.6f)]
        [InlineData(1f)]
        [InlineData(1.8f)]
        public void SpeedChaos_EveryFactorReachesTheLineAtTheNoteTime(float factor)
        {
            Assert.Equal(500f * factor, DrawnDistance(59.5f, factor), 2);
            Assert.Equal(0f, DrawnDistance(60f, factor), 2);
            // 판정선을 지나간 노트는 원래 속도로 빠져나간다.
            Assert.Equal(-200f, DrawnDistance(60.2f, factor), 2);
        }

        [Fact]
        public void SpeedChaos_ScalingTheAbsolutePosition_MissesTheLine()
        {
            // 예전 계산: 절대 위치에 배율을 곱하면 노트 시각에 판정선에서 24000px 벗어나 있다.
            Assert.Equal(-24000f, NoteCoverMath.DistanceToJudgmentLine(60000f * 0.6f, -60000f), 2);
        }

        [Theory]
        [InlineData(0.6f)]
        [InlineData(1.8f)]
        public void SpeedChaos_LongNoteTailAlsoArrivesOnTime(float factor)
        {
            // 내려오는 동안: 머리 500, 꼬리 1500
            Assert.Equal(1000f * factor, NoteCoverMath.ScaledLength(500f, 1000f, factor), 2);
            // 누르는 동안: 머리는 판정선, 남은 길이 300 → 꼬리까지 300 × 배율, 다 누르면 0
            Assert.Equal(300f * factor, NoteCoverMath.ScaledLength(0f, 300f, factor), 2);
            Assert.Equal(0f, NoteCoverMath.ScaledLength(0f, 0f, factor), 2);
            // 놓쳐서 머리가 100 지나간 노트: 꼬리는 판정선 위 200 × 배율
            Assert.Equal(200f * factor + 100f, NoteCoverMath.ScaledLength(-100f, 300f, factor), 2);
        }

        [Fact]
        public void SpeedChaos_FactorOne_LeavesLengthUntouched()
        {
            Assert.Equal(333.333f, NoteCoverMath.ScaledLength(12345.678f, 333.333f, 1f));
        }

        [Fact]
        public void SpeedChaos_SlowedNotesAreShownBeforeTheyEnterTheLane()
        {
            // 원래는 판정선까지 1000ms(= 레인 높이 1000px) 남았을 때 나온다.
            int widened = NoteCoverMath.WidenSpawnOffset(-1000, 0.6f);
            foreach (float factor in new[] { 0.6f, 0.9f, 1.8f })
                Assert.True(NoteCoverMath.ApplySpeed(-widened, factor) >= Lane - 1f, $"factor={factor}");
            // 넓히지 않으면 0.6배 노트는 레인 60% 높이에서 갑자기 나타난다.
            Assert.Equal(600f, NoteCoverMath.ApplySpeed(1000f, 0.6f), 2);

            Assert.Equal(-1000, NoteCoverMath.WidenSpawnOffset(-1000, 1f));
            Assert.Equal(-1000, NoteCoverMath.WidenSpawnOffset(-1000, 1.5f));
        }

        [Fact]
        public void Sway_MovesWithTime_AndStopsAtTheLine()
        {
            float Sway(float songSec, float timeToHit) => NoteCoverMath.ComputeSwayOffset(songSec, timeToHit, 0, 20f, 1f, true, 0.4f);

            Assert.Equal(20f, Sway(0.25f, 1f), 2);
            Assert.Equal(-20f, Sway(0.75f, 1f), 2);
            Assert.Equal(10f, Sway(0.25f, 0.2f), 2);
            Assert.Equal(0f, Sway(0.25f, 0f), 3);
            Assert.Equal(0f, Sway(0.25f, -0.5f), 3);
        }
    }
}
