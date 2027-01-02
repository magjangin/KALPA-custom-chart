using KalpaCustomChartMod.Loaders;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    public class BmsControlFlowTests
    {
        [Fact]
        public void Apply_WithoutControlFlow_ReturnsSameReference()
        {
            string plain = "#BPM 120\n#00011:0100\n#00112:0101\n";
            string result = BmsControlFlow.Apply(plain, out var report);

            Assert.Same(plain, result);
            Assert.False(report.HasControlFlow);
            Assert.Null(report.Describe());
        }

        [Fact]
        public void SetRandom_SelectsConfiguredBranchAndElseIfElse()
        {
            string bms =
                "#SETRANDOM 2\n" +
                "#IF 1\n" +
                "#00011:01\n" +
                "#ELSEIF 2\n" +
                "#00012:01\n" +
                "#ELSE\n" +
                "#00013:01\n" +
                "#ENDIF\n" +
                "#ENDRANDOM\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.Contains("#00012:01", result);
            Assert.DoesNotContain("#00011:01", result);
            Assert.DoesNotContain("#00013:01", result);
            Assert.Equal(1, report.RandomBlocks);
            Assert.Equal(0, report.UnpinnedBlocks);
            Assert.Equal(0, report.Mismatches);
            Assert.Equal(2, report.SkippedLines);
        }

        [Fact]
        public void Random_WithoutSetRandom_UsesDefaultBranchOne()
        {
            string bms =
                "#RANDOM 3\n" +
                "#IF 1\n" +
                "#00011:01\n" +
                "#ELSE\n" +
                "#00012:01\n" +
                "#ENDIF\n" +
                "#ENDRANDOM\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.Contains("#00011:01", result);
            Assert.DoesNotContain("#00012:01", result);
            Assert.Equal(1, report.UnpinnedBlocks);
            Assert.NotNull(report.Describe());
        }

        [Fact]
        public void Switch_SupportsFallThroughAndSkip()
        {
            string bms =
                "#SETSWITCH 1\n" +
                "#CASE 1\n" +
                "#00011:01\n" +
                "#CASE 2\n" +
                "#00012:01\n" +
                "#SKIP\n" +
                "#00013:01\n" +
                "#DEF\n" +
                "#00014:01\n" +
                "#ENDSW\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.Contains("#00011:01", result);
            Assert.Contains("#00012:01", result);
            Assert.DoesNotContain("#00013:01", result);
            Assert.DoesNotContain("#00014:01", result);
            Assert.Equal(1, report.SwitchBlocks);
            Assert.Equal(0, report.UnpinnedBlocks);
            Assert.Equal(0, report.Mismatches);
        }

        [Fact]
        public void Switch_WithoutMatchingCase_SelectsDef()
        {
            string bms =
                "#SETSWITCH 9\n" +
                "#CASE 1\n" +
                "#00011:01\n" +
                "#SKIP\n" +
                "#DEF\n" +
                "#00014:01\n" +
                "#ENDSWITCH\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.DoesNotContain("#00011:01", result);
            Assert.Contains("#00014:01", result);
            Assert.Equal(0, report.Mismatches);
        }

        [Fact]
        public void NestedBranches_IgnoreInnerRandomInDroppedBranch()
        {
            string bms =
                "#SETRANDOM 2\n" +
                "#IF 1\n" +
                "#RANDOM 2\n" +
                "#IF 1\n" +
                "#00011:01\n" +
                "#ENDIF\n" +
                "#ENDRANDOM\n" +
                "#ENDIF\n" +
                "#IF 2\n" +
                "#00012:01\n" +
                "#ENDIF\n" +
                "#ENDRANDOM\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.DoesNotContain("#00011:01", result);
            Assert.Contains("#00012:01", result);
            Assert.Equal(1, report.RandomBlocks);
            Assert.Equal(0, report.Mismatches);
        }

        [Fact]
        public void UnclosedAndOrphanIf_ReportMismatchesAndKeepOrphanContent()
        {
            string bms =
                "#IF 1\n" +
                "#00011:01\n";

            string result = BmsControlFlow.Apply(bms, out var report);

            Assert.Contains("#00011:01", result);
            Assert.Equal(1, report.UnclosedBlocks);
            Assert.Equal(2, report.Mismatches);
            Assert.Contains("짝이 2곳", report.Describe());
        }
    }
}
