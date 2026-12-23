using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Autofac;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.Abstraction.Roles;
using Backlot.Core.DependencyInjection;
using Backlot.Core.Services;
using Backlot.Testing.Defaults;
using Backlot.Testing.Defaults.Fakes;
using Backlot.Testing.Shared.Directors;
using Backlot.Testing.UseCases.NullAllowedScenarios.Scenarios;
using NUnit.Framework;

namespace Backlot.Testing.UseCases.NullAllowedScenarios;

/// <summary>
/// Scenarios are build by the ScenarioBuilder. Role Parameters are given before play starts (as a collection or a single item),
/// or loaded from the repository when not defined but persisted before.
/// When the repository for some reason (f.e. access rights) does not return a related item and nullallowed is not set an exception is thrown.
/// With NullAllowed you can ensure a role is allowed to be null when the scenario starts.
/// Keep in mind that Validations are still executed against all Roles that are defined being public available within the scenario.
/// </summary>

/// <summary>
/// As a Backlot developer,
/// I want to configure scenarios for roles to be optional,
/// so that a scenario can execute when a related role is not available.
/// </summary>
public class OptionalRoleScenario
{
    #region Backlot Test Environment Setup
    
    [SetUp]
    public void Setup()
    {
        // This fixture contains tests needing different backlot environment configurations.
        // These setups are configured below and called in the tests //Arrange
    }

    private static void DefaultSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot());
    }

    private static void PermissionAndRepositorySetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new PermissionDirector(
                    new FakeStorage(), config, b),
                configureContainer: b =>
                {
                    b.RegisterType<MemoryPersistedRoleRepository>()
                        .As<IPersistedRoleRepository>();

                    b.RegisterType<MemoryRelationRepository>()
                        .As<IRelationRepository>();
                
                    b.Register(_ => new ChecksumBuilder(MD5.Create().ComputeHash))
                        .As<IChecksumBuilder>();
                }));
        // Ensure the repository starts empty.
        ServiceLocator.Get<IPersistedRoleRepository>().FlushDb();
    }

    #endregion

    /// <summary>
    /// Verifies playing a scenario with a missing required role throws an argument exception.
    /// </summary>
    [Test]
    public void GivenMissingRole_WhenScenarioWithoutNullAllowedIsPlayed_ThenArgumentExceptionIsThrown()
    {
        // Arrange
        DefaultSetup();
        
        var cardCode = new
        {
            Uid = "DD50AE10-5910-4C0C-8208-F8287D9220EC",
            CardCode = "9EEA3F40-202601",
            BardCode = "111111111111111"
        }.Presents<ICustomerCard>();
        
        // Act & Assert
        Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await ProcessWithoutNullAllowed.Play(cardCode);
        });
    }
    
    /// <summary>
    /// Verifies a scenario configured with a null-allowed role executes when a role is missing.
    /// </summary>
    [Test]
    public async Task GivenMissingRole_WhenScenarioWithNullAllowedIsPlayed_ThenScenarioExecutes()
    {
        // Arrange
        PermissionAndRepositorySetup();
        
        var cardCode = new
        {
            Uid = "DD50AE10-5910-4C0C-8208-F8287D9220EC",
            CardCode = "9EEA3F40-202601",
            BardCode = "111111111111111"
        }.Presents<ICustomerCard>();
        
        // Act
        var result = await ProcessWithNullAllowed.Play(cardCode);

        // Assert
        Assert.That(result, Is.True);
    }
    
    /// <summary>
    /// Verifies a missing role is resolved from a persisted relation so the scenario can execute.
    /// </summary>
    [Test]
    public async Task GivenPersistedRelatedRoles_WhenScenarioWithoutNullAllowedIsPlayed_ThenRelatedRoleIsResolvedAndScenarioExecutes()
    {
        // Arrange
        PermissionAndRepositorySetup();
        
        var card = new
        {
            Uid = "DD50AE10-5910-4C0C-8208-F8287D9220EC",
            CardCode = "9EEA3F40-202601",
            BardCode = "111111111111111"
        }.Presents<ICustomerCard>();
        
        var person = new
        {
            Uid = "EFF60EFC-CE37-4E76-97A4-89E83CC9E7A9",
            FirstName = "John",
            LastName = "Doe"
        }.Presents<IPersistedCardPerson>();
        
        await ServiceLocator.Get<IPersistedRoleRepository>().Persist(card);
        await ServiceLocator.Get<IPersistedRoleRepository>().Persist(person);
        
        await ServiceLocator.Get<IRelationRepository>().Add(Relation.New(card.GetReference(), person.GetReference()));
        
        // Act
        var result = await ProcessWithoutNullAllowedPersistedRelation.Play(card);
        
        // Assert
        Assert.That(result,  Is.True);
    }

    #region Test Models

    public interface ICardPerson : IRole
    {
        string FirstName { get; set; }
        string LastName { get; set; }
    }

    public interface IPersistedCardPerson : ICardPerson, IPersist
    {
    
    }
    
    public interface ICustomerCard : IRole, IPersist
    {
        string CardCode { get; set; }
        string BarCode { get; set; }
    }

    #endregion
}