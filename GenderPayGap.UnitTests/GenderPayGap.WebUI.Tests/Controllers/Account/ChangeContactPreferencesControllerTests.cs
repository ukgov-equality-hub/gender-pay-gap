using GenderPayGap.Database;
using GenderPayGap.WebUI.Controllers.Account;
using GenderPayGap.WebUI.Models.Account;
using GenderPayGap.WebUI.Tests.Builders;
using GenderPayGap.WebUI.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Tests.Controllers.Account
{
    [TestFixture]
    public class ChangeContactPreferencesControllerTests
    {
        [SetUp]
        public void SetUp()
        {
            UiTestHelper.SetDefaultEncryptionKeys();
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ChangeContactPreferencesPost_SavesBothSelections(bool sendUpdates, bool allowContact)
        {
            User user = new UserBuilder().Build();
            user.SendUpdates = !sendUpdates;
            user.AllowContact = !allowContact;
            var controller = new ControllerBuilder<ChangeContactPreferencesController>()
                .WithLoggedInUser(user)
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();

            IActionResult result = controller.ChangeContactPreferencesPost(new ChangeContactPreferencesViewModel
            {
                SendUpdates = sendUpdates,
                AllowContact = allowContact
            });

            Assert.That(result, Is.TypeOf<LocalRedirectResult>());
            Assert.That(user.SendUpdates, Is.EqualTo(sendUpdates));
            Assert.That(user.AllowContact, Is.EqualTo(allowContact));
        }
    }
}