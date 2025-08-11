using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NRules;
using NRules.Fluent;
using wi23m027.v7.shared.Engines;
using wi23m027.v7.shared.Models;
using wi23m027.v7.shared.nrules.Models;
using wi23m027.v7.transformer.dal.Models;

namespace wi23m027.v7.shared.Controllers
{
    [ApiController]
    [Route("api/nrules")]
    public class NrulesController : ControllerBase
    {

        public NrulesController()
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetRecommendations([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            if (from == default || to == default || from >= to)
                return BadRequest("Bitte gültige 'From' und 'To' Zeitstempel angeben.");

            if (from < new DateTime(2025, 01, 01) || to > new DateTime(2025, 04, 30))
                return BadRequest("Es können nur Daten im Zeitraum 01.01.2025 - 30.04.2025 abgerufen werden");

            //Load rules
            var repository = new RuleRepository();
            repository.Load(x => x.From(typeof(NotAssignedRule).Assembly));
            repository.Load(x => x.From(typeof(NotUsedRule).Assembly));
            repository.Load(x => x.From(typeof(AssignLicenseRule).Assembly));
            repository.Load(x => x.From(typeof(LicenseLoadRule).Assembly));
            repository.Load(x => x.From(typeof(RecommendEnterpriseLicenseRule).Assembly));
            repository.Load(x => x.From(typeof(RecommendTeamLicenseRule).Assembly));
            repository.Load(x => x.From(typeof(RecommendDowngradeRule).Assembly));
            //Compile rules
            var factory = repository.Compile();

            //Create rules session
            var session = factory.CreateSession();

            List<UserModel> users = null;
            List<FunctionMapping> functions = null;
            List<LicenseModel> licenses = null;
            List<LoginActivity> loginActivities = null;
            List<ApplicationActivity> applicationActivities = null;
            DateRange dateRange = new DateRange()
            {
                Start = from,
                End = to
            };

            using (var db = new WIDBContext(@"C:\DEV\WI23M027\source\wim23027.db"))
            {

                var configurationData = db.ConfigurationSet.Single().Data;

                users = db.DimUserSets.Include(f => f.FactUsageSets).ThenInclude(f => f.DimDate).Include(t => t.FactUsageSets).ThenInclude(f => f.DimTable).Select(t => new UserModel()
                {
                    Id = t.UserId,
                    AssignedLicenseClass = t.LicenseClass.ToLower().Contains("enterprise") ? UserLicenseClass.ENTERPRISE : UserLicenseClass.TEAM,
                }).ToList();


                applicationActivities = db.FactUsageSets.Include(f => f.DimUser).Include(f => f.DimTable).Include(f => f.DimDate).Select(f => new ApplicationActivity()
                {
                    FunctionId = f.DimTable.Id,
                    Timestamp = f.DimDate.Timestamp,
                    UserId = f.DimUser.UserId,
                    ActivityId = f.Id
                }).ToList();

                loginActivities = db.FactLoginSet.Include(f => f.DimUser).Include(f => f.DimDate).Select(f => new LoginActivity()
                {
                    Timestamp = f.DimDate.Timestamp,
                    UserId = f.DimUser.UserId
                }).ToList();
                loginActivities.AddRange(applicationActivities.Select(f => new LoginActivity()
                {
                    Timestamp = f.Timestamp,
                    UserId = f.UserId
                }).ToList());
                functions = db.DimUserActionSet.Select(f => new FunctionMapping()
                {
                    Id = f.Id,
                    RequiredLicenseClass = f.EnterpriseLicenseRequired ? UserLicenseClass.ENTERPRISE : UserLicenseClass.TEAM,
                }).ToList();

                var temp = configurationData.Items.Where(f => f.AssignedUsers != null).SelectMany(f => f.AssignedUsers.Select(t => new
                {
                    user = t,
                    license = f
                })).ToList();

                licenses = temp.Where(t => users.Select(g => g.Id).Contains(t.user)).Select(f => new LicenseModel()
                {
                    AssignedUser = users.First(t => t.Id == f.user),
                    Class = f.license.LicenseClass.Label.ToLower().Contains("enterprise") ? UserLicenseClass.ENTERPRISE : UserLicenseClass.TEAM,
                }).ToList();

            }


            session.Insert(dateRange);
            session.InsertAll(loginActivities);
            session.InsertAll(applicationActivities);
            session.InsertAll(functions);
            licenses.Add(new LicenseModel()
            {
                Class = UserLicenseClass.ENTERPRISE,
            });
            session.InsertAll(licenses);
            session.InsertAll(users);


            //Start match/resolve/act cycle
            session.Fire();


            var groupedLicenses = users.GroupBy(f => f.AssignedLicenseClass).Select(t => new
            {
                license = t.Key,
                totallyAvailable = licenses.Where(g => g.Class == t.Key && g.NotUsed == true).Count() + t.Count(),
                notAssigned = licenses.Where(g => g.Class == t.Key && g.NotUsed == true).Count(),
                currentlyAssigned = t.Count(),
                required = t.Count() - users.Where(g => (g.AssignedLicenseClass == t.Key && g.RecommendedLicenseClass.HasValue && g.RecommendedLicenseClass.Value != t.Key)).Count(),
                assignments = t.Select(g => new
                {
                    id = g.Id,
                    noLoginAvailable = g.HasNoLoginActivity,
                    shouldDowngrade = g.ShouldDowngrade,
                    recommendedLicense = g.RecommendedLicenseClass.HasValue ?
                    g.RecommendedLicenseClass.Value : t.Key,
                }).ToList()
            });



            return Ok(groupedLicenses);
        }
    }
}
