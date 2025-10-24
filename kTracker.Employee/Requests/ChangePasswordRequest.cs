using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace kTracker.Employee.Requests
{
    public class ChangePasswordRequest(string oldPassword, string newPassword)
    {
        public string OldPassword { get; set; } = oldPassword;
        public string NewPassword { get; set; } = newPassword;
    }
}
