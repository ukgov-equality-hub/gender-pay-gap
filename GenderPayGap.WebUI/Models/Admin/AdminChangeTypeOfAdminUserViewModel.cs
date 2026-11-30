using GenderPayGap.Database;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.Admin
{
    public class AdminChangeTypeOfAdminUserViewModel 
    {

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public User User { get; set; }

        public bool ReadOnly { get; set; }

    }
}
