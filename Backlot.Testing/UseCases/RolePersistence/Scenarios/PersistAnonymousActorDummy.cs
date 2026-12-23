using Backlot.Core.Abstraction.Scenarios;
using Backlot.Testing.UseCases.RolePersistence.Roles;

namespace Backlot.Testing.UseCases.RolePersistence.Scenarios;

public class PersistAnonymousActorDummy : Scenario<PersistAnonymousActorDummy, IAnonymousActorFormula, object>
{
    public PersistAnonymousActorDummy(IAnonymousActorFormula role)
        : base(role)
    {
    }

    protected override object Exec()
    {
        return Role.Name;
    }
}