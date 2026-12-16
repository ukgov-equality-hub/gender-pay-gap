using System.Text.RegularExpressions;
using GenderPayGap.WebUI.Tests.TestHelpers;

namespace GenderPayGap.WebUI.Tests.CodeQualityTests
{
    // Our Content Security Policy (see ContentSecurityPolicyHelper) blocks some kinds of JavaScript.
    // If we accidentally add code like this, the page will look fine in the code, but the JavaScript won't run in the browser.
    // These tests search the code for the most common problems.
    //
    // Note: these tests just search the text of our code, so they can't catch everything
    //   (e.g. JavaScript that builds HTML with event handlers at runtime, or problems in third-party libraries)
    [TestFixture]
    public class ContentSecurityPolicyTests
    {

        private static readonly List<string> ExcludedFilesAndFolders = new()
        {
            Path.Combine("GenderPayGap.UnitTests", "GenderPayGap.WebUI.Tests", "CodeQualityTests", "ContentSecurityPolicyTests.cs"), // This file!
            Path.Combine("GenderPayGap.WebUI", "bin"), // Output folder
            Path.Combine("GenderPayGap.WebUI", "obj"), // Output folder
            Path.Combine("GenderPayGap.WebUI", "node_modules"), // Third-party code
            Path.Combine("GenderPayGap.WebUI", "wwwroot", "compiled"), // Output folder
            Path.Combine("GenderPayGap.WebUI", "wwwroot", "assets"), // Third-party code (GOV.UK Frontend)
            Path.Combine("GenderPayGap.WebUI", "wwwroot", "scripts", "jquery-1.11.3.js"), // Third-party code
            Path.Combine("GenderPayGap.WebUI", "wwwroot", "scripts", "accessible-autocomplete.min.js"), // Third-party code
        };

        [Test]
        public void DoNotUseInlineEventHandlers()
        {
            // e.g. <button onclick="doSomething()">
            // The CSP blocks these. Instead, give the element an id and add an event listener in a <script> tag
            // The tag name must come straight after the "<" (so C# code like "a < b" doesn't match)
            var htmlAttributeRegex = new Regex(@"<[a-zA-Z][\w:-]*\s[^<>]*?\bon[a-z]+\s*=\s*[""']", RegexOptions.IgnoreCase);

            // Event handlers can also be added as custom attributes in C#, e.g. when using our GOV.UK Design System library:
            //   Attributes = new Dictionary<string, string> { { "onchange", "doSomething();" } }
            //   attributes["onclick"] = "doSomething();"
            //   attributes.Add("onclick", "doSomething();")
            //   new { onclick = "doSomething();" }
            // These patterns use a list of event names, so that C# code like { "one", ... } or new { only = ... } doesn't match
            var attributeKeyRegex = new Regex($@"""on({EventNames})""\s*[,\]]", RegexOptions.IgnoreCase);
            var anonymousObjectRegex = new Regex($@"\bnew\s*\{{[^{{}}]*\bon({EventNames})\s*=", RegexOptions.IgnoreCase);

            var viewAndCSharpFiles = GetViewFiles().Concat(GetCSharpFiles()).ToList();
            var failures = new List<string>();
            failures.AddRange(FindMatches(GetViewFiles(), htmlAttributeRegex, "an inline event handler (e.g. onclick=\"...\")"));
            failures.AddRange(FindMatches(viewAndCSharpFiles, attributeKeyRegex, "an inline event handler added as a custom attribute (e.g. { \"onchange\", \"...\" })"));
            failures.AddRange(FindMatches(viewAndCSharpFiles, anonymousObjectRegex, "an inline event handler added as a custom attribute (e.g. new { onclick = \"...\" })"));

            AssertNoFailures(failures);
        }

        // DOM event names (without the "on" prefix)
        private const string EventNames =
            @"abort|animation[a-z]*|auxclick|before[a-z]+|blur|cancel|change|click|close|contextmenu|copy|cut|dblclick|drag[a-z]*|drop|error"
            + @"|focus|focusin|focusout|hashchange|input|invalid|key[a-z]+|load|message|mouse[a-z]+|paste|pointer[a-z]+|popstate"
            + @"|reset|resize|scroll|search|select|selectionchange|submit|toggle|touch[a-z]+|transition[a-z]*|unload|wheel";

        [Test]
        public void DoNotUseJavaScriptUrls()
        {
            // e.g. <a href="javascript:window.history.back()">
            // The CSP blocks these. Use a normal link, or an event listener in a <script> tag
            var regex = new Regex(@"javascript:", RegexOptions.IgnoreCase);

            AssertNoFailures(FindMatches(GetViewFiles().Concat(GetCSharpFiles()).Concat(GetOurJavaScriptFiles()), regex, "a \"javascript:\" URL"));
        }

        [Test]
        public void DoNotStopTheNonceBeingAddedToScriptTags()
        {
            // Inline <script> tags are allowed, because ScriptNonceTagHelper adds the CSP nonce to every <script> tag in our Razor views
            // But the tag helper doesn't run on:
            var failures = new List<string>();

            // - <!script> tags (the "!" opts the tag out of tag helpers)
            failures.AddRange(FindMatches(GetViewFiles(), new Regex(@"<!script", RegexOptions.IgnoreCase), "a <!script> tag (which opts out of the tag helper that adds the CSP nonce)"));

            // - views that remove tag helpers
            failures.AddRange(FindMatches(GetViewFiles(), new Regex(@"@removeTagHelper"), "@removeTagHelper (which might remove the tag helper that adds the CSP nonce)"));

            // - <script> tags written in C# strings (tag helpers only run on Razor views)
            failures.AddRange(FindMatches(GetCSharpFiles(), new Regex(@"""[^""\r\n]*<script", RegexOptions.IgnoreCase), "a <script> tag in a C# string (which won't get the CSP nonce)"));

            AssertNoFailures(failures);
        }

        [Test]
        public void OnlyLoadScriptsFromOurOwnDomainOrGoogleTagManager()
        {
            // The CSP only allows scripts from our own domain and from Google Tag Manager
            // If you need to load a script from somewhere else, add it to the CSP (in ContentSecurityPolicyHelper) and to this test

            // e.g. <script src="https://example.com/script.js">
            var scriptTagRegex = new Regex(@"<script\b[^>]*\bsrc\s*=\s*[""'](?<url>[^""']*)[""']", RegexOptions.IgnoreCase);
            // e.g. scriptTag.src = 'https://example.com/script.js';
            var scriptSrcPropertyRegex = new Regex(@"\.src\s*=\s*[""'](?<url>[^""']*)[""']", RegexOptions.IgnoreCase);

            var failures = new List<string>();
            foreach ((FileInfo file, string filePathSuffix) in GetViewFiles().Concat(GetOurJavaScriptFiles()))
            {
                string fileText = File.ReadAllText(file.FullName);
                IEnumerable<Match> matches = scriptTagRegex.Matches(fileText).Concat(scriptSrcPropertyRegex.Matches(fileText));

                foreach (Match match in matches)
                {
                    string url = match.Groups["url"].Value;
                    if (!UrlIsAllowedScriptSource(url))
                    {
                        failures.Add($"{filePathSuffix} (line {GetLineNumber(fileText, match.Index)}): a script from a domain the Content Security Policy doesn't allow [{url}]");
                    }
                }
            }

            AssertNoFailures(failures);
        }

        [Test]
        public void DoNotRunJavaScriptFromStrings()
        {
            // The CSP doesn't allow 'unsafe-eval', so the browser won't run JavaScript that's built from a string
            var files = GetViewFiles().Concat(GetOurJavaScriptFiles()).ToList();
            var failures = new List<string>();

            failures.AddRange(FindMatches(files, new Regex(@"\beval\s*\("), "eval(...)"));
            failures.AddRange(FindMatches(files, new Regex(@"\bnew\s+Function\s*\("), "new Function(...)"));
            failures.AddRange(FindMatches(files, new Regex(@"\b(setTimeout|setInterval)\s*\(\s*[""'`]"), "setTimeout or setInterval with a string (instead of a function)"));

            // Setting an event handler attribute is blocked too, e.g. element.setAttribute('onclick', '...')
            failures.AddRange(FindMatches(files, new Regex(@"\.setAttribute\s*\(\s*[""'`]on", RegexOptions.IgnoreCase), "setAttribute('on...') (an inline event handler)"));

            AssertNoFailures(failures);
        }


        private static bool UrlIsAllowedScriptSource(string url)
        {
            // Relative URLs (including Razor code like "@(StaticAssetsVersioningHelper.GetAppJsFilename())") are on our own domain
            bool isAbsoluteUrl = url.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
                                 || url.StartsWith("https:", StringComparison.OrdinalIgnoreCase)
                                 || url.StartsWith("//");
            if (!isAbsoluteUrl)
            {
                return true;
            }

            // The CSP allows "https://*.googletagmanager.com"
            return Regex.IsMatch(url, @"^https://([a-z0-9-]+\.)*googletagmanager\.com/", RegexOptions.IgnoreCase);
        }

        private static List<string> FindMatches(IEnumerable<(FileInfo File, string FilePathSuffix)> files, Regex regex, string description)
        {
            var failures = new List<string>();
            foreach ((FileInfo file, string filePathSuffix) in files)
            {
                string fileText = File.ReadAllText(file.FullName);
                foreach (Match match in regex.Matches(fileText))
                {
                    failures.Add($"{filePathSuffix} (line {GetLineNumber(fileText, match.Index)}): {description}");
                }
            }
            return failures;
        }

        private static void AssertNoFailures(List<string> failures)
        {
            if (failures.Any())
            {
                Assert.Fail($"The Content Security Policy will block the JavaScript in the following {failures.Count} places:\n- {string.Join("\n- ", failures)}\n");
            }
        }

        private static int GetLineNumber(string fileText, int index)
        {
            return fileText.Take(index).Count(c => c == '\n') + 1;
        }


        private static IEnumerable<(FileInfo File, string FilePathSuffix)> GetViewFiles()
        {
            var files = GetFiles("*.cshtml").ToList();
            Assert.That(files.Count, Is.GreaterThan(200), "We expect there to be >200 .cshtml files");
            return files;
        }

        private static IEnumerable<(FileInfo File, string FilePathSuffix)> GetCSharpFiles()
        {
            var files = GetFiles("*.cs").ToList();
            Assert.That(files.Count, Is.GreaterThan(200), "We expect there to be >200 .cs files");
            return files;
        }

        private static IEnumerable<(FileInfo File, string FilePathSuffix)> GetOurJavaScriptFiles()
        {
            var files = GetFiles("*.js", Path.Combine("GenderPayGap.WebUI", "wwwroot")).ToList();
            Assert.That(files.Count, Is.GreaterThan(0), "We expect there to be at least one of our own .js files");
            return files;
        }

        private static IEnumerable<(FileInfo File, string FilePathSuffix)> GetFiles(string searchPattern, string subFolder = "")
        {
            string rootCodeFolder = CodeQualityTestHelpers.GetRootCodeFolder();

            // Check we're running the test on the right folder
            Assert.That(File.Exists(Path.Combine(rootCodeFolder, "GenderPayGap.sln")), $"We expect to find a file [GenderPayGap.sln] in the root folder [{rootCodeFolder}]");

            FileInfo[] files = new DirectoryInfo(Path.Combine(rootCodeFolder, subFolder)).GetFiles(searchPattern, SearchOption.AllDirectories);

            foreach (FileInfo file in files)
            {
                // Note: GetFiles("*.cs") also finds .cshtml files, so check the extension exactly
                if (file.Extension != searchPattern.TrimStart('*'))
                {
                    continue;
                }

                string filePathSuffix = file.FullName.Replace(rootCodeFolder, "");
                if (CodeQualityTestHelpers.FileIsExcluded(filePathSuffix, ExcludedFilesAndFolders))
                {
                    continue;
                }

                yield return (file, filePathSuffix);
            }
        }
    }
}
