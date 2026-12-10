using System;
using Autofac;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.Abstraction.Roles;
using Backlot.Testing.Defaults;
using Backlot.Testing.Defaults.Fakes;
using Backlot.Testing.Shared.Directors;
using Backlot.Testing.Shared.TestModels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
// ReSharper disable SuspiciousTypeConversion.Global

namespace Backlot.Testing.Core.Abstraction.Roles.RoleExtensions;

/// <summary>
/// Tests to verify if checksum calculation for roles (and or merged roles) works correctly
/// Checksums can be used to check role object equality
/// </summary>
public class GetChecksum
{
    # region Backlot Test Environment Setup
    
    [SetUp]
    public void Setup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new PermissionDirector(
                    new FakeStorage(), config, b),
                configureContainer: b =>
            {
                b.Register(_ => new ChecksumBuilder(System.Security.Cryptography.MD5.Create().ComputeHash))
                    .As<IChecksumBuilder>();
            }));
    }
    
    # endregion
    
    /// <summary>
    /// Verifies self roles with identical property values produce the same checksum.
    /// </summary>
    [Test]
    public void GetChecksum_SelfRolesWithTheSamePropertyValues_ReturnsSameChecksum()
    {
        //A self object is an object implementing a role interface itself. 
        
        // Arrange
        var origin = new FormulaSelf()
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        }.Presents<IChecksumFormula>(); 
        
        var theSame = new FormulaSelf()
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        }.Presents<IChecksumFormula>(); 
        
        // Act
        var chkOrigin = origin.GetChecksum();
        var chkMergedTheSame = theSame.GetChecksum();

        // Assert
        Assert.That(chkOrigin, Is.EqualTo(chkMergedTheSame));
    }
    
    /// <summary>
    /// Verifies self roles with different property values produce different checksums.
    /// </summary>
    [Test]
    public void GetChecksum_SelfRolesWithDifferentPropertyValues_ReturnsDifferentChecksum()
    {
        //A self object is an object implementing a role interface itself. 
        
        // Arrange
        var origin = new FormulaSelf()
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        }.Presents<IChecksumFormula>(); 
        
        var notTheSame = new FormulaSelf()
        {
            Uid = "f5d3c5aa",
            Number2 = 9,
        }.Presents<IChecksumFormula>(); 
        
        // Act
        var chkOrigin = origin.GetChecksum();
        var chkNotTheSame = notTheSame.GetChecksum();

        // Assert
        Assert.That(chkOrigin,  Is.Not.EqualTo(chkNotTheSame));
    }
    
    /// <summary>
    /// Verifies merging matching JSON role data produces the same checksum as the complete role.
    /// </summary>
    [Test]
    public void GetChecksum_MergedJsonActorsWithTheSamePropertyValues_ReturnSameChecksum()
    {
        // Arrange
        var jOrigin = JObject.FromObject(new
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        });
        
        var jTheSame = JObject.FromObject(new
        {
            Uid = "f5d3c5aa",
            Number2 = 10,
        });

        var origin = jOrigin.Presents<IPersist>(); //works even when presenting as another role.
        var theSame = jTheSame.Presents<IChecksumFormula>();
        
        // Act
        var chkOrigin = origin.GetChecksum();
        ((IProxiedRole)theSame).Interceptor.CombineActor(origin as IProxiedRole);
        var chkMergedTheSame = theSame.GetChecksum();

        // Assert
        Assert.That(chkOrigin, Is.EqualTo(chkMergedTheSame));
    }
    
    /// <summary>
    /// Verifies merging JSON role data with different property values produces a different checksum.
    /// </summary>
    [Test]
    public void GetChecksum_MergedJsonActorsWithDifferentPropertyValues_ReturnsDifferentChecksum()
    {
        // Arrange
        var jOrigin = JObject.FromObject(new
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        });
        
        var jUpdate = JObject.FromObject(new
        {
            Uid = "f5d3c5aa",
            Number2 = 9,
        });

        var origin = jOrigin.Presents<IPersist>(); //works even when presenting as another role.
        var update = jUpdate.Presents<IChecksumFormula>();
        
        // Act
        var chkOrigin = origin.GetChecksum();
        ((IProxiedRole)update).Interceptor.CombineActor(origin as IProxiedRole);
        var chkUpdate = update.GetChecksum();

        // Assert
        Assert.That(chkOrigin, Is.Not.EqualTo(chkUpdate));
    }
    
    /// <summary>
    /// Verifies typed actors with identical property values produce the same checksum across presented roles.
    /// </summary>
    [Test]
    public void GetChecksum_TypedActorRoleWithTheSamePropertyValues_ReturnsSameChecksum()
    {
        // Arrange
        var fOrigin = new Formula
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        };
        
        var fTheSame = new Formula
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        };

        var origin = fOrigin.Presents<IPersist>(); //works even when presenting as another role.
        var theSame = fTheSame.Presents<IChecksumFormula>();

        // Act
        var chkOrigin = origin.GetChecksum();
        var chkMergedTheSame = theSame.GetChecksum();

        // Assert
        Assert.That(chkOrigin, Is.EqualTo(chkMergedTheSame));
    }
    
    /// <summary>
    /// Verifies typed actors with different property values produce different checksums.
    /// </summary>
    [Test]
    public void GetChecksum_TypedActorRoleWithDifferentPropertyValues_ReturnsDifferentChecksum()
    {
        // Arrange
        var forigin = new Formula
        {
            Uid = "f5d3c5aa",
            Number1 = 12,
            Number2 = 10,
            Operation = "sum"
        };
        
        var fNotTheSame = new Formula
        {
            Uid = "f5d3c5aa",
            Number2 = 9,
        };

        var origin = forigin.Presents<IPersist>(); //works even when presenting as another role.
        var notTheSame = fNotTheSame.Presents<IChecksumFormula>();

        //Act
        var chkOrigin = origin.GetChecksum();
        var chkNotTheSame = notTheSame.GetChecksum();
        
        // Assert
        Assert.That(chkOrigin, Is.Not.EqualTo(chkNotTheSame));
    }
    
    #region Test Models

    public class Formula
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
        public string Uid { get; set; } = null!;
    }

    public interface IChecksumFormula : IPersist
    {
        string? Operation { get; set; }
        int? Number1 { get; set; }
        int? Number2 { get; set; }
    }
    
    public class FormulaSelf : IChecksumFormula
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
        public string Name => "Example which is a role it self";
        public DateTimeOffset? LastModified {get;set;}
        public string Uid { get; set; } = null!;
        // make sure "m::7 is returned when permission is not filled in
        string? IPermission.__Permission { get; set; }
    }

    #endregion
}