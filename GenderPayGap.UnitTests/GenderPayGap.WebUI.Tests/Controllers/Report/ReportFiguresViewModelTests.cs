using System.ComponentModel.DataAnnotations;
using System.Globalization;
using GenderPayGap.WebUI.Helpers;
using GenderPayGap.WebUI.Models.Report;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace GenderPayGap.WebUI.Tests.Controllers.Report
{
    [TestFixture]
    public class ReportFiguresViewModelTests
    {
        // These test cases use strings rather than numbers because attribute arguments can't be decimals.
        // On .NET 11+, a double such as -12.3 converts to the decimal -12.300000000000000710542735760 (not -12.3),
        // which would break the decimal-places validation. Strings are parsed straight to decimal, like real form input.
        [TestCase("0", true)]
        [TestCase("100", true)]
        [TestCase("-0.1", false)]
        [TestCase("100.1", false)]
        [TestCase("1.11", false)]
        public void BonusPayPercentage_EnforcesRangeAndOneDecimalPlace(decimal value, bool expectedValid)
        {
            var model = new ReportFiguresViewModel { FemaleBonusPayPercent = value };

            bool valid = TryValidateProperty(model, nameof(model.FemaleBonusPayPercent), out _);

            Assert.That(valid, Is.EqualTo(expectedValid));
        }

        [TestCase("-12.3", true)]
        [TestCase("-12.34", false)]
        [TestCase("-999999999", true)]
        [TestCase("100.1", false)]
        public void HourlyPayGap_AllowsNegativeValuesWithinRangeAndOneDecimalPlace(decimal value, bool expectedValid)
        {
            var model = new ReportFiguresViewModel { DiffMeanHourlyPayPercent = value };

            bool valid = TryValidateProperty(model, nameof(model.DiffMeanHourlyPayPercent), out _);

            Assert.That(valid, Is.EqualTo(expectedValid));
        }

        [TestCase("-12.3", true)]
        [TestCase("-12.34", false)]
        [TestCase("-999999999", true)]
        [TestCase("100.1", false)]
        public void OptionalBonusPayGap_ValidatesProvidedValues(decimal value, bool expectedValid)
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.DiffMeanBonusPercent = value;

            bool valid = TryValidateModel(model, out _);

            Assert.That(valid, Is.EqualTo(expectedValid));
        }

        [Test]
        public void BonusPayGap_IsOptional()
        {
            ReportFiguresViewModel model = CreateValidModel();

            bool valid = TryValidateModel(model, out _);

            Assert.That(valid, Is.True);
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void PayQuartile_IsRequiredUnlessOptedOut(bool optedOut, bool expectedValid)
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.OptedOutOfReportingPayQuarters = optedOut;
            model.MaleUpperPayBand = null;

            bool valid = TryValidateModel(model, out _);

            Assert.That(valid, Is.EqualTo(expectedValid));
        }

        [TestCase("-0.1", false)]
        [TestCase("100", true)]
        [TestCase("100.1", false)]
        [TestCase("12.34", false)]
        public void PayQuartile_ValidatesProvidedValues(decimal value, bool expectedValid)
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.MaleUpperPayBand = value;

            bool valid = TryValidateModel(model, out _);

            Assert.That(valid, Is.EqualTo(expectedValid));
        }

        [Test]
        public void MvcValidation_ReportsInvalidOptionalValuesEvenWhenRequiredFieldsAreMissing()
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.DiffMeanHourlyPayPercent = null;
            model.DiffMeanBonusPercent = 100.1m;

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddControllersWithViews();
            using ServiceProvider provider = services.BuildServiceProvider();
            var context = new ActionContext(new DefaultHttpContext { RequestServices = provider }, new RouteData(), new ActionDescriptor());

            provider.GetRequiredService<IObjectModelValidator>().Validate(context, null, "", model);

            Assert.Multiple(() =>
            {
                Assert.That(context.ModelState[nameof(model.DiffMeanHourlyPayPercent)].Errors, Is.Not.Empty);
                Assert.That(context.ModelState[nameof(model.DiffMeanBonusPercent)].Errors, Is.Not.Empty);
            });
        }

        [Test]
        public void CrossFieldValidation_ChecksBonusConsistencyAndQuarterTotals()
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.MaleBonusPayPercent = 0;
            model.DiffMeanBonusPercent = 5;
            model.FemaleUpperPayBand = 40;
            model.MaleUpperPayBand = 50;
            var modelState = new ModelStateDictionary();

            ReportFiguresHelper.ValidateUserInput(modelState, model, 2022);

            Assert.Multiple(() =>
            {
                Assert.That(modelState[nameof(model.DiffMeanBonusPercent)].Errors, Is.Not.Empty);
                Assert.That(modelState[nameof(model.FemaleUpperPayBand)].Errors, Is.Not.Empty);
                Assert.That(modelState[nameof(model.MaleUpperPayBand)].Errors, Is.Not.Empty);
            });
        }

        [Test]
        public void CrossFieldValidation_RequiresBonusGapsWhenMenReceiveBonus()
        {
            ReportFiguresViewModel model = CreateValidModel();
            model.MaleBonusPayPercent = 10;
            var modelState = new ModelStateDictionary();

            ReportFiguresHelper.ValidateUserInput(modelState, model, 2022);

            Assert.Multiple(() =>
            {
                Assert.That(modelState[nameof(model.DiffMeanBonusPercent)].Errors, Is.Not.Empty);
                Assert.That(modelState[nameof(model.DiffMedianBonusPercent)].Errors, Is.Not.Empty);
            });
        }

        [Test]
        public void EveryFigure_UsesOptionalDecimalBinderAndValidator()
        {
            var properties = typeof(ReportFiguresViewModel).GetProperties()
                .Where(property => property.PropertyType == typeof(decimal?))
                .ToArray();

            Assert.That(properties, Has.Length.EqualTo(14));
            foreach (var property in properties)
            {
                var binder = (ModelBinderAttribute) Attribute.GetCustomAttribute(property, typeof(ModelBinderAttribute));
                Assert.That(binder?.BinderType, Is.EqualTo(typeof(GovUkOptionalDecimalBinder)), property.Name);
                Assert.That(Attribute.IsDefined(property, typeof(GovUkOptionalDecimalErrorTextAttribute)), Is.True, property.Name);
                Assert.That(Attribute.IsDefined(property, typeof(GovUkValidateDecimalAttribute)), Is.True, property.Name);
            }
        }

        [Test]
        public async Task OptionalDecimalBinder_BindsBlankAsNullAndReportsMalformedInput()
        {
            ModelBindingContext blankResult = await BindDecimalAsync(nameof(ReportFiguresViewModel.DiffMeanBonusPercent), "");
            ModelBindingContext malformedResult = await BindDecimalAsync(nameof(ReportFiguresViewModel.DiffMeanBonusPercent), "not a number");
            ModelBindingContext validResult = await BindDecimalAsync(nameof(ReportFiguresViewModel.DiffMeanBonusPercent), "-12.3");

            Assert.Multiple(() =>
            {
                Assert.That(blankResult.Result.IsModelSet, Is.True);
                Assert.That(blankResult.Result.Model, Is.Null);
                Assert.That(blankResult.ModelState.ErrorCount, Is.Zero);
                Assert.That(malformedResult.ModelState.ErrorCount, Is.GreaterThan(0));
                Assert.That(malformedResult.ModelState[nameof(ReportFiguresViewModel.DiffMeanBonusPercent)].AttemptedValue, Is.EqualTo("not a number"));
                Assert.That(validResult.Result.IsModelSet, Is.True);
                Assert.That(validResult.Result.Model, Is.EqualTo(-12.3m));
                Assert.That(validResult.ModelState.ErrorCount, Is.Zero);
            });
        }

        private static bool TryValidateProperty(ReportFiguresViewModel model, string propertyName, out IList<ValidationResult> validationResults)
        {
            validationResults = new List<ValidationResult>();
            object value = typeof(ReportFiguresViewModel).GetProperty(propertyName).GetValue(model);

            return Validator.TryValidateProperty(value,
                new ValidationContext(model) { MemberName = propertyName }, validationResults);
        }

        private static bool TryValidateModel(ReportFiguresViewModel model, out IList<ValidationResult> validationResults)
        {
            validationResults = new List<ValidationResult>();

            return Validator.TryValidateObject(model, new ValidationContext(model), validationResults, validateAllProperties: true);
        }

        private static ReportFiguresViewModel CreateValidModel()
        {
            return new ReportFiguresViewModel
            {
                FemaleBonusPayPercent = 0,
                MaleBonusPayPercent = 0,
                MaleUpperPayBand = 25,
                FemaleUpperPayBand = 25,
                MaleUpperMiddlePayBand = 25,
                FemaleUpperMiddlePayBand = 25,
                MaleLowerMiddlePayBand = 25,
                FemaleLowerMiddlePayBand = 25,
                MaleLowerPayBand = 25,
                FemaleLowerPayBand = 25,
                DiffMeanHourlyPayPercent = 0,
                DiffMedianHourlyPercent = 0
            };
        }


        private static async Task<ModelBindingContext> BindDecimalAsync(string propertyName, string value)
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddControllersWithViews(options =>
                options.ModelMetadataDetailsProviders.Add(new GovUkDataBindingErrorTextProvider()));
            using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            IModelMetadataProvider metadataProvider = serviceProvider.GetRequiredService<IModelMetadataProvider>();
            ModelMetadata propertyMetadata = metadataProvider.GetMetadataForProperty(typeof(ReportFiguresViewModel), propertyName);
            var valueProvider = new QueryStringValueProvider(
                BindingSource.Query,
                new QueryCollection(new Dictionary<string, StringValues> { [propertyName] = value }),
                CultureInfo.InvariantCulture);
            var httpContext = new DefaultHttpContext { RequestServices = serviceProvider };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            ModelBindingContext bindingContext = DefaultModelBindingContext.CreateBindingContext(
                actionContext,
                valueProvider,
                propertyMetadata,
                new BindingInfo(),
                propertyName);

            await new GovUkOptionalDecimalBinder().BindModelAsync(bindingContext);

            return bindingContext;
        }
    }
}