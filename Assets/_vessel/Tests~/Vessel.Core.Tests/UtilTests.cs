using System;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    public static class UtilTests
    {
        // ---------- Rng ----------

        [Test]
        public static void Rng_SameSeed_SameSequence()
        {
            var a = new Rng(12345);
            var b = new Rng(12345);
            for (int i = 0; i < 1000; i++) Check.Equal(a.NextUInt(), b.NextUInt(), "수열 " + i);
            Check.Equal(a.State, b.State, "상태");
        }

        [Test]
        public static void Rng_DifferentSeed_Differs()
        {
            var a = new Rng(1);
            var b = new Rng(2);
            int same = 0;
            for (int i = 0; i < 1000; i++) if (a.NextUInt() == b.NextUInt()) same++;
            Check.True(same < 5, "다른 시드에서 같은 수 " + same + "개");
        }

        [Test]
        public static void Rng_Range_Bounds()
        {
            var r = new Rng(7);
            bool sawMin = false, sawMax = false;
            for (int i = 0; i < 10000; i++)
            {
                int v = r.Range(-3, 4);
                Check.True(v >= -3 && v < 4, "정수 범위 " + v);
                if (v == -3) sawMin = true;
                if (v == 3) sawMax = true;
                float f = r.Range(2f, 5f);
                Check.True(f >= 2f && f < 5f, "실수 범위 " + f);
                float u = r.Float01();
                Check.True(u >= 0f && u < 1f, "0~1 " + u);
            }
            Check.True(sawMin && sawMax, "양 끝값이 나옴");
            Check.Equal(5, r.Range(5, 5), "빈 범위는 min");
            Check.Equal(5, r.Range(5, 2), "뒤집힌 범위는 min");
        }

        [Test]
        public static void Rng_PickWeighted_Distribution()
        {
            var r = new Rng(99);
            var w = new float[] { 1f, 2f, 3f, 4f, 0f };
            var hits = new int[5];
            const int N = 100000;
            for (int i = 0; i < N; i++) hits[r.PickWeighted(w, 5)]++;
            for (int i = 0; i < 4; i++)
                Check.Near(w[i] / 10.0, hits[i] / (double)N, 0.02, "칸 " + i + " 비율");
            Check.Equal(0, hits[4], "가중치 0은 안 나옴");
            Check.Equal(-1, r.PickWeighted(new float[] { 0f, 0f }, 2), "합 0이면 -1");
            Check.Equal(2, r.PickWeighted(new float[] { 0f, 0f, 1f, 5f }, 3), "count 밖은 안 봄");
        }

        [Test]
        public static void Rng_Fork_Independent()
        {
            var root = new Rng(555);
            var f1 = root.Fork(1);
            var f2 = root.Fork(2);
            root.NextUInt(); root.NextUInt();
            var f1b = root.Fork(1);
            for (int i = 0; i < 100; i++) Check.Equal(f1.NextUInt(), f1b.NextUInt(), "같은 stream은 부모 소비와 무관하게 같음 " + i);

            f1 = new Rng(555).Fork(1);
            // 두 흐름의 상관계수가 0 근처
            const int N = 10000;
            double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
            int same = 0;
            for (int i = 0; i < N; i++)
            {
                uint a = f1.NextUInt(), b = f2.NextUInt();
                if (a == b) same++;
                double x = a / 4294967296.0, y = b / 4294967296.0;
                sx += x; sy += y; sxx += x * x; syy += y * y; sxy += x * y;
            }
            double cov = sxy / N - (sx / N) * (sy / N);
            double corr = cov / Math.Sqrt((sxx / N - (sx / N) * (sx / N)) * (syy / N - (sy / N) * (sy / N)));
            Check.True(Math.Abs(corr) < 0.03, "상관계수 " + corr);
            Check.True(same < 3, "같은 수 " + same);
            Check.NotEqual(new Rng(555).Fork(1).NextUInt(), new Rng(556).Fork(1).NextUInt(), "다른 시드의 같은 stream");
        }

        // ---------- Vec2 / MathX ----------

        [Test]
        public static void Vec2_Basics()
        {
            var v = new Vec2(3f, 4f);
            Check.Near(5, v.Length, 1e-5, "길이");
            Check.Near(25, v.LengthSq, 1e-5, "길이 제곱");
            var n = v.Normalized;
            Check.Near(1, n.Length, 1e-5, "정규화 길이");
            Check.Near(0.6, n.X, 1e-5, "정규화 x");
            var z = Vec2.Zero.Normalized;
            Check.Equal(0f, z.X, "0벡터 정규화 x");
            Check.Equal(0f, z.Y, "0벡터 정규화 y");
            var r = new Vec2(1f, 0f).Rotate(90f);
            Check.Near(0, r.X, 1e-5, "회전 x");
            Check.Near(1, r.Y, 1e-5, "회전 y");
            var a = Vec2.FromAngle(180f);
            Check.Near(-1, a.X, 1e-5, "각도 180 x");
            Check.Near(0, Vec2.Dot(new Vec2(1, 0), new Vec2(0, 1)), 1e-6, "내적");
            Check.Near(5, Vec2.Distance(new Vec2(0, 0), new Vec2(3, 4)), 1e-5, "거리");
            var l = Vec2.Lerp(new Vec2(0, 0), new Vec2(10, 20), 0.5f);
            Check.Near(5, l.X, 1e-5, "보간 x");
            Check.Near(10, l.Y, 1e-5, "보간 y");
            Check.Near(2, new Vec2(10, 0).ClampLength(2f).Length, 1e-5, "길이 자르기");
        }

        [Test]
        public static void MathX_Basics()
        {
            Check.Equal(3, MathX.RoundToInt(2.5f), "2.5 → 3");
            Check.Equal(-2, MathX.RoundToInt(-2.5f), "-2.5 → -2 (위로)");
            Check.Equal(2, MathX.RoundToInt(2.49f), "2.49 → 2");
            Check.Equal(1f, MathX.Clamp01(3f), "Clamp01");
            Check.Equal(5, MathX.Clamp(9, 0, 5), "Clamp int");
            Check.Near(0.5, MathX.Lerp(0f, 1f, 0.5f), 1e-6, "Lerp");
            Check.Near(1, MathX.Sin(MathX.Pi / 2), 1e-5, "Sin");
        }

        // ---------- Pool ----------

        sealed class Item { public int V; }

        [Test]
        public static void Pool_FullAndSwapRemove()
        {
            var p = new Pool<Item>(3);
            p.Add().V = 10;
            p.Add().V = 20;
            p.Add().V = 30;
            Check.True(p.IsFull, "가득 참");
            Check.True(p.Add() == null, "가득 차면 null");
            Check.Equal(3, p.Count, "수");
            p.RemoveAt(0);
            Check.Equal(2, p.Count, "지운 뒤 수");
            Check.Equal(30, p[0].V, "끝의 것이 0번으로");
            Check.Equal(20, p[1].V, "1번 그대로");
            var again = p.Add();
            Check.True(again != null, "다시 넣기");
            Check.Equal(10, again.V, "지운 객체가 재사용됨(값은 호출한 쪽이 다시 채움)");
            p.RemoveAt(2);
            Check.Equal(2, p.Count, "끝 지우기");
            p.RemoveAt(5);
            Check.Equal(2, p.Count, "범위 밖 지우기는 무시");
        }

        // ---------- MiniJson ----------

        [Test]
        public static void MiniJson_RoundTripNested()
        {
            var root = JsonValue.NewObject()
                .Set("version", JsonValue.From(3))
                .Set("name", JsonValue.From("그릇 \"하나\"\n둘\\셋"))
                .Set("neg", JsonValue.From(-12.625))
                .Set("small", JsonValue.From(0.1))
                .Set("flag", JsonValue.From(true))
                .Set("none", JsonValue.Null())
                .Set("list", JsonValue.NewArray().Add(JsonValue.From(1)).Add(JsonValue.NewObject().Set("k", JsonValue.From("값"))).Add(JsonValue.NewArray()))
                .Set("ctrl", JsonValue.From("a\u0001b"));
            string text = MiniJson.Write(root);
            var back = MiniJson.Parse(text);
            Check.Equal(text, MiniJson.Write(back), "다시 쓰면 같은 글");
            Check.Equal(3.0, back.Get("version").Number, "정수");
            Check.Equal("그릇 \"하나\"\n둘\\셋", back.Get("name").String, "한글·이스케이프");
            Check.Equal(-12.625, back.Get("neg").Number, "음수 소수");
            Check.Equal(0.1, back.Get("small").Number, "0.1 정확히 왕복");
            Check.True(back.Get("flag").Bool, "bool");
            Check.Equal(JsonKind.Null, back.Get("none").Kind, "null");
            Check.Equal(3, back.Get("list").Count, "배열 길이");
            Check.Equal("값", back.Get("list")[1].Get("k").String, "중첩 객체");
            Check.Equal("a\u0001b", back.Get("ctrl").String, "제어 문자 \\u 왕복");
            Check.True(back.Get("missing") == null, "없는 키는 null");
            Check.Equal("version", back.Keys[0], "키 순서 유지");
        }

        [Test]
        public static void MiniJson_ParsesEscapesAndWhitespace()
        {
            var v = MiniJson.Parse(" { \"a\" : [ 1 , -2.5e2 , \"\\u00e9\\uD55C\" ] , \"b\":false } ");
            Check.Equal(-250.0, v.Get("a")[1].Number, "지수");
            Check.Equal("é한", v.Get("a")[2].String, "\\u 해석");
            Check.False(v.Get("b").Bool, "false");
        }

        [Test]
        public static void MiniJson_BrokenInputThrows()
        {
            string[] broken = { "", "{", "{\"a\":}", "[1,]", "[1 2]", "{\"a\" 1}", "\"abc", "tru", "01", "-", "1.", "{a:1}", "[1] x", "\"\\x\"", "\"\\u12\"", "nul" };
            foreach (var s in broken)
            {
                string text = s;
                Check.Throws<JsonFormatException>(() => MiniJson.Parse(text), "깨진 입력 '" + s + "'");
            }
        }
    }
}
