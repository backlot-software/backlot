using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Autofac;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.DependencyInjection;
using Backlot.Core.Services;
using Backlot.Testing.Defaults;
using Backlot.Testing.Defaults.Fakes;
using Backlot.Testing.Shared.Directors;
using Backlot.Testing.UseCases.RolePersistence.Roles;
using Backlot.Testing.UseCases.RolePersistence.Scenarios;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using FormulaSelf = Backlot.Testing.UseCases.RolePersistence.Roles.FormulaSelf;

// ReSharper disable SuspiciousTypeConversion.Global : For unit testing we do not need to check this
#pragma warning disable CS8629 number should have a value for the test, therefor a safety check is not needed during testing.

namespace Backlot.Testing.UseCases.RolePersistence;

/// <summary>
/// As a Backlot developer,
/// I want to execute scenarios multiple times with roles sharing the same UID,
/// so that compatible updates are persisted correctly
/// and incompatible actor representations are rejected.
/// </summary>
public class SameUidRoleUpdates
{

    #region Backlot Test Environment Setup

    [SetUp]
    public void Setup()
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
    /// Verifies playing self and proxied actors with the same UID is rejected when their origin types conflict.
    /// </summary>
    [Test]
    public async Task  GivenDifferentProxiedAndSelfRolesActorsReferringToSameUid_WhenPlayedTwice_ThenThrowsArgumentExceptionDuringMerge()
    {
        // Arrange
        const string uid = "023d02600ded";
        
        var external = new Formula() //none role actor, this actor is not implementing an IRole itself
        {
            Uid = uid,
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };

        var self = new FormulaSelf()
        {
            Uid = uid, // refers to the same object as previous one.
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        };

        var proxied = external.Presents<IRolePersistenceFormula>();
        var presented = self.Presents<IRolePersistenceFormula>();
        
        // Act & Assert
        await PersistRoleDummy.Play(proxied);
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => PersistRoleDummy.Play(presented));
        
        Assert.That(exception?.Message, Does.Contain("You are using a mix of origin types."));
    }
    
    /// <summary>
    /// Verifies updates from separate JSON actors with the same UID merge while preserving unchanged properties.
    /// </summary>
    [Test]
    public async Task  GivenDifferentJsonActorsReferringToSameUid_WhenPlayedTwice_ThenObjectPropertiesAreMerged()
    {
        // Arrange
        const string uid = "023d02600ded";

        var initial = JObject.FromObject(new 
        {
            Uid	= uid,
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        });
        
        var updated = JObject.FromObject(new  
        {
            Uid	= uid, //has the same id as initial
            Number1 = 10
        });

        var proxied = initial.Presents<IRolePersistenceFormula>();
        var proxiedHalf = updated.Presents<IRolePersistenceFormula>();
        
        var repo = ServiceLocator.Get<IPersistedRoleRepository>();
        
        // Act
        await PersistRoleDummy.Play(proxied);
        await PersistRoleDummy.Play(proxiedHalf);
        repo.TryGet<IRolePersistenceFormula>(uid, out var persisted);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(persisted.Number2.Value, Is.EqualTo(9));
            Assert.That(persisted.Number1.Value, Is.EqualTo(10));
            Assert.That(persisted.Operation, Is.EqualTo("sum"));
        });
    }
    
    /// <summary>
    /// Verifies proxied actors of different types with the same UID merge their available properties.
    /// </summary>
    [Test]
    public async Task GivenProxiedRolesWithDifferentActorTypesReferringToSameUid_WhenPlayedTwice_ThenMergeProperties()
    {
        // Arrange
        const string uid = "023d02600ded";
        
        var external = new Formula()
        {
            Uid = uid,
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };

        var updated = new FormulaIncomplete()
        {
            Uid = uid, // refers to the same object as previous one.
            Number1 = 12
        };

        var proxied = external.Presents<IRolePersistenceFormula>();
        var presented = updated.Presents<IRolePersistenceFormula>();
        
        var repo = ServiceLocator.Get<IPersistedRoleRepository>();
        
        // Act
        await PersistRoleDummy.Play(proxied);
        await PersistRoleDummy.Play(presented);
        repo.TryGet<IRolePersistenceFormula>(uid, out var persisted);
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(persisted.Number1, Is.EqualTo(12));
            Assert.That(persisted.Number2, Is.EqualTo(9));
            Assert.That(persisted.Operation, Is.EqualTo("sum"));
        });
    }
    
    /// <summary>
    /// Verifies updated values from typed actors with the same UID are merged and persisted.
    /// </summary>
    [Test]
    public async Task GivenTypedActorsReferringToSameUid_WhenPlayedTwice_ObjectsAreMergedAndUpdatedValuesPersisted()
    {
        // Arrange
        const string uid = "023d02600ded";
        
        var initial = new Formula()
        {
            Uid = uid,
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };

        var updated = new Formula()
        {
            Uid = uid, // refers to the same object as previous one.
            Number1 = 10,
            Number2 = 9,
            Operation = "sum"
        };

        var proxiedInitial = initial.Presents<IRolePersistenceFormula>();
        var updatedInitial = updated.Presents<IRolePersistenceFormula>();
        
        var repo = ServiceLocator.Get<IPersistedRoleRepository>();

        // Act
        await PersistRoleDummy.Play(proxiedInitial);
        await PersistRoleDummy.Play(updatedInitial);
        repo.TryGet<IRolePersistenceFormula>(uid, out var persisted);
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(persisted.Number1, Is.EqualTo(10));
            Assert.That(persisted.Number2, Is.EqualTo(9));
            Assert.That(persisted.Operation, Is.EqualTo("sum"));
        });
    }
    
    /// <summary>
    /// Verifies updates from typed self actors with the same UID persist while retaining unchanged values.
    /// </summary>
    [Test]
    public async Task GivenTypedSelfActorsReferringToSameUid_WhenPlayedTwice_ObjectsAreUpdatedAndValuesPersisted()
    {
        // Arrange
        const string uid = "023d02600ded";
        
        var self = new FormulaSelf()
        {
            Uid	= uid,
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };
        
        var self2 = new FormulaSelf()
        {
            Uid	= uid,
            Number1 = 7,
            Number2 = 10,
            Operation = "sum"
        };
        
        var proxied = self.Presents<IRolePersistenceFormula>();
        var proxiedHalf = self2.Presents<IRolePersistenceFormula>();
        
        var repo = ServiceLocator.Get<IPersistedRoleRepository>();
        
        // Act
        await PersistRoleDummy.Play(proxied);
        await PersistRoleDummy.Play(proxiedHalf);
        repo.TryGet<FormulaSelf>(uid, out var persisted);
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(persisted.Number2.Value, Is.EqualTo(10));
            Assert.That(persisted.Number1.Value, Is.EqualTo(7));
            Assert.That(persisted.Operation, Is.EqualTo("sum"));
        });
    }

    #region Test Models
    
    public class Formula
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
        public string Uid { get; set; } = null!;
    }

    /// <summary>
    /// Incomplete object which can be presented as an IFormula
    /// </summary>
    public class FormulaIncomplete
    {
        public int Number1 { get; set; }
        public string Uid { get; set; } = null!;
    }

    #endregion
}