using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 D1, D2: which ways open the grown-up lock and which is the default. Every mix of on and off is checked.</summary>
public sealed class LockWaysTests
{
    private static readonly LockWay[] Order = [LockWay.Face, LockWay.Passcode, LockWay.Sum];

    public static TheoryData<bool, bool, bool> EveryMix()
    {
        var mixes = new TheoryData<bool, bool, bool>();
        foreach (bool face in new[] { true, false })
        {
            foreach (bool passcode in new[] { true, false })
            {
                foreach (bool sum in new[] { true, false })
                {
                    mixes.Add(face, passcode, sum);
                }
            }
        }

        return mixes;
    }

    [Fact]
    public void All_are_on_at_the_start_with_face_or_fingerprint_as_the_default()
    {
        Assert.Equal(Order, LockWays.AllOn.On);
        Assert.Equal(LockWay.Face, LockWays.AllOn.Default);
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void Every_mix_has_a_way_on_and_a_default_that_is_on(bool face, bool passcode, bool sum)
    {
        foreach (LockWay wanted in Order)
        {
            LockWays ways = LockWays.Of(face, passcode, sum, wanted);

            Assert.NotEmpty(ways.On);
            Assert.True(ways.IsOn(ways.Default));
            Assert.Equal(ways.IsOn(wanted) ? wanted : ways.On[0], ways.Default);
        }
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void Turning_any_way_on_or_off_keeps_a_way_on_and_a_default_that_is_on(bool face, bool passcode, bool sum)
    {
        foreach (LockWay standard in Order)
        {
            LockWays ways = LockWays.Of(face, passcode, sum, standard);
            foreach (LockWay way in Order)
            {
                foreach (LockWays next in new[] { ways.Turn(way, true), ways.Turn(way, false), ways.MakeDefault(way) })
                {
                    Assert.NotEmpty(next.On);
                    Assert.True(next.IsOn(next.Default));
                }
            }
        }
    }

    [Theory]
    [InlineData(LockWay.Face)]
    [InlineData(LockWay.Passcode)]
    [InlineData(LockWay.Sum)]
    public void The_last_way_left_on_cannot_be_turned_off(LockWay last)
    {
        LockWays ways = LockWays.Of(last == LockWay.Face, last == LockWay.Passcode, last == LockWay.Sum, last);

        Assert.False(ways.CanTurnOff(last));
        Assert.Equal(ways, ways.Turn(last, false));
    }

    [Fact]
    public void Turning_off_the_default_moves_it_to_the_first_way_that_is_on_in_the_order_face_passcode_sum()
    {
        Assert.Equal(LockWay.Passcode, LockWays.AllOn.Turn(LockWay.Face, false).Default);
        Assert.Equal(LockWay.Sum, LockWays.AllOn.Turn(LockWay.Passcode, false).Turn(LockWay.Face, false).Default);
        Assert.Equal(LockWay.Face, LockWays.AllOn.MakeDefault(LockWay.Sum).Turn(LockWay.Sum, false).Default);
        Assert.Equal(LockWay.Face, LockWays.AllOn.MakeDefault(LockWay.Passcode).Turn(LockWay.Passcode, false).Default);
    }

    [Fact]
    public void Turning_off_another_way_leaves_the_default_alone()
    {
        Assert.Equal(LockWay.Sum, LockWays.AllOn.MakeDefault(LockWay.Sum).Turn(LockWay.Face, false).Default);
    }

    [Fact]
    public void A_way_that_is_off_cannot_be_made_the_default()
    {
        LockWays ways = LockWays.AllOn.Turn(LockWay.Passcode, false);

        Assert.Equal(ways, ways.MakeDefault(LockWay.Passcode));
    }

    [Fact]
    public void With_no_face_or_finger_saved_that_card_is_out_and_passcode_is_the_default()
    {
        LockWays ways = LockWays.AllOn.WithoutFace();

        Assert.Equal([LockWay.Passcode, LockWay.Sum], ways.On);
        Assert.Equal(LockWay.Passcode, ways.Default);
    }

    [Fact]
    public void Taking_out_the_only_way_leaves_the_sum_on()
    {
        LockWays onlyFace = LockWays.Of(true, false, false, LockWay.Face);
        LockWays onlyPasscode = LockWays.Of(false, true, false, LockWay.Passcode);

        Assert.Equal(LockWays.SumOnly, onlyFace.WithoutFace());
        Assert.Equal(LockWays.SumOnly, onlyPasscode.WithoutPasscode());
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void What_is_saved_is_read_back_the_same(bool face, bool passcode, bool sum)
    {
        foreach (LockWay standard in Order)
        {
            LockWays ways = LockWays.Of(face, passcode, sum, standard);

            Assert.Equal(ways, LockWays.Read(ways.Write()));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("v1")]
    [InlineData("v2|face|face")]
    [InlineData("v1||sum")]
    [InlineData("v1|face,toe|face")]
    [InlineData("v1|face|passcode")]
    [InlineData("v1|face,passcode|toe")]
    [InlineData("v1|face|face|more")]
    public void Nothing_saved_or_a_damaged_text_is_no_choice_at_all(string? text)
    {
        Assert.Null(LockWays.Read(text));
    }
}
