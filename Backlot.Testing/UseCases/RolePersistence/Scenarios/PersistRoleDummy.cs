using Backlot.Core.Abstraction.Scenarios;
using Backlot.Testing.UseCases.RolePersistence.Roles;

namespace Backlot.Testing.UseCases.RolePersistence.Scenarios;

public class PersistRoleDummy : Scenario<PersistRoleDummy, IRolePersistenceFormula, object>
{
    public PersistRoleDummy(IRolePersistenceFormula role) : base(role)
    {
    }

    protected override object Exec()
    {
        return Role.Name;
    }
}