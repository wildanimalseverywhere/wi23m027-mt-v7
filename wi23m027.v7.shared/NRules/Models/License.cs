using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wi23m027.v7.shared.nrules.Models
{
    public enum UserLicenseClass
    {
        TEAM = 0,
        ENTERPRISE = 1
    }
    public class LicenseModel
    {
        public UserModel? AssignedUser { get; set; }
        public bool NotUsed { get; set; }
        public UserLicenseClass Class { get; set; }
        public void MarkLicenseAsNotUsed()
        {
            NotUsed = true;
        }
    }
}
