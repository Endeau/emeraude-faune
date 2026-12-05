using EmeraudeFaune;
using Xunit;

public class RulesTests
{
    [Theory]
    [InlineData(4, 5)]    // « 4 » : Random.Range(4, 5) donne toujours 4
    [InlineData(10, 11)]  // « 8–10 » : Random.Range(8, 11)
    public void AmountMax_adds_one_because_character_drop_excludes_max(int inclusiveMax, int expected)
        => Assert.Equal(expected, Rules.AmountMax(inclusiveMax));

    [Theory]
    [InlineData(8, 11, 10)]
    [InlineData(4, 5, 4)]
    [InlineData(1, 1, 1)]   // entrée vanilla où min = max : le jeu donne min
    public void DisplayMax_shows_the_highest_amount_really_given(int min, int amountMax, int expected)
        => Assert.Equal(expected, Rules.DisplayMax(min, amountMax));

    [Theory]
    [InlineData(0f, 3)]
    [InlineData(0.0099f, 3)]
    [InlineData(0.01f, 2)]
    [InlineData(0.0599f, 2)]
    [InlineData(0.061f, 0)]  // pas 0.06f pile : 0.01f + 0.05f en float tombe à un ulp près de 0.06f
    [InlineData(1f, 0)]
    public void Unstarred_mother_rolls_the_offspring_level(float roll, int expected)
        => Assert.Equal(expected, Rules.OffspringMinLevel(1, roll, 0));

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Starred_mother_keeps_the_vanilla_rule(int motherLevel)
        => Assert.Equal(0, Rules.OffspringMinLevel(motherLevel, 0f, 0));

    [Fact]
    public void Trap_knows_every_fish_of_the_bait()
    {
        var known = new System.Collections.Generic.HashSet<string> { "Fish1" };
        var all = Rules.TrapKnownFish(known, new[] { "Fish5", "Fish1" }, true);
        Assert.Equal(new[] { "Fish1", "Fish5" }, System.Linq.Enumerable.OrderBy(all, x => x));
        Assert.Single(known);   // l'ensemble du profil n'est pas modifié
    }

    [Fact]
    public void Trap_without_known_fish_still_gets_the_bait_fish()
        => Assert.Contains("Fish5", Rules.TrapKnownFish(null, new[] { "Fish5" }, true));

    [Fact]
    public void Trap_setting_off_keeps_the_original_rule()
    {
        var known = new System.Collections.Generic.HashSet<string>();
        Assert.Same(known, Rules.TrapKnownFish(known, new[] { "Fish5" }, false));
    }

    [Fact]
    public void Roll_never_lowers_a_higher_vanilla_minimum()
        => Assert.Equal(3, Rules.OffspringMinLevel(1, 0.03f, 3));

    [Fact]
    public void Trap_tries_every_five_minutes_at_fishing_zero()
        => Assert.Equal(300.0, Rules.TrapInterval(900.0, 5f), 6);

    [Fact]
    public void Trap_keeps_the_skill_third_off_at_fishing_hundred()
        => Assert.Equal(200.0, Rules.TrapInterval(600.0, 5f), 6);

    [Fact]
    public void Trap_catches_one_time_in_two()
        => Assert.Equal(0.5, Rules.TrapLoss(50f), 6);

    [Fact]
    public void Trap_catch_chance_is_bounded()
    {
        Assert.Equal(0.0, Rules.TrapLoss(150f), 6);
        Assert.Equal(1.0, Rules.TrapLoss(-5f), 6);
    }

    [Fact]
    public void Trap_next_attempt_follows_the_missed_one()
        => Assert.Equal(1300.0, Rules.TrapNextDue(1000.0, 300.0, 5000.0), 6);

    [Fact]
    public void Trap_next_attempt_never_later_than_now_plus_interval()
        => Assert.Equal(5300.0, Rules.TrapNextDue(5100.0, 300.0, 5000.0), 6);

    [Fact]
    public void Trap_first_attempt_starts_from_now()
        => Assert.Equal(5300.0, Rules.TrapNextDue(0.0, 300.0, 5000.0), 6);
}
