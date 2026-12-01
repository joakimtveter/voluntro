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
    public void A_cycle_is_rejected_with_the_modules_on_it_and_their_dependencies()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "b"), Optional("b", "c"), Optional("c", "a"), Optional("d", "a")]));

        Assert.Contains(
            "Modules 'a', 'b', 'c' depend on each other in a cycle: a → b, b → c, c → a.",
            error.Message,
            StringComparison.Ordinal);
        Assert.DoesNotContain("'d'", error.Message, StringComparison.Ordinal);
    }

    // The search finishes b (via a → b → a) before it reaches c → b; b must still count as on the cycle through c.
    [Fact]
    public void A_cycle_through_a_module_already_searched_is_reported()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "b", "c"), Optional("b", "a"), Optional("c", "b")]));

        Assert.Contains(
            "Modules 'a', 'b', 'c' depend on each other in a cycle: a → b, a → c, b → a, c → b.",
            error.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Separate_cycles_are_reported_separately()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "b"), Optional("b", "a"), Optional("c", "d"), Optional("d", "c")]));

        Assert.Equal(2, ProblemLines(error).Count(line => line.Contains("cycle", StringComparison.Ordinal)));
        Assert.Contains("'a', 'b' depend on each other", error.Message, StringComparison.Ordinal);
        Assert.Contains("'c', 'd' depend on each other", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cycles_sharing_a_module_are_reported_as_one()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "b"), Optional("b", "a", "c"), Optional("c", "b")]));

        Assert.Equal(
            "- Modules 'a', 'b', 'c' depend on each other in a cycle: a → b, b → a, b → c, c → b.",
            Assert.Single(ProblemLines(error)));
    }

    [Fact]
    public void A_module_reached_along_two_paths_is_not_a_cycle() =>
        ModuleGraph.Validate([Optional("a", "b", "c"), Optional("b", "d"), Optional("c", "d"), Optional("d")]);

    [Fact]
    public void A_dependency_listed_twice_is_reported_once()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate(
            [
                Core("identity", "calendar", "calendar", "missing", "missing"),
                Optional("calendar", "calendar", "calendar"),
            ]));

        Assert.Equal(
            [
                "- Core module 'identity' depends on optional module 'calendar'.",
                "- Module 'calendar' depends on itself: calendar → calendar.",
                "- Module 'identity' depends on 'missing', which is not a registered module.",
            ],
            ProblemLines(error).Order(StringComparer.Ordinal));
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

    [Fact]
    public void A_key_shared_by_two_modules_is_reported_with_the_other_problems()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([Optional("a", "missing"), Optional("a"), Optional("b", "b")]));

        Assert.Equal(
            [
                $"- 2 modules have the key 'a': {typeof(FakeModule).FullName}, {typeof(FakeModule).FullName}.",
                "- Module 'a' depends on 'missing', which is not a registered module.",
                "- Module 'b' depends on itself: b → b.",
            ],
            ProblemLines(error));
    }

    [Fact]
    public void A_module_without_a_key_is_reported()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            ModuleGraph.Validate([new FakeModule(null!, IsCore: false, []), Optional("a")]));

        Assert.Equal($"- Module {typeof(FakeModule).FullName} has no key.", Assert.Single(ProblemLines(error)));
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

    /// <summary>The exception's problem lines, without the heading.</summary>
    private static string[] ProblemLines(InvalidOperationException error) =>
        error.Message.Split(Environment.NewLine).Skip(1).ToArray();

    private static FakeModule Core(string key, params string[] dependsOn) => new(key, IsCore: true, dependsOn);

    private static FakeModule Optional(string key, params string[] dependsOn) => new(key, IsCore: false, dependsOn);

    private sealed record FakeModule(string Key, bool IsCore, IReadOnlyList<string> DependsOn) : IModule
    {
        public void Register(IServiceCollection services, IConfiguration config)
        {
        }
    }
}
