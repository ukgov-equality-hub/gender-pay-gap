using System.ComponentModel.DataAnnotations;
using GenderPayGap.Core;
using GenderPayGap.Database.Models;
using GenderPayGap.WebUI.Controllers;
using GenderPayGap.WebUI.Models.Admin;
using GenderPayGap.WebUI.Tests.Builders;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Tests.Controllers.Administration
{
    [TestFixture]
    public class AdminFeedbackControllerTests
    {

        [Test]
        public void BulkMarkFeedbackAsSpamViewModel_RequiresFeedbackIds()
        {
            var viewModel = new AdminBulkMarkFeedbackAsSpamViewModel();
            var validationResults = new List<ValidationResult>();

            bool isValid = Validator.TryValidateObject(
                viewModel,
                new ValidationContext(viewModel),
                validationResults,
                validateAllProperties: true);

            Assert.That(isValid, Is.False);
            Assert.That(validationResults.Select(result => result.ErrorMessage),
                Does.Contain("Please enter the feedback IDs you want to mark as spam"));
        }

        [Test]
        public void BulkMarkFeedbackAsSpamPost_WhenFeedbackIdIsNotNumeric_ReturnsViewWithError()
        {
            Feedback existingFeedback = NewFeedback(10);
            var controller = new ControllerBuilder<AdminFeedbackController>()
                .WithDatabaseObjects(existingFeedback)
                .Build();

            var result = (ViewResult) controller.BulkMarkFeedbackAsSpamPost(new AdminBulkMarkFeedbackAsSpamViewModel
            {
                FeedbackIdsToMarkAsSpam = $"{existingFeedback.FeedbackId}\nabc"
            });

            Assert.That(result.ViewName, Is.EqualTo("BulkMarkFeedbackAsSpam"));
            Assert.That(controller.ModelState[nameof(AdminBulkMarkFeedbackAsSpamViewModel.FeedbackIdsToMarkAsSpam)].Errors,
                Has.Count.EqualTo(1));
            Assert.That(existingFeedback.FeedbackStatus, Is.EqualTo(FeedbackStatus.NotSpam));
        }

        [Test]
        public void BulkMarkFeedbackAsSpamPost_WhenFeedbackIdDoesNotExist_ReturnsViewWithError()
        {
            Feedback existingFeedback = NewFeedback(42);
            var controller = new ControllerBuilder<AdminFeedbackController>()
                .WithDatabaseObjects(existingFeedback)
                .Build();

            var result = (ViewResult) controller.BulkMarkFeedbackAsSpamPost(new AdminBulkMarkFeedbackAsSpamViewModel
            {
                FeedbackIdsToMarkAsSpam = "404"
            });

            Assert.That(result.ViewName, Is.EqualTo("BulkMarkFeedbackAsSpam"));
            Assert.That(controller.ModelState[nameof(AdminBulkMarkFeedbackAsSpamViewModel.FeedbackIdsToMarkAsSpam)].Errors,
                Has.Count.EqualTo(1));
            Assert.That(existingFeedback.FeedbackStatus, Is.EqualTo(FeedbackStatus.NotSpam));
        }

        [Test]
        public void BulkMarkFeedbackAsSpamPost_WhenGivenMultipleIds_MarksOnlyThoseFeedbacksAsSpam()
        {
            Feedback firstFeedback = NewFeedback(10);
            Feedback secondFeedback = NewFeedback(20);
            Feedback otherFeedback = NewFeedback(30);
            var controller = new ControllerBuilder<AdminFeedbackController>()
                .WithDatabaseObjects(firstFeedback, secondFeedback, otherFeedback)
                .Build();

            var result = controller.BulkMarkFeedbackAsSpamPost(new AdminBulkMarkFeedbackAsSpamViewModel
            {
                FeedbackIdsToMarkAsSpam = $"{firstFeedback.FeedbackId}\n{secondFeedback.FeedbackId}"
            });

            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult) result).ActionName, Is.EqualTo("CategoriseNextFeedback"));
            Assert.That(firstFeedback.FeedbackStatus, Is.EqualTo(FeedbackStatus.Spam));
            Assert.That(secondFeedback.FeedbackStatus, Is.EqualTo(FeedbackStatus.Spam));
            Assert.That(otherFeedback.FeedbackStatus, Is.EqualTo(FeedbackStatus.NotSpam));
        }

        private static Feedback NewFeedback(long feedbackId)
        {
            return new Feedback
            {
                FeedbackId = feedbackId,
                FeedbackStatus = FeedbackStatus.NotSpam
            };
        }

    }
}