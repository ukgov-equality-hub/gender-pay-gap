using System.ComponentModel.DataAnnotations;
using GenderPayGap.WebUI.Models.Report;

namespace GenderPayGap.WebUI.Tests.Controllers.Report
{
    [TestFixture]
    public class ReportLinkToWebsiteValidationTests
    {
        [TestCase(255, true)]
        [TestCase(256, false)]
        public void LinkToOrganisationWebsite_EnforcesCharacterLimit(int length, bool expectedValid)
        {
            var model = new ReportLinkToWebsiteViewModel { LinkToOrganisationWebsite = new string('a', length) };
            var results = new List<ValidationResult>();

            bool valid = Validator.TryValidateProperty(model.LinkToOrganisationWebsite,
                new ValidationContext(model) { MemberName = nameof(model.LinkToOrganisationWebsite) }, results);

            Assert.That(valid, Is.EqualTo(expectedValid));
            if (!expectedValid)
            {
                Assert.That(results.Single().ErrorMessage, Is.EqualTo("The link to organisation website must be 255 characters or fewer"));
            }
        }
    }
}