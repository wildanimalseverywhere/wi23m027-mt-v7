using NRules.Fluent.Dsl;
using NRules.RuleModel;
using System.ComponentModel;
using wi23m027.v7.shared.nrules.Models;

public class LicenseLoadRule : Rule
{
    public override void Define()
    {
        UserModel user = null!;
        DateRange range = null!;
        IEnumerable<ApplicationActivity> activities = null!;
        IEnumerable<UserLicenseClass> allLicenseClasses = null!;

        When()
            .Match(() => user, us => us.LicenseLoad == null)
            .Match(() => range)
            .Query(() => activities, q => q
                .Match<ApplicationActivity>(a =>
                    a.UserId == user.Id &&
                    a.Timestamp >= range.Start &&
                    a.Timestamp <= range.End &&
                    a.RequiredLicenseClass != null && a.RequiredLicenseClass.HasValue == true)
                .Collect()
            )
            .Query(() => allLicenseClasses, q => q
                .Match<FunctionMapping>()
                .Select(f => f.RequiredLicenseClass)
                .GroupBy(f => f)
                .Select(f => f.First())
                .Collect()
            );

        Then()
            .Do(ctx => SetLicenseLoad(user, activities, range.Start, range.End, allLicenseClasses,ctx));
    }

    public static void SetLicenseLoad(
        UserModel user,
        IEnumerable<ApplicationActivity> activities,
        DateTime from,
        DateTime to,
        IEnumerable<UserLicenseClass> allLicenseClasses, IContext ctx)
    {
        var totalDays = (to - from).TotalDays;
        if (totalDays <= 0) return;

        if (activities.Count() == 0)
            return;

        var grouped = activities
            .GroupBy(f => f.RequiredLicenseClass.Value)
            .ToDictionary(
                g => g.Key!,
                g => (decimal)g.Count() / (decimal)totalDays
            );

        foreach (var license in allLicenseClasses)
        {
            var load = grouped.ContainsKey(license) ? grouped[license] : 0m;
            user.SetLicenseLoad(license, load);
        }
        ctx.Update(user);
    }
}


