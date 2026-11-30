using System.Linq;
using EmeraudeFaune;
using Xunit;

public class LootRulesTests
{
    static LootRule Single(string text)
    {
        var parsed = LootRules.Parse(text);
        Assert.Empty(parsed.Errors);
        return Assert.Single(parsed.Rules);
    }

    [Fact]
    public void Amount_range_is_read_inclusive()
    {
        var rule = Single("Lox:LoxMeat=8-10");
        Assert.Equal("Lox", rule.Creature);
        Assert.Equal("LoxMeat", rule.Item);
        Assert.Equal(8, rule.Min);
        Assert.Equal(10, rule.Max);
        Assert.Null(rule.Chance);
        Assert.False(rule.Add);
    }

    [Fact]
    public void Single_amount_sets_min_and_max()
    {
        var rule = Single("Wolf:WolfPelt=2");
        Assert.Equal(2, rule.Min);
        Assert.Equal(2, rule.Max);
    }

    [Theory]
    [InlineData("Greydwarf:GreydwarfEye@100%", 1f)]
    [InlineData("Wolf:WolfFang@80%", 0.8f)]
    [InlineData("Wolf:WolfFang@80", 0.8f)]
    [InlineData("Wolf:WolfFang@12.5%", 0.125f)]
    [InlineData("Wolf:WolfFang@0%", 0f)]
    public void Chance_is_read_in_percent(string text, float expected)
    {
        var rule = Single(text);
        Assert.Equal(expected, rule.Chance.Value, 4);
        Assert.Null(rule.Min);
    }

    [Fact]
    public void Amount_and_chance_together()
    {
        var rule = Single("Troll:TrollHide=6-8@50%");
        Assert.Equal(6, rule.Min);
        Assert.Equal(8, rule.Max);
        Assert.Equal(0.5f, rule.Chance.Value, 4);
    }

    [Fact]
    public void Plus_adds_with_one_at_full_chance_by_default()
    {
        var rule = Single("+Ulv:WolfHairBundle");
        Assert.True(rule.Add);
        Assert.Equal("Ulv", rule.Creature);
        Assert.Equal(1, rule.Min);
        Assert.Equal(1, rule.Max);
        Assert.Equal(1f, rule.Chance.Value, 4);
    }

    [Fact]
    public void Plus_keeps_the_given_amount_and_chance()
    {
        var rule = Single("+Fenring_Cultist:WolfHairBundle=2-4@50%");
        Assert.Equal(2, rule.Min);
        Assert.Equal(4, rule.Max);
        Assert.Equal(0.5f, rule.Chance.Value, 4);
    }

    [Fact]
    public void List_is_split_on_commas_and_new_lines_with_spaces_ignored()
    {
        var parsed = LootRules.Parse(" Lox:LoxMeat = 8 - 10 ,\n Wolf : WolfFang @ 80 % ,, ");
        Assert.Empty(parsed.Errors);
        Assert.Equal(new[] { "Lox:LoxMeat", "Wolf:WolfFang" }, parsed.Rules.Select(r => r.Creature + ":" + r.Item));
    }

    [Fact]
    public void Empty_list_gives_no_rule()
    {
        var parsed = LootRules.Parse("");
        Assert.Empty(parsed.Rules);
        Assert.Empty(parsed.Errors);
    }

    [Theory]
    [InlineData("LoxMeat=4")]              // pas de créature
    [InlineData("Lox:=4")]                 // pas d'objet
    [InlineData(":LoxMeat=4")]
    [InlineData("Lox:LoxMeat")]            // ni quantité ni chance, sans +
    [InlineData("Lox:LoxMeat=abc")]
    [InlineData("Lox:LoxMeat=10-8")]       // min > max
    [InlineData("Lox:LoxMeat=0")]          // quantité nulle : écrire @0% pour couper
    [InlineData("Lox:LoxMeat=-2")]
    [InlineData("Lox:LoxMeat=200")]        // le jeu plafonne à 100
    [InlineData("Wolf:WolfFang@150%")]
    [InlineData("Wolf:WolfFang@-5%")]
    [InlineData("Wolf:WolfFang@x")]
    [InlineData("Wolf:WolfFang@80%=4")]    // la chance vient après la quantité
    [InlineData("Lox:LoxMeat=4=5")]
    public void Bad_entries_are_reported_and_skipped(string bad)
    {
        var parsed = LootRules.Parse("Lox:LoxPelt=4, " + bad);
        Assert.Single(parsed.Rules);
        var error = Assert.Single(parsed.Errors);
        Assert.Contains(bad.Trim(), error);
    }

    [Fact]
    public void Default_list_parses_without_error_and_keeps_the_1_1_tables()
    {
        var parsed = LootRules.Parse(LootRules.Default);
        Assert.Empty(parsed.Errors);
        Assert.Equal(9, parsed.Rules.Count);
        var eye = parsed.Rules.Single(r => r.Creature == "Greydwarf");
        Assert.Equal("GreydwarfEye", eye.Item);
        Assert.Equal(1f, eye.Chance.Value, 4);
        var hair = parsed.Rules.Single(r => r.Creature == "Fenring_Cultist");
        Assert.True(hair.Add);
        Assert.Equal((2, 4), (hair.Min.Value, hair.Max.Value));
    }

    [Theory]
    [InlineData("Lox:LoxMeat=8-10")]
    [InlineData("Wolf:WolfFang@80%")]
    [InlineData("+Ulv:WolfHairBundle=1-2")]
    [InlineData("Troll:TrollHide=6-8@50%")]
    public void Describe_writes_the_rule_back_in_the_list_format(string text)
        => Assert.Equal(text, LootRules.Describe(Single(text)));
}
