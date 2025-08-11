using NRules.Fluent.Dsl;
using NRules.RuleModel;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class RecommendEnterpriseLicenseRule : Rule
{
    public override void Define()
    {
        UserModel user = default!;

        When()
            .Match<UserModel>(() => user, u => u.LicenseLoad != null
                && u.LicenseLoad.ContainsKey((UserLicenseClass?)UserLicenseClass.ENTERPRISE)
                && u.LicenseLoad[(UserLicenseClass?)UserLicenseClass.ENTERPRISE] > 0
                && u.RecommendedLicenseClass == null);

        Then()
            .Do(ctx => RecommendEnterpriseLicense(ctx, user));
    }

    public static void RecommendEnterpriseLicense(IContext ctx, UserModel user)
    {
        user.SetRecommendedLicenseClass(UserLicenseClass.ENTERPRISE);
        ctx.Update(user);
    }
}
