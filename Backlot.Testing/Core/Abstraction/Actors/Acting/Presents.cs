using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using Autofac;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.Json;
using Backlot.Core.Security;
using Backlot.Core.Services;
using Backlot.Defaults.Instructing;
using Backlot.Testing.Core.Json.Json;
using Backlot.Testing.Defaults;
using Backlot.Testing.Defaults.Fakes;
using Backlot.Testing.Shared.Directors;
using Backlot.Testing.Shared.TestModels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
// ReSharper disable SuspiciousTypeConversion.Global

namespace Backlot.Testing.Core.Abstraction.Actors.Acting;

public class Presents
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

    private static void PermissionSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new PermissionDirector(
                    new FakeStorage(), config, b)));
    }

    private static void PersonSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new PersonDirector(
                    new FakeStorage(), config, b)));
    }
    
    private static void CardSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new CardDirector(
                    new FakeStorage(), config, b)));
    }
    
    private static void AliasSetup()
    {
        Initialize.BuildApp(builder =>
            builder.ConfigureBacklot(
                (config, b) => new PresentsAliasDirector(
                    new FakeStorage(), config, b)));
    }

    #endregion
    
    /// <summary>
    /// Verifies an expression engine derives a UID for an actor without one when its role is presented.
    /// </summary>
    [Test]
    public void Presents_WithActorNotHavingAUidAndARoleAliasReferringToAnExpressionEngine_UidIsCalculatedBasedOnExpressionEngine()
    {
        // Arrange
        AliasSetup();
        
        var actor = JObject.FromObject(new
        {
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
            Name = "sumexample",
            FormulaId = "12",
        });

        // Act
        var role = actor.Presents<IPresentsFormulaWithUidExpression>();
        
        // Assert
        Assert.That(role.Uid, Is.EqualTo("12_sumexample!"));
    }
    
    /// <summary>
    /// Verifies one actor can be presented as different roles, each exposed through a proxy with accessible properties.
    /// </summary>
    [Test]
    public void Presents_OneActorPresentedTwiceAsDifferentRoles_ActsAsAnIJProxy()
    {
        //NOTE: casting back from a none proxied role is not possible (except when it is a self)
        //NOTE: However when proxied, a role has it's actor inside which can be casted to the original, see; Intercepting_WithTypedActor_ActorAndProxiedValuesAreInSync

        // Arrange
        DefaultSetup();
        
        var initial = new FormulaWithUid()
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };

        // Act
        var formula = initial.Presents<IPresentsFormula>();
        var persisted = initial.Presents<IPersist>();

        // Assert
        Assert.Multiple(() =>
        {
            // Always handled with a JsonInterceptor and therefor a IJProxy/
            Assert.That(formula, Is.InstanceOf<IJProxy>());
            Assert.That(persisted, Is.InstanceOf<IJProxy>());

            //when presenting the role, the role properties are accessible.
            Assert.That(formula.Number1, Is.EqualTo(7));
            Assert.That(persisted.Uid, Is.EqualTo(formula.Uid));
        });
    }
    
    /// <summary>
    /// Verifies a dictionary key aliased to the UID property supplies the presented person's UID.
    /// </summary>
    [Test]
    public void Presents_DictionaryActorWithNoneMatchingUid_NotMatchingUidIsResolvedFromAlias()
    {
        // Arrange
        PersonSetup();
        
        var dictionary = new Dictionary<string, object>
        {
            { "BSN AN", "12355" },
            { "Name", "Jeroen" }
        };
        
        // Act
        var person = dictionary.Presents<IPerson>();
        
        // Assert
        Assert.That(person.Uid, Is.EqualTo("12355"));
    }
    
    /// <summary>
    /// Verifies actor property values are converted to the property types declared by the presented role.
    /// </summary>
    [Test]
    public void Presents_TypedActorWithDifferentPropertyTypes_DifferentTypesAreConvertedToWhatTheRoleDefines()
    {
        // Arrange
        DefaultSetup();
        
        var origin = new Formula()
        {
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
        };

        // Act
        var role = origin.Presents<IFormulaTypeChanged>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(role.Number1, Is.EqualTo("7"));
            Assert.That(role.Number2, Is.EqualTo("9"));
        });
    }
    
    /// <summary>
    /// Verifies an anonymous actor is proxied while retaining its actor and exposing role properties.
    /// </summary>
    [Test]
    public void Presents_AnonymousActor_ReturnsProxyWithAccessibleProperties()
    {
        // Arrange
        DefaultSetup();
        
        var initial = new
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum"
        };

        // Act
        var formula = initial.Presents<IPresentsFormula>();

        // Assert
        Assert.Multiple(() =>
        {
            //the proxies are not of the same type as the actor, they present the role;
            Assert.That(formula is IProxiedRole);

            //the underlying actor is of the original type.
            Assert.That(((IProxiedRole)formula).Actor, Is.Not.Null);

            //when presenting the role, the role properties are accessible.
            Assert.That(formula.Number1, Is.EqualTo(7));
        });
    }
    
    /// <summary>
    /// Verifies a supplied JSON UID is preserved when the external card code is absent.
    /// </summary>
    [Test]
    public void Presents_WithJSONObjectsGettingUidFromDifferentSources_WhenUidIsFilledUidIsPreserved()
    {
        // Arrange
        DefaultSetup();
        
        // When created from the UI an item is created a custom generated Uid is used (no connection with the remote system yet).
        var newItem = JObject.FromObject(new
        {
            Uid = "8a89ca8f03db4f80a846d2e0d4b5d3cb",
            CustomerName = "Ferrari"
        });

        // Act
        var role = newItem.Presents<ICard>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(role.Uid, Is.EqualTo("8a89ca8f03db4f80a846d2e0d4b5d3cb"));
            Assert.That(role.CardCode, Is.Null);
        });
    }
    
    /// <summary>
    /// Verifies a card code from a JSON actor is used as the card role's UID.
    /// </summary>
    [Test]
    public void Presents_WithJSONObjectsGettingUidFromDifferentSources_WhenCardCodeIsFilledUidIsCardCode()
    {
        // Arrange
        CardSetup();
        
        // When returned from the remote api the unique identifier of the external system is returned (CardCode in this case).
        var existingItem = JObject.FromObject(new
        {
            CardCode = "C001",
            CustomerName = "Ferrari"
        });

        // Act
        var role = existingItem.Presents<ICard>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(role.Uid, Is.EqualTo("C001"));
            Assert.That(role.CardCode, Is.EqualTo(role.Uid));
        });
    }
    
    /// <summary>
    /// Verifies a property with an aliased name on an anonymous actor maps to the role property.
    /// </summary>
    [Test]
    public void Presents_AnonymousActorWithNotDirectMatchingPropertyName_NotDirectMatchingPropertyNameIsCorrectedByAlias()
    {
        // Arrange
        AliasSetup();
        
        var origin = new
        {
            Operatie = "sum",
        };
        
        // Act
        var role = origin.Presents<IPresentsFormulaWithOperationAlias>();

        // Assert
        Assert.That(role.Operation, Is.EqualTo("sum"));
    }

    /// <summary>
    /// Verifies a dictionary entry with an aliased name maps to the corresponding role property.
    /// </summary>
    [Test]
    public void
        Presents_DictionaryActorWithNotDirectMatchingPropertyName_NotDirectMatchingPropertyNameIsCorrectedByAlias()
    {
        // Arrange
        AliasSetup();
        
        var origin = new Dictionary<string, object>
        {
            ["Operatie"] = "sum"
        };

        // Act
        var role = origin.Presents<IPresentsFormulaWithOperationAlias>();

        // Assert
        Assert.That(role.Operation, Is.EqualTo("sum"));
    }

    /// <summary>
    /// Verifies an ExpandoObject property with an aliased name maps to the corresponding role property.
    /// </summary>
    [Test]
    public void Presents_ExpandoObjectActorWithNotDirectMatchingPropertyName_NotDirectMatchingPropertyNameIsCorrectedByAlias()
    {
        // Arrange
        AliasSetup();
        
        dynamic origin = new ExpandoObject();

        origin.Operatie = "sum";
        
        // Act
        var role = Backlot.Core.Abstraction.Actors.Acting.Presents<IPresentsFormulaWithOperationAlias>(origin);

        // Assert
        Assert.That(role.Operation, Is.EqualTo("sum"));
    }
    
    /// <summary>
    /// Verifies an aliased property in nested JSON role data is used when presenting the parent role.
    /// </summary>
    [Test]
    public void Presents_WithJSONNestedRoleActorWhichNeedsAliassing_AliasValueIsUsedForRoleProperty()
    {
        // Arrange
        AliasSetup();
        
        var origin = JObject.FromObject(new
        {
            Uid = "5DEB1636",
            Formulas = new [] { 
                new {
                    Number1 = 7,
                    Number2 = 9,
                    Op = "sum" // alias for Operation.
                },
                new {
                    Number1 = 17,
                    Number2 = 19,
                    Op = "sum"
                }
            }
        });
        
        // Act
        var role = origin.Presents<IPresentsFormulaGroup>();

        // Assert
        Assert.That(role.Formulas.First().Operation, Is.EqualTo("sum")); // "Op" alias is used for "Operation" value.
    }
    
    /// <summary>
    /// Verifies an actor's permission field is ignored and the role receives the default permission.
    /// </summary>
    [Test]
    public void Presents_TypedObjectWithItsOwnPermissionProperty_PermissionPropertyIsIgnoredAndDefaultIsUsed()
    {
        // Arrange
        PermissionSetup();
        
        var typed = new FormulaPermission
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
            __Permission = "m::0" //try to overwrite backlot permissions
        };
        
        // Act
        var role = typed.Presents<IPresentsPermissionRole>();

        // Assert
        Assert.Multiple(() =>
        {
            //because permission is not set via backlot, the default permission is returned. The Actor Interceptor does protect reading the origin permission and turns the actor value into null
            Assert.That(role.Permission(), Is.EqualTo(Permission.Create(PermissionLevel.ReadWriteExecute)), $"{nameof(PermissionLevel.ReadWriteExecute)} is default for IPermissionized roles.");
            Assert.That((role as IJProxy)?.JActor["__Permission"], Is.Null, $"Actor.{nameof(IPermission.__Permission)} is removed.");
        });
    }
    
    /// <summary>
    /// Verifies an anonymous actor's permission field is ignored and the role receives the default permission.
    /// </summary>
    [Test]
    public void Presents_AnonymousObjectWithItsOwnPermissionProperty_PermissionPropertyIsIgnoredAndDefaultIsUsed()
    {
        // Arrange
        PermissionSetup();
        
        var anonymousObject = new
        {
            Uid = "023d02600ded",
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
            __Permission = "m::0" //try to overwrite backlot permissions
        };
        
        // Act
        var role = anonymousObject.Presents<IPresentsPermissionRole>();
        var per = (role as IJProxy)?.JActor[nameof(IPermission.__Permission)];

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(role, Is.InstanceOf<IJProxy>()); // when presented an anonymous object is turned into a IJProxy.
            Assert.That(per, Is.Null); // permission value used in the "converted json" origin.
            Assert.That(role.Permission().ToString(), Is.EqualTo("m::7")); // default permission is set.
        });
    }

    #region Fixture Specific Custom Directors
    
    private class PersonDirector(
        IFileSystem fileSystem,
        IConfigurationManager configuration,
        ContainerBuilder builder)
        : FakeDefaultDirector(fileSystem, configuration, builder)
    {
        public override void Incept()
        {
            AssignInstructorFor<IPerson>(Instructors.AliasInitializer);
        }
    }
    
    private class CardDirector(
        IFileSystem fileSystem,
        IConfigurationManager configuration,
        ContainerBuilder builder)
        : FakeDefaultDirector(fileSystem, configuration, builder)
    {
        public override void Incept()
        {
            AssignInstructorFor<ICard>(CardInitialization.Initialize);
        }
    }
    
    private class PresentsAliasDirector(
        IFileSystem fileSystem,
        IConfigurationManager configuration,
        ContainerBuilder builder)
        : FakeDefaultDirector(fileSystem, configuration, builder)
    {
        public override void Incept()
        {
            AssignExpressionEngineFor<string, MustachExpressionEngine>();
            AssignInstructorFor<IPresentsFormulaWithOperationAlias>(Instructors.AliasInitializer);
            AssignInstructorFor<IPresentsFormulaWithUidExpression>(Instructors.AliasInitializer);
            AssignInstructorFor<IPermission>(PermissionInitialization.AllAccessInitialization); 
        }
    }
    
    #endregion

    #region Test Models
    
    public class FormulaWithUid
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
        public string Uid { get; set; } = null!;
    }
    
    public class Formula
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
    }

    public interface ICard : IPersist
    {
        string? CardCode { get; set; }
    }

    /// <summary>
    /// Initialize card uid when not "mapped"
    /// </summary>
    public static class CardInitialization
    {
        public static ICard Initialize(ICard card, object actor)
        {
            if (card is IProxiedRole proxy && !string.IsNullOrWhiteSpace(card.CardCode))
            {
                proxy.Referrers = () => new Dictionary<string, string>
                {
                    {nameof(ICard.Uid), nameof(ICard.CardCode)},
                };
            }
        
            // no need to check uid for other type of objects, because it's a required property


            return card;
        }
    }
    
    [FieldInfoAlias(nameof(Uid), ["BSN AN"])]
    public interface IPerson : IPersist
    {
    }
    
    public class FormulaPermission
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }

        public string Uid { get; set; } = null!;
    
        public string __Permission { get; set; }
    }
    
    public interface IPresentsFormula : IPersist
    {
        int? Number1 { get; set; }
    }
    
    [FieldInfoAlias(nameof(Uid), ["m:{{FormulaId}}_{{Name}}!"])]
    public interface IPresentsFormulaWithUidExpression : IPersist
    {
    }
    
    public interface IPresentsFormulaWithOperationAlias : IPersist
    {
        [Alias(["Op", "Operatie"])]
        string? Operation { get; set; }
    }
    
    public interface IPresentsFormulaGroup : IPersist
    {
        IEnumerable<IPresentsFormulaWithOperationAlias> Formulas { get; set; }
    }
    
    public interface IPresentsPermissionRole : IPermission
    {
    }
    
    /// <summary>
    /// As IFormula but types of the number1 and number2 property are changed.
    /// </summary>
    public interface IFormulaTypeChanged : IPersist
    {
        string Number1 { get; set; }
        string Number2 { get; set; }
    }

    #endregion
    
}