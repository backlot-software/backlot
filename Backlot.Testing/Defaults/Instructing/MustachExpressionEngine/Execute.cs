using System.Collections.Generic;
using Backlot.Testing.Shared.TestModels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Backlot.Testing.Defaults.Instructing.MustachExpressionEngine;

public class Execute
{
    #region Backlot Test Environment Setup

    private Backlot.Defaults.Instructing.MustachExpressionEngine _expressionEngine;
    
    [SetUp]
    public void Setup()
    {
        _expressionEngine = new Backlot.Defaults.Instructing.MustachExpressionEngine();
    }

    #endregion
    
    /// <summary>
    /// Verifies a Mustache expression resolves property values from a typed actor.
    /// </summary>
    [Test]
    public void Execute_WithTypedActor_CalculatedValue()
    {
        // Arrange
        const string expression = "{{Number1}}_{{Number2}}_{{Operation}}_{{Uid}}";
        
        var actor = new Formula()
        {
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
            Uid = "023d02600ded"
        };
        
        // Act
        var value = _expressionEngine.Execute(expression, actor);
        
        // Assert
        Assert.That(value, Is.EqualTo("7_9_sum_023d02600ded"));
    }
    
    /// <summary>
    /// Verifies a Mustache expression resolves property values from a JSON actor.
    /// </summary>
    [Test]
    public void Execute_WithJSONActor_CalculatedValue()
    {
        // Arrange
        const string expression = "{{Number1}}_{{Number2}}_{{Operation}}_{{Uid}}";

        var actor = JObject.FromObject(new
        {
            Number1 = 7,
            Number2 = 9,
            Operation = "sum",
            Uid = "023d02600ded"
        });
        
        // Act
        var value = _expressionEngine.Execute(expression, actor);
        
        // Assert
        Assert.That(value, Is.EqualTo("7_9_sum_023d02600ded"));
    }
    
    /// <summary>
    /// Verifies a Mustache expression resolves values from a dictionary actor.
    /// </summary>
    [Test]
    public void Execute_WithDictionaryActor_CalculatedValue()
    {
        // Arrange
        const string expression = "{{Number1}}_{{Number2}}_{{Operation}}_{{Uid}}";
        
        var actor = new Dictionary<string, object>
        {
            { "Number1", 7 },
            { "Number2", 9 },
            { "Operation", "sum" },
            { "Uid", "023d02600ded" }
        };
        
        // Act
        var value = _expressionEngine.Execute(expression, actor);
        
        // Assert
        Assert.That(value, Is.EqualTo("7_9_sum_023d02600ded"));
    }
    
    #region Test Models

    public class Formula
    {
        public string Operation { get; set; } = null!;
        public int? Number1 { get; set; }
        public int? Number2 { get; set; }
        public string Uid { get; set; } = null!;
    }

    #endregion
    
}