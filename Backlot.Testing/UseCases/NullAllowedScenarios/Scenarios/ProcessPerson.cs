using Backlot.Core.Abstraction.Scenarios;
using Backlot.Core.Security;

namespace Backlot.Testing.UseCases.NullAllowedScenarios.Scenarios;

[Scenario(typeof(ProcessWithNullAllowed), access: [Access.Open])]
public class ProcessWithNullAllowed : Scenario<ProcessWithNullAllowed, OptionalRoleScenario.ICustomerCard, bool>
{
    private readonly OptionalRoleScenario.ICardPerson _cart;


    public ProcessWithNullAllowed(OptionalRoleScenario.ICustomerCard role, [NullAllowed] OptionalRoleScenario.ICardPerson cart) : base(role)
    {
        _cart = cart;
    }

    protected override bool Exec()
    {
        return true;
    }
}

[Scenario(typeof(ProcessWithoutNullAllowed), access: [Access.Open])]
public class ProcessWithoutNullAllowed : Scenario<ProcessWithoutNullAllowed, OptionalRoleScenario.ICustomerCard, bool>
{
    private readonly OptionalRoleScenario.ICardPerson _cart;


    public ProcessWithoutNullAllowed(OptionalRoleScenario.ICustomerCard role, OptionalRoleScenario.ICardPerson cart) : base(role)
    {
        _cart = cart;
    }

    protected override bool Exec()
    {
        return true;
    }
}

[Scenario(typeof(ProcessWithoutNullAllowedPersistedRelation), access: [Access.Open])]
public class ProcessWithoutNullAllowedPersistedRelation : Scenario<ProcessWithoutNullAllowedPersistedRelation, OptionalRoleScenario.ICustomerCard, bool>
{
    private readonly OptionalRoleScenario.ICardPerson _cart;


    public ProcessWithoutNullAllowedPersistedRelation(OptionalRoleScenario.ICustomerCard role, OptionalRoleScenario.IPersistedCardPerson cart) : base(role)
    {
        _cart = cart;
    }

    protected override bool Exec()
    {
        return true;
    }
}
