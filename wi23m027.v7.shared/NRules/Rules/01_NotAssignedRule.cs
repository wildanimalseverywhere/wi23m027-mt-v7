using NRules.Fluent.Dsl;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class NotAssignedRule : Rule
{
    public override void Define()
    {
        LicenseModel license = default!;

        When()
            .Match(() => license, q => q.AssignedUser == null);

        Then()
            .Do(ctx => license.MarkLicenseAsNotUsed());
    }
}