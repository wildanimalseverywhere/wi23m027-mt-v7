using NRules.Fluent.Dsl;
using NRules.RuleModel;
using wi23m027.v7.shared.nrules.Models;

public class RecommendTeamLicenseRule : Rule
{
    public override void Define()
    {
        UserModel user = default!;

        When()
            .Match<UserModel>(() => user, u =>
                u.LicenseLoad != null &&
                u.LicenseLoad.ContainsKey((UserLicenseClass?)UserLicenseClass.TEAM) &&
                u.LicenseLoad[(UserLicenseClass?)UserLicenseClass.TEAM] >= 0 &&
                (!u.LicenseLoad.ContainsKey((UserLicenseClass?)UserLicenseClass.ENTERPRISE) ||
                 u.LicenseLoad[(UserLicenseClass?)UserLicenseClass.ENTERPRISE] == 0)
                && u.RecommendedLicenseClass == null);

        Then()
            .Do(ctx => RecommendTeamLicense(ctx,user));
    }
    public static void RecommendTeamLicense(IContext ctx, UserModel user)
    {
        user.SetRecommendedLicenseClass(UserLicenseClass.TEAM);
        ctx.Update(user);

    }
}