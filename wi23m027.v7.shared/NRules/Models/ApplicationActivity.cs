using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wi23m027.v7.shared.nrules.Models
{
    public class ApplicationActivity
    {
        public int ActivityId { get; set; }
        public int FunctionId { get; set; }
        public DateTime Timestamp { get; set; }
        public UserLicenseClass? RequiredLicenseClass { get; set; }
        public string UserId { get; set; }

        public void SetRequiredLicenseClass(UserLicenseClass c)
        {
            this.RequiredLicenseClass = c;
        }
    }
}
