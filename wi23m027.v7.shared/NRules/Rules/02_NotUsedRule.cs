using NRules.Fluent.Dsl;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class NotUsedRule : Rule
{
    public override void Define()
    {
        UserModel user = null!;
        DateRange range = null!;
        IEnumerable<LoginActivity> logins = null!;

        When()
            .Match(() => user, u => u.AssignedLicenseClass.HasValue)
            .Match(() => range)
            .Query(() => logins, q => q
                .Match<LoginActivity>()
                .Where(a => a.UserId == user.Id && a.Timestamp >= range.Start && a.Timestamp <= range.End)
                .Collect()
            )
            .Having(() => logins.Count() == 0);

        Then()
            .Do(ctx => user.MarkUserWithNoLoginActivity(logins));
    }
}