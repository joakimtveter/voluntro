using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Voluntro.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// The module-graph rules on made-up modules. <c>AddModule</c> allows one module per assembly, so the rules are tested
/// through <see cref="ModuleGraph.Validate"/> directly, and one test proves <c>AddModules</c> applies them.
/// </summary>
public sealed class ModuleGraphTests
{
    [Fact]
    public void A_valid_graph_is_accepted() =>
        ModuleGraph.Validate(
        [
            Core("platform"),
            Core("identity", "platform"),
            Optional("calendar"),
            Optional("checkin", "identity", "calendar"),
        ]);

    [Fact]
    public void A_dependency_on_an_unknown_key_is_rejected()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Core("platform"), Optional("checkin", "calender")]));

        Assert.Contains("'checkin' depends on 'calender'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_core_module_depending_on_an_optional_one_is_rejected()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Core("identity", "calendar"), Optional("calendar")]));

        Assert.Contains("Core module 'identity' depends on optional module 'calendar'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_optional_module_depending_on_a_core_one_is_accepted() =>
        ModuleGraph.Validate([Core("identity"), Optional("calendar", "identity")]);

    [Fact]
    public void A_cycle_is_rejected_with_the_modules_along_it()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "b"), Optional("b", "c"), Optional("c", "a"), Optional("d", "a")]));

        Assert.Contains("a → b → c → a", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("d →", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_module_depending_on_itself_is_a_cycle()
    {
        var error = Assert.Throws<InvalidOperationException>(() => ModuleGraph.Validate([Optional("a", "a")]));

        Assert.Contains("a → a", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_problem_is_reported_at_once()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Core("identity", "calendar", "missing"), Optional("calendar", "calendar")]));

        Assert.Contains("'identity' depends on 'missing'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Core module 'identity' depends on optional module 'calendar'", error.Message, StringComparison.Ordinal);
        Assert.Contains("calendar → calendar", error.Message, StringComparison.Ordinal);
    }

    // One module only: AddModule allows one module per assembly, and a self-dependency needs no second one.
    [Fact]
    public void AddModules_checks_the_graph_once_the_modules_are_added()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());

        var error = Assert.Throws<InvalidOperationException>(() => builder.AddModules([Optional("a", "a", "missing")]));

        Assert.Contains("a → a", error.Message, StringComparison.Ordinal);
        Assert.Contains("'a' depends on 'missing'", error.Message, StringComparison.Ordinal);
    }

    private static FakeModule Core(string key, params string[] dependsOn) => new(key, IsCore: true, dependsOn);

    private static FakeModule Optional(string key, params string[] dependsOn) => new(key, IsCore: false, dependsOn);

    private sealed record FakeModule(string Key, bool IsCore, IReadOnlyList<string> DependsOn) : IModule
    {
        public void Register(IServiceCollection services, IConfiguration config)
        {
        }
    }
}
