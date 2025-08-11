using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wi23m027.v7.shared.nrules.Models
{
    public class UserModel
    {
        public string Id { get; set; }
        public UserLicenseClass? AssignedLicenseClass { get; set; }
        public UserLicenseClass? RecommendedLicenseClass { get; set; }
        public Dictionary<UserLicenseClass?, decimal> LicenseLoad { get; set; }
        public bool ShouldDowngrade { get; set; }
        public bool HasNoLoginActivity { get; set; }

        public void SetRecommendedLicenseClass(UserLicenseClass licenseClass)
        {
            this.RecommendedLicenseClass = licenseClass;
        }

        public void SetDowngradeRecommendation()
        {
            this.ShouldDowngrade = true;
        }
        public void SetLicenseLoad(UserLicenseClass? license, decimal load)
        {
            if (LicenseLoad == null)
                LicenseLoad = new Dictionary<UserLicenseClass?, decimal>();
            if (AssignedLicenseClass.Value == UserLicenseClass.TEAM && license == UserLicenseClass.ENTERPRISE)
                load = 0;
            if (LicenseLoad.ContainsKey(license))
                LicenseLoad[license] = load;
            else
                LicenseLoad.Add(license, load);
        }

        public void MarkUserWithNoLoginActivity(IEnumerable<LoginActivity> login)
        {
            this.HasNoLoginActivity = true;
        }
    }
}
