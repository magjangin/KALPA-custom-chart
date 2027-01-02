using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// 곡 폴더의 글 파일(BMS·info.txt·JSON)을 읽는다. 다른 프로그램이 열어 둔 파일도 읽고, UTF-8이 아니면
    /// Shift-JIS / CP949 / GBK / Big5 가운데 그 언어다운 쪽으로 푼다(판별 규칙은 PLATiNA LAB 모드의 EncodingHelper와 같다).
    /// </summary>
    internal static class SongTextReader
    {
        /// <summary>확장자만 .bms인 큰 파일(이름을 잘못 붙인 음원·영상)을 통째로 글로 풀지 않게 하는 상한.</summary>
        internal const long MaxTextBytes = 32L * 1024 * 1024;

        internal const int Latin1CodePage = 1252;
        private const long Invalid = long.MinValue / 2;

        private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        // 순서가 뜻이다: UTF-16 LE의 표식(FF FE)은 UTF-32 LE 표식의 앞부분이라 UTF-32를 먼저 본다.
        private static readonly (byte[] Mark, Encoding Encoding)[] ByteOrderMarks =
        {
            (new byte[] { 0xFF, 0xFE, 0x00, 0x00 }, Encoding.UTF32),
            (new byte[] { 0x00, 0x00, 0xFE, 0xFF }, new UTF32Encoding(bigEndian: true, byteOrderMark: true)),
            (new byte[] { 0xEF, 0xBB, 0xBF }, Encoding.UTF8),
            (new byte[] { 0xFF, 0xFE }, Encoding.Unicode),
            (new byte[] { 0xFE, 0xFF }, Encoding.BigEndianUnicode),
        };

        private static readonly (int CodePage, Func<byte[], long> Score)[] Scorers =
        {
            (949, ScoreCp949),
            (932, ScoreShiftJis),
            (936, ScoreGbk),
            (950, ScoreBig5),
        };

        static SongTextReader()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public static string ReadAllText(string path)
        {
            byte[] bytes;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (fs.Length > MaxTextBytes)
                    throw new InvalidDataException($"채보나 정보 파일이라기엔 너무 큽니다({fs.Length / (1024 * 1024)}MB): {Path.GetFileName(path)}");
                using var buffer = new MemoryStream((int)fs.Length);
                fs.CopyTo(buffer);
                bytes = buffer.ToArray();
            }
            return Decode(bytes);
        }

        /// <summary>바이트를 글로 푼다. 맥에서 만든 파일의 풀어 쓴 자모(NFD)도 합친다.</summary>
        internal static string Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";

            foreach (var (mark, encoding) in ByteOrderMarks)
            {
                if (bytes.AsSpan().StartsWith(mark))
                    return TextNormalizer.Compose(encoding.GetString(bytes, mark.Length, bytes.Length - mark.Length));
            }

            string text;
            try { text = StrictUtf8.GetString(bytes); }
            catch (DecoderFallbackException) { text = Encoding.GetEncoding(DetectCodePage(bytes)).GetString(bytes); }
            return TextNormalizer.Compose(text);
        }

        /// <summary>
        /// 2바이트 영역이 서로 겹쳐(예: EUC-KR 한글 B0A1~C8FE = GB2312 한자) 풀리는지만으로는 가릴 수 없어 점수로 견준다.
        /// 동점이면 949 → 932 → 936 → 950. 네 후보가 모두 불가능하면 1252.
        /// </summary>
        internal static int DetectCodePage(byte[] bytes)
        {
            int best = 949;
            long bestScore = long.MinValue;
            foreach (var (codePage, score) in Scorers)
            {
                long value = score(bytes);
                if (value > bestScore) { bestScore = value; best = codePage; }
            }
            return bestScore <= Invalid ? Latin1CodePage : best;
        }

        private static long ScoreShiftJis(byte[] b)
        {
            long score = 0;
            for (int i = 0; i < b.Length; i++)
            {
                int c = b[i];
                if (c < 0x80) continue;
                if (c >= 0xA1 && c <= 0xDF) { score -= 1; continue; } // 반각 가타카나
                bool lead = (c >= 0x81 && c <= 0x9F) || (c >= 0xE0 && c <= 0xFC);
                if (!lead || i + 1 >= b.Length) return Invalid;
                int t = b[++i];
                if (t < 0x40 || t == 0x7F || t > 0xFC) return Invalid;
                if ((c == 0x82 && t >= 0x9F && t <= 0xF1) || (c == 0x83 && t >= 0x40 && t <= 0x96)) score += 3; // 히라가나·가타카나
                else if ((c >= 0x88 && c <= 0x9F) || (c >= 0xE0 && c <= 0xEA)) score += 1; // 한자
            }
            return score;
        }

        private static long ScoreCp949(byte[] b)
        {
            long score = 0;
            for (int i = 0; i < b.Length; i++)
            {
                int c = b[i];
                if (c < 0x80) continue;
                if (c < 0x81 || c > 0xFE || i + 1 >= b.Length) return Invalid;
                int t = b[++i];
                bool eucTrail = t >= 0xA1 && t <= 0xFE;
                if (c >= 0xB0 && c <= 0xC8 && eucTrail) score += 3; // KS X 1001 한글
                else if (c >= 0xCA && c <= 0xFD && eucTrail) score -= 2; // 한자
                else if (c >= 0xA1 && c <= 0xAF && eucTrail) { } // 기호
                else if (c <= 0xC6 && ((t >= 0x41 && t <= 0x5A) || (t >= 0x61 && t <= 0x7A) || (t >= 0x81 && t <= 0xFE))) score -= 1; // 확장 한글
                else if (eucTrail) score -= 1;
                else return Invalid;
            }
            return score;
        }

        private static long ScoreGbk(byte[] b)
        {
            long score = 0;
            for (int i = 0; i < b.Length; i++)
            {
                int c = b[i];
                if (c < 0x80) continue;
                if (c < 0x81 || c > 0xFE || i + 1 >= b.Length) return Invalid;
                int t = b[++i];
                if (t < 0x40 || t == 0x7F || t > 0xFE) return Invalid;
                bool eucTrail = t >= 0xA1;
                if (c >= 0xB0 && c <= 0xF7 && eucTrail) score += 2; // GB2312 한자
                else if (c >= 0xA1 && c <= 0xA9 && eucTrail) { } // 기호
                else score -= 1;
            }
            return score;
        }

        private static long ScoreBig5(byte[] b)
        {
            long score = 0;
            for (int i = 0; i < b.Length; i++)
            {
                int c = b[i];
                if (c < 0x80) continue;
                if (c < 0xA1 || c > 0xF9 || i + 1 >= b.Length) return Invalid;
                int t = b[++i];
                if (!((t >= 0x40 && t <= 0x7E) || (t >= 0xA1 && t <= 0xFE))) return Invalid;
                if (c >= 0xA4 && c <= 0xC6) score += 2; // 상용 한자
                else if (c >= 0xC9) score += 1;
            }
            return score;
        }
    }
}
