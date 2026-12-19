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
    }
}
