using NRules.Fluent.Dsl;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class RecommendDowngradeRule : Rule
{
    public override void Define()
    {
        UserModel user = default!;

        When()
    .Match(() => user, t => t.AssignedLicenseClass != null && t.RecommendedLicenseClass != null && (int)t.AssignedLicenseClass.Value > (int)t.RecommendedLicenseClass.Value);

        Then()
    .Do(ctx => user.SetDowngradeRecommendation());
    }
}