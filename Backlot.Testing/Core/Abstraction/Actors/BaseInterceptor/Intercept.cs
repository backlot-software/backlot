using System.Collections.Generic;
using System.Linq;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.Json;
using Backlot.Testing.Defaults;
using Backlot.Testing.Defaults.Fakes;
using Backlot.Testing.Shared.Directors;
using Backlot.Testing.Shared.TestModels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
// ReSharper disable SuspiciousTypeConversion.Global

namespace Backlot.Testing.Core.Abstraction.Actors.BaseInterceptor;

/// <summary>
/// Test to check if intercepting using the backlot interceptors works correctly.
/// </summary>
public class Intercept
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
    
    private static void AliasSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new AliasDirector(
                    new FakeStorage(), config, b)));
    }

    #endregion

    /// <summary>
    /// Verifies changes to a role backed by JSON are reflected in its proxy actor, not the original JSON.
    /// </summary>
    [Test]
    public void Intercept_WithJSONActor_ActorAndProxiedValuesAreInSync()
    {
        // Arrange
        DefaultSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        });
        
        var role = origin.Presents<IFormula>();
        var jProxy = (IJProxy)role;

        var initialActorValue = jProxy.JActor["Number1"]?.Value<int?>();
        var initialRoleValue = role.Number1;

        // Act
        role.Number1 = 8;
        
        // because JSON origins do work as a cloned JSON container the original object is not updated, however the "cloned" Origin is.
        // with JSON objects the role and the "origin"/Actor are updated, the original object is not updated, because it is deepcloned
        // JSON objects do work "by 'value'".
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(initialActorValue, Is.EqualTo(7));
            Assert.That(initialRoleValue, Is.EqualTo(7));
        
            Assert.That(role.Number1, Is.EqualTo(8));
            Assert.That(jProxy.JActor["Number1"]?.Value<int?>(), Is.EqualTo(8)); 
            
            Assert.That(origin["Number1"]?.Value<int?>(), Is.Not.EqualTo(8), "JsonInterception does work with DeepCloned objects");
        });
    }
    
    /// <summary>
    /// Verifies changes to a nested role backed by JSON are reflected in the proxy actor, not the original JSON.
    /// </summary>
    [Test]
    public void Intercept_WithJSONNestedRoleACTOR_ActorAndProxiedValuesAreInSync()
    {
        // Arrange
        DefaultSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "5DEB1636",
            Formulas = new [] { 
                new {
                    Number1 = 7,
                    Number2 = 9,
                    Operation = "sum"
                },
                new {
                    Number1 = 17,
                    Number2 = 19,
                    Operation = "sum"
                }
            }
        });
        
        var role = origin.Presents<IFormulaGroup>();
        var jProxy = (IJProxy)role;

        var initialActorValue = jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>();
        var initialRoleValue = role.Formulas.First().Number1;
        
        // Act
        role.Formulas.First().Number1 = 8;
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(initialActorValue, Is.EqualTo(7));
            Assert.That(initialRoleValue, Is.EqualTo(7));
            
            Assert.That(jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.EqualTo(8));
            Assert.That(role.Formulas.First().Number1, Is.EqualTo(8));
            
            Assert.That(origin["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.Not.EqualTo(8));
        });
    }
    
    /// <summary>
    /// Verifies changes to a nested typed actor backed by JSON stay synchronized with the proxy actor.
    /// </summary>
    [Test]
    public void Intercept_WithJSONNestedTypedACTOR_ActorAndProxiedValuesAreInSync()
    {
        // Arrange
        DefaultSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "5DEB1636",
            Formulas = new [] { 
                new {
                    Number1 = 7,
                    Number2 = 9,
                    Operation = "sum"
                },
                new {
                    Number1 = 17,
                    Number2 = 19,
                    Operation = "sum"
                }
            }
        });
        
        var role = origin.Presents<IFormulaGroupTyped>();
        var jProxy = (IJProxy)role;

        var initialActorValue = jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>();
        var initialRoleValue = role.Formulas.First().Number1;

        // Act
        role.Formulas.First().Number1 = 8;

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(initialActorValue, Is.EqualTo(7));
            Assert.That(initialRoleValue, Is.EqualTo(7));
        
            Assert.That(jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.EqualTo(8));
            Assert.That(role.Formulas.First().Number1, Is.EqualTo(8));
            
            Assert.That(origin["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.Not.EqualTo(8));
        });
    }
    
    /// <summary>
    /// Verifies changes to a nested self actor backed by JSON stay synchronized with the proxy actor.
    /// </summary>
    [Test]
    public void Intercept_WithJSONNestedSelfActor_ActorAndProxiedValuesAreInSync()
    {
        // Arrange
        DefaultSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "5DEB1636",
            Formulas = new [] { 
                new {
                    Number1 = 7,
                    Number2 = 9,
                    Operation = "sum"
                },
                new {
                    Number1 = 17,
                    Number2 = 19,
                    Operation = "sum"
                }
            }
        });
        
        var role = origin.Presents<IFormulaGroupSelf>();
        var jProxy = (IJProxy)role;

        var initialActorValue = jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>();
        var initialRoleValue = role.Formulas.First().Number1;

        // Act
        role.Formulas.First().Number1 = 8;

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(initialActorValue, Is.EqualTo(7));
            Assert.That(initialRoleValue, Is.EqualTo(7));
        
            Assert.That(jProxy.JActor["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.EqualTo(8));
            Assert.That(role.Formulas.First().Number1, Is.EqualTo(8));
            
            Assert.That(origin["Formulas"]?[0]?["Number1"]?.Value<int?>(), Is.Not.EqualTo(8));
        });
    }
    
    /// <summary>
    /// Verifies writes through aliased role properties update the proxy actor while leaving the source JSON unchanged.
    /// </summary>
    [Test]
    public void Intercept_WithJSONActorUsingAliasses_AliasIsUpdatedInRoleAndDeepClonedOrigin()
    {
        // Arrange
        AliasSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Op = "sum"
        });
        
        var role = origin.Presents<IFormula>();
        var jProxy = (IJProxy)role;

        // Act
        role.Operation = "new";
        role.Number3 = 99;
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(role.Operation, Is.EqualTo("new"));
            Assert.That(jProxy.JActor["Op"]?.Value<string?>(), Is.EqualTo("new"));
            Assert.That(origin["Op"]?.Value<string?>(), Is.Not.EqualTo("new"), "JsonInterception does work with DeepCloned objects");
            Assert.That(role.Number3, Is.EqualTo(99));
        });
    }

    #region Test Models
    
    public class Formula
    {
        public int? Number1 { get; set; }
    }

    public interface IFormulaGroupTyped : IPersist
    {
        IEnumerable<Formula> Formulas { get; set; }
    }

    public interface IFormulaGroupSelf : IPersist
    {
        IEnumerable<FormulaSelf> Formulas { get; set; }
    }

    #endregion
}