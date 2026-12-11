using System;
using Backlot.Core;
using Backlot.Core.Json;

namespace Backlot.Testing.UseCases.RolePersistence.Roles;

public interface IRolePersistenceFormula : IPersist
{
    int? Number1 { get; set; }
    int? Number2 { get; set; }
    string? Operation { get; set; }
}

public interface IAnonymousActorFormula : IPersist
{
    int? Number1 { get; set; }
}

public class FormulaSelf : IRolePersistenceFormula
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