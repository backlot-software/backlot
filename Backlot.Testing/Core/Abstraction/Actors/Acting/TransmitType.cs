using System.Collections.Generic;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Testing.Defaults;
using Backlot.Testing.Shared.TestModels;
using NUnit.Framework;
// ReSharper disable SuspiciousTypeConversion.Global

namespace Backlot.Testing.Core.Abstraction.Actors.Acting;

public class TransmitType
{
    #region Backlot Test Environment Setup

    [SetUp]
    public void Setup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot());
    }

    #endregion
    
    /// <summary>
    /// Verifies transmitting by role type copies only fields supported by the destination role.
    /// </summary>
    [Test]
    public void TransmitType_APersistableRoleTransmittedToANonePersistableRole_OnlyFieldsFromTheDestinationTypeAreUsedInTheResult()
    {
        // Arrange
        var initial = new Formula()
        {
            Uid = "023d02600aea",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };
        
        var formula = initial.Presents<ITransmitTypeFormula>();

        // Act
        // An example when you do not have access to the typeof(INumberBase) f.e.
        var destination = formula.TransmitType(Backlot.Core.Loader.GetRoleByName("TransmitTypeNumberBase"));
        var actor = ((IProxiedRole)destination).Actor as IDictionary<string, object>;

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That((destination as ITransmitTypeNumberBase)?.Number1, Is.EqualTo(7));
            Assert.That((destination as ITransmitTypeNumberBase)?.Number2, Is.EqualTo(9));
            Assert.That(actor, Does.Not.ContainKey("Operation"));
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
    
    public interface ITransmitTypeNumberBase : IRole
    {
        int? Number1 { get; set; }
        int? Number2 { get; set; }
    }

    public interface ITransmitTypeFormula : ITransmitTypeNumberBase, IPersist
    {
        string? Operation { get; set; }
    }

    #endregion
}