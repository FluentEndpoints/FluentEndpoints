using System.Text.Json;
using FluentEndpoints.Generated;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ErrorKeyMapTests
{
    private static readonly ErrorKeyMap Line = new([new("Tax", "vat")]);

    private static ErrorKeyMap? _order;

    private static ErrorKeyMap Order => _order ??= new(
    [
        new("Lines", static () => Line),
        new("Reference", "ref"),
        new("Parent", "up", static () => Order),
    ]);

    [Theory]
    [InlineData("", "")]
    [InlineData("Reference", "ref")]
    [InlineData("Lines[0].Price", "lines[0].price")]
    [InlineData("Lines[0].Tax", "lines[0].vat")]
    [InlineData("Lines[0][1].Price", "lines[0][1].price")]
    [InlineData("Parent.Parent.Reference", "up.up.ref")]
    [InlineData("[2].Price", "[2].price")]
    [InlineData("[2].Reference", "[2].ref")]
    [InlineData("Reference.Length", "ref.length")]
    [InlineData("Lines[0].Total.Price", "lines[0].total.price")]
    [InlineData("Customer.Name", "customer.name")]
    [InlineData("Customer.Reference", "customer.reference")]
    public void Every_Name_Takes_Its_Json_Name_Or_The_Policy(string path, string key)
    {
        var translated = ErrorKeyMap.Translate(path, JsonNamingPolicy.CamelCase, Order);

        translated.ShouldBe(key);
    }

    [Theory]
    [InlineData("Lines[0].Price", "lines[0].price")]
    [InlineData("Reference.Length", "reference.length")]
    [InlineData("[2].Tax", "[2].tax")]
    public void Without_A_Map_Every_Name_Takes_The_Policy(string path, string key)
    {
        var translated = ErrorKeyMap.Translate(path, JsonNamingPolicy.CamelCase);

        translated.ShouldBe(key);
    }

    [Theory]
    [InlineData("Lines[0].Price", "Lines[0].Price")]
    [InlineData("Lines[0].Tax", "Lines[0].vat")]
    [InlineData("Parent.Reference.Length", "up.ref.Length")]
    [InlineData("Customer.Reference", "Customer.Reference")]
    public void Names_Keep_Their_Case_Without_A_Policy(string path, string key)
    {
        var translated = ErrorKeyMap.Translate(path, null, Order);

        translated.ShouldBe(key);
    }

    [Fact]
    public void Without_A_Policy_Or_A_Map_The_Path_Is_Copied()
    {
        var translated = ErrorKeyMap.Translate("Lines[0].Price", null);

        translated.ShouldBe("Lines[0].Price");
    }

    [Fact]
    public void Each_Policy_Keeps_Its_Own_Names()
    {
        var camel = ErrorKeyMap.Translate("Lines[0].Price", JsonNamingPolicy.CamelCase, Order);
        var upper = ErrorKeyMap.Translate("Lines[0].Price", JsonNamingPolicy.SnakeCaseUpper, Order);
        var camelAgain = ErrorKeyMap.Translate("Lines[0].Price", JsonNamingPolicy.CamelCase, Order);

        camel.ShouldBe("lines[0].price");
        upper.ShouldBe("LINES[0].PRICE");
        camelAgain.ShouldBe("lines[0].price");
    }

    [Fact]
    public void Concurrent_Translations_With_Two_Policies_Stay_Correct()
    {
        var results = new string[10_000];

        Parallel.For(
            0,
            results.Length,
            i => results[i] = ErrorKeyMap.Translate(
                "Lines[0].Price",
                i % 2 == 0 ? JsonNamingPolicy.CamelCase : JsonNamingPolicy.SnakeCaseUpper,
                Order));

        for (var i = 0; i < results.Length; i++)
        {
            results[i].ShouldBe(i % 2 == 0 ? "lines[0].price" : "LINES[0].PRICE");
        }
    }

    [Theory]
    [InlineData("Order", "")]
    [InlineData("Order.Reference", "Reference")]
    [InlineData("Order.Lines[0].Price", "Lines[0].Price")]
    [InlineData("Order[1]", "[1]")]
    [InlineData("Order[1].Price", "[1].Price")]
    [InlineData("Orders.Total", null)]
    [InlineData("OrderLines[0]", null)]
    [InlineData("Ord", null)]
    [InlineData("Id", null)]
    [InlineData("", null)]
    public void Under_Gives_The_Path_Below_The_Member(string path, string? rest)
    {
        var below = ErrorKeyMap.Under(path, "Order");

        below.ShouldBe(rest);
    }

    [Theory]
    [InlineData("Id", "id")]
    [InlineData("Id.X", "id.X")]
    [InlineData("Id[0]", "id[0]")]
    [InlineData("Name", "Id")]
    [InlineData("Name.Id", "Id.Id")]
    [InlineData("[0].Id", "[0].Id")]
    [InlineData("", "")]
    public void Rename_Replaces_A_Listed_First_Name(string path, string key)
    {
        var renamed = ErrorKeyMap.Rename(path, new("Id", "id"), new("Name", "Id"));

        renamed.ShouldBe(key);
    }

    [Fact]
    public void Rename_Returns_The_Path_Itself_For_An_Unknown_Name()
    {
        var path = "Tags[1].Id";

        var renamed = ErrorKeyMap.Rename(path, new("Id", "id"), new("Name", "Id"));

        renamed.ShouldBeSameAs(path);
    }

    [Theory]
    [InlineData("", "ids")]
    [InlineData("Value", "ids.Value")]
    [InlineData("[1]", "ids[1]")]
    [InlineData("[1].Value", "ids[1].Value")]
    public void Other_Parameters_Prefix_The_Path_With_Their_Request_Name(string path, string key)
    {
        var appended = ErrorKeyMap.Append("ids", path);

        appended.ShouldBe(key);
    }
}
