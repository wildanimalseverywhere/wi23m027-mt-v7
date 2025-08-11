using NRules.Fluent.Dsl;
using NRules.RuleModel;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class AssignLicenseRule : Rule
{
    public override void Define()
    {
        UserModel user = null!;
        ApplicationActivity activity = null!;
        wi23m027.v7.shared.nrules.Models.FunctionMapping functionMapping = null!;

        When()
            .Match(() => user)
            .Match(() => activity,
                a => a.UserId == user.Id &&
                     a.RequiredLicenseClass == null
                     && a.RequiredLicenseClass.HasValue == false)
            .Match(() => functionMapping,
                m => m.Id == activity.FunctionId);

        Then()
            .Do(ctx => SetRequiredLicenseClass(activity, functionMapping.RequiredLicenseClass, ctx));
    }

    public static void SetRequiredLicenseClass(ApplicationActivity activity, UserLicenseClass licenseClass, IContext ctx)
    {
        activity.SetRequiredLicenseClass(licenseClass);
        ctx.Update(activity);

    }
}