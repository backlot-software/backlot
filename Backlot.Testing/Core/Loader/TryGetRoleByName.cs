using System;
using Backlot.Core;
using Backlot.Testing.Shared.TestModels;
using NUnit.Framework;

namespace Backlot.Testing.Core.Loader;

public class TryGetRoleByName
{
    /// <summary>
    /// Verifies valid role names resolve case-insensitively, with or without the leading I.
    /// </summary>
    [TestCase ("InterfaceStartingWithIRole", typeof(IInterfaceStartingWithIRole))]
    [TestCase ("interfacestartingwithirole", typeof(IInterfaceStartingWithIRole))]
    [TestCase ("INTERFACESTARTINGWITHIROLE", typeof(IInterfaceStartingWithIRole))]
    [TestCase ("IInterfaceStartingWithIRole", typeof(IInterfaceStartingWithIRole))]
    [TestCase("TestRole", typeof(ITestRole))]
    [TestCase("testrole", typeof(ITestRole))]
    [TestCase("TESTROLE", typeof(ITestRole))]
    [TestCase("ITestRole", typeof(ITestRole))]
    public void TryGetRoleByName_ValidRoleName_ReturnsTrueAndExpectedType(string roleName, Type expectedType)
    {
        // Act
        var correctTypeFound = Backlot.Core.Loader.TryGetRoleByName(roleName, out var actualType);
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(correctTypeFound, Is.True);
            Assert.That(actualType, Is.EqualTo(expectedType));
        });
    }
    
    /// <summary>
    /// Verifies unknown or non-role names return false and a null type.
    /// </summary>
    [TestCase ("RoleThatDoesNotExist")]
    [TestCase ("nterfaceStartingWithI")]
    [TestCase ("TestSelfRole")]
    
    public void TryGetRoleByName_UnknownRoleName_ReturnsFalseAndNullType(string roleName)
    {
        // Act
        var correctTypeFound = Backlot.Core.Loader.TryGetRoleByName(roleName, out var actualType);
        
        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(correctTypeFound, Is.False);
            Assert.That(actualType, Is.Null);
        });
    }

    #region Test Models

    public interface ITestRole : IRole 
    {
    }
    
    public interface IInterfaceStartingWithIRole : IRole
    {
    }
    
    public class TestSelfRole : ITestRole
    {
    }

    #endregion
}