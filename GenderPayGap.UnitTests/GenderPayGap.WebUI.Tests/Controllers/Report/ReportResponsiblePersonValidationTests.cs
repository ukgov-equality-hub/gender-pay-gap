using System.ComponentModel.DataAnnotations;
using GenderPayGap.WebUI.Models.Report;

namespace GenderPayGap.WebUI.Tests.Controllers.Report
{
    [TestFixture]
    public class ReportResponsiblePersonValidationTests
    {
        [TestCase(nameof(ReportResponsiblePersonViewModel.ResponsiblePersonFirstName), 50, "The responsible person first name")]
        [TestCase(nameof(ReportResponsiblePersonViewModel.ResponsiblePersonLastName), 50, "The responsible person last name")]
        [TestCase(nameof(ReportResponsiblePersonViewModel.ResponsiblePersonJobTitle), 100, "The responsible person job title")]
        public void ResponsiblePersonFields_EnforceCharacterLimits(string propertyName, int limit, string fieldName)
        {
            var model = new ReportResponsiblePersonViewModel();
            var context = new ValidationContext(model) { MemberName = propertyName };
            var results = new List<ValidationResult>();

            Assert.That(Validator.TryValidateProperty(new string('a', limit), context, results), Is.True);
            Assert.That(Validator.TryValidateProperty(new string('a', limit + 1), context, results), Is.False);
            Assert.That(results.Single().ErrorMessage, Is.EqualTo($"{fieldName} must be {limit} characters or fewer"));
        }
    }
}