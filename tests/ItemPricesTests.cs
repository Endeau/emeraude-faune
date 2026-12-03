using EmeraudeFaune;
using Xunit;

public class ItemPricesTests
{
    [Fact]
    public void Default_list_sells_iron_bounty_tokens_50_coins()
    {
        var parsed = ItemPrices.Parse(ItemPrices.Default);
        Assert.Empty(parsed.Errors);
        Assert.Equal(50, parsed.Prices["IronBountyToken"]);
        Assert.Single(parsed.Prices);
    }

    [Fact]
    public void Entries_are_split_by_commas_and_new_lines_spaces_ignored()
    {
        var parsed = ItemPrices.Parse(" IronBountyToken = 50 ,\nGoldBountyToken=400");
        Assert.Empty(parsed.Errors);
        Assert.Equal(50, parsed.Prices["IronBountyToken"]);
        Assert.Equal(400, parsed.Prices["GoldBountyToken"]);
    }

    [Fact]
    public void Zero_makes_an_item_unsellable()
    {
        var parsed = ItemPrices.Parse("Amber=0");
        Assert.Empty(parsed.Errors);
        Assert.Equal(0, parsed.Prices["Amber"]);
    }

    [Fact]
    public void Empty_list_has_no_price()
    {
        var parsed = ItemPrices.Parse("");
        Assert.Empty(parsed.Errors);
        Assert.Empty(parsed.Prices);
    }

    [Theory]
    [InlineData("IronBountyToken")]
    [InlineData("IronBountyToken=")]
    [InlineData("=50")]
    [InlineData("IronBountyToken=cinquante")]
    [InlineData("IronBountyToken=-5")]
    [InlineData("IronBountyToken=50=60")]
    public void Bad_entry_is_rejected_and_others_kept(string bad)
    {
        var parsed = ItemPrices.Parse(bad + ", Ruby=20");
        Assert.Single(parsed.Errors);
        Assert.Equal(20, Assert.Single(parsed.Prices).Value);
    }

    [Fact]
    public void Last_entry_wins_for_the_same_item()
    {
        var parsed = ItemPrices.Parse("IronBountyToken=50, IronBountyToken=60");
        Assert.Empty(parsed.Errors);
        Assert.Equal(60, parsed.Prices["IronBountyToken"]);
    }
}
