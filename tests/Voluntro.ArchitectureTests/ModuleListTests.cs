using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.BuildingBlocks.Infrastructure;

namespace Voluntro.ArchitectureTests;

/// <summary>The module-list rule against the real solution and on made-up input, and the loader that feeds it.</summary>
public sealed class ModuleListTests
{
    private static readonly ModuleType Membership = new("Voluntro.Membership.Infrastructure", "Voluntro.Membership.Infrastructure.MembershipModule");
    private static readonly ModuleType Calendar = new("Voluntro.Calendar.Infrastructure", "Voluntro.Calendar.Infrastructure.CalendarModule");

    [Fact]
    public void Every_module_under_src_Modules_is_in_ModuleList_All()
    {
        var unlisted = ModuleListRules.UnlistedModules(SolutionModules.Declared, SolutionModules.Listed);

        if (unlisted.Count > 0)
        {
            Assert.Fail(
                $"{unlisted.Count} module(s) registered by neither host:"
                + Environment.NewLine
                + string.Join(Environment.NewLine, unlisted));
        }
    }

    [Fact]
    public void ModuleList_All_holds_only_modules_each_once()
    {
        var unexpected = ModuleListRules.UnexpectedEntries(SolutionModules.Listed);

        if (unexpected.Count > 0)
        {
            Assert.Fail(
                $"{unexpected.Count} unexpected entr(y/ies) in ModuleList.All:"
                + Environment.NewLine
                + string.Join(Environment.NewLine, unexpected));
        }
    }

    [Theory]
    [InlineData("Voluntro.Api.IntegrationTests")]
    [InlineData("Voluntro.Membership.Application")]
    [InlineData("Voluntro.BuildingBlocks.Infrastructure")]
    public void A_listed_type_outside_a_module_Infrastructure_assembly_is_reported(string assembly)
    {
        var violation = Assert.Single(ModuleListRules.UnexpectedEntries([Membership, new ModuleType(assembly, "Some.Module")]));

        Assert.Contains($"Some.Module ({assembly})", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void A_module_listed_twice_is_reported()
    {
        var violation = Assert.Single(ModuleListRules.UnexpectedEntries([Membership, Calendar, Membership]));

        Assert.Contains($"{Membership.TypeName} ({Membership.Assembly}) is in ModuleList.All 2 times", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void A_list_of_distinct_modules_has_no_unexpected_entries() =>
        Assert.Empty(ModuleListRules.UnexpectedEntries([Membership, Calendar]));

    [Fact]
    public void A_module_missing_from_the_list_is_reported()
    {
        var unlisted = ModuleListRules.UnlistedModules(declared: [Membership, Calendar], listed: [Membership]);

        var violation = Assert.Single(unlisted);
        Assert.Contains(Calendar.TypeName, violation, StringComparison.Ordinal);
        Assert.Contains(Calendar.Assembly, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void Listed_modules_pass() =>
        Assert.Empty(ModuleListRules.UnlistedModules(declared: [Membership, Calendar], listed: [Calendar, Membership]));

    // Same type name, other assembly: not the module that was listed.
    [Fact]
    public void A_module_is_matched_by_assembly_and_type_name()
    {
        var copy = Membership with { Assembly = "Voluntro.Members.Infrastructure" };

        Assert.Single(ModuleListRules.UnlistedModules(declared: [copy], listed: [Membership]));
    }

    // Test-only modules (the integration tests' sample module) and IModules outside Infrastructure aren't judged.
    [Theory]
    [InlineData("Voluntro.Api.IntegrationTests")]
    [InlineData("Voluntro.Membership.Application")]
    [InlineData("Voluntro.BuildingBlocks.Infrastructure")]
    public void Only_module_Infrastructure_assemblies_are_judged(string assembly) =>
        Assert.Empty(ModuleListRules.UnlistedModules(declared: [new ModuleType(assembly, "Some.Module")], listed: []));

    // No module exists yet, so the loader is proven on modules declared here.
    [Fact]
    public void The_loader_finds_the_modules_an_assembly_declares()
    {
        var declared = SolutionModules.DeclaredIn(typeof(ModuleListTests).Assembly).ToList();

        var module = Assert.Single(declared);
        Assert.Equal(typeof(DeclaredModule), module);
        Assert.Equal(new ModuleType("Voluntro.ArchitectureTests", typeof(DeclaredModule).FullName!), SolutionModules.Describe(module));
    }

    private sealed class DeclaredModule : IModule
    {
        public string Key => "declared";

        public bool IsCore => false;

        public IReadOnlyList<string> DependsOn => [];

        public void Register(IServiceCollection services, IConfiguration config)
        {
        }
    }

    private abstract class AbstractModule : IModule
    {
        public string Key => "abstract";

        public bool IsCore => false;

        public IReadOnlyList<string> DependsOn => [];

        public abstract void Register(IServiceCollection services, IConfiguration config);
    }
}
