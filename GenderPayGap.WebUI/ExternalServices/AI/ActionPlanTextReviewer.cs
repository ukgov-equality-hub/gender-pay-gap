using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.Database.Models;

namespace GenderPayGap.WebUI.ExternalServices.AI;

public class ActionPlanTextReviewer
{

    private readonly AmazonBedrockRuntimeClient _client;
    private readonly IDataRepository dataRepository;
    private const string ModelId = "amazon.nova-micro-v1:0";
    private const int MaxAttempts = 5;

    public ActionPlanTextReviewer(IDataRepository dataRepository)
    {
        _client = new AmazonBedrockRuntimeClient(Amazon.RegionEndpoint.EUWest2);
        this.dataRepository = dataRepository;
    }

    public async Task<ActionPlanSupportingTextReviewResponse> ReviewActionSupportingText(ActionInActionPlan actionInActionPlan, ActionPlanCriteriaReviewedAgainst criteria)
    {
        string actionName = ActionsHelper.DictionaryOfAllActions[actionInActionPlan.Action].Name;
        string actionSummary = ActionsHelper.DictionaryOfAllActions[actionInActionPlan.Action].Summary;
        string criteriaText = criteria.GetDisplayName();
        
        string prompt = @$"
            Each year, large British employers must create an Action Plan to support their employees.
            In this Action Plan, they choose a set of Actions to undertake over the next year.
            The Actions come from a pre-defined list, as decided by the UK government (based on reliable evidence).
            Some Actions in the list are to address the employer's Gender Pay Gap, and some Actions are to support employees experiencing Menopause.

            An employer has chosen the Action:
            {actionName}
            Here is a description of this Action:
            {actionSummary}

            Alongside each Action, employers must write a Supporting Text.
            In the Supporting Text, the employer has been told they must add further details about:
            {criteriaText}

            Your job is to check whether the employer has made a genuine, relevant attempt to answer what was asked of them.
            Most employers will have done so.

            Keep in mind that the Supporting Text is limited to 100 words in total.
            The employer also uses the same Supporting Text to answer another question, which you do not need to assess.
            This means the part answering the question above may be only one or two sentences. A short answer is expected and is not a weakness.

            Use:
            - ""FullyMetRequirements"" if the Supporting Text gives a relevant, genuine answer to what was asked, even if it is brief.
              A short, specific sentence or two is enough. This should be the most common result.
            - ""PartiallyMetRequirements"" ONLY if a specific part of what was asked is missing entirely,
              or the text is so vague that a reader could not tell what the employer means.
            - ""DidNotMeetRequirements"" if the Supporting Text does not address what was asked at all,
              or is irrelevant, blank or placeholder text.

            If you are unsure between ""FullyMetRequirements"" and ""PartiallyMetRequirements"", choose ""FullyMetRequirements"".

            Do NOT mark the employer down for:
            - lack of detail, examples, statistics, targets or timescales, unless these were specifically asked for
            - not explaining their reasoning or evidence
            - writing style, grammar or brevity
            - text that answers the other question (ignore that part of the Supporting Text entirely)

            The Feedback must be constructive and proportionate:
            - Do not suggest adding anything that would not fit within a 100-word answer.
            - If the result is ""FullyMetRequirements"", briefly say what the employer did well. Do not suggest improvements.
            - If the result is ""PartiallyMetRequirements"", name the one specific thing that is missing.
            - If the result is ""DidNotMeetRequirements"", briefly say what the Supporting Text needs to cover.

            Here are some examples, for a different Action, where the employer was asked about:
            How you will track and understand that this action is improving gender equality in your organisation

            Example Supporting Text: ""We will compare the proportion of women applying for internal promotions each quarter against last year's figures.""
            Example response: {{ ""Feedback"": ""Clearly explains what will be measured and how often, which is a good way to track progress."", ""MetRequirements"": ""FullyMetRequirements"" }}

            Example Supporting Text: ""We will monitor this action and review it regularly.""
            Example response: {{ ""Feedback"": ""It is not clear what will be monitored. Say which measure or data you will use to track progress."", ""MetRequirements"": ""PartiallyMetRequirements"" }}

            Example Supporting Text: ""We chose this action because our staff survey showed it was a priority.""
            Example response: {{ ""Feedback"": ""This explains why the action was chosen, but not how its impact will be tracked."", ""MetRequirements"": ""DidNotMeetRequirements"" }}

            Respond with ONLY a JSON object in this exact format, with no other text.
            Write the Feedback first, then decide the MetRequirements value:
            {{
              ""Feedback"": ""Brief explanation of your assessment (1-2 sentences)"",
              ""MetRequirements"": ""FullyMetRequirements"" | ""PartiallyMetRequirements"" | ""DidNotMeetRequirements""
            }}

            The employer has supplied the following Supporting Text:
            {actionInActionPlan.SupportingText}

            ";

        ActionPlanSupportingTextReviewResponse reviewResponse = await RunPrompt(prompt);
        
        ActionPlanTextReview databaseRow = new()
        {
            Organisation = actionInActionPlan.ActionPlan.Organisation,
            ReportingYear = actionInActionPlan.ActionPlan.ReportingYear,
            ActionPlan = actionInActionPlan.ActionPlan,
            
            TypeOfTextReviewed = ActionPlanTypeOfTextReviewed.ActionSupportingText,
            CriteriaReviewedAgainst = criteria,
            TextToReview = actionInActionPlan.SupportingText,
            Prompt = prompt,
            
            MetRequirements = reviewResponse.MetRequirements,
            ReviewFeedback = reviewResponse.Feedback,
        };
        dataRepository.Insert(databaseRow);
        dataRepository.SaveChanges();
        
        return reviewResponse;
    }

    private async Task<ActionPlanSupportingTextReviewResponse> RunPrompt(string prompt)
    {
        var requestBody = JsonSerializer.Serialize(new
        {
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            inferenceConfig = new
            {
                maxTokens = 300,
                temperature = 0.2
            }
        });


        List<Exception> parseFailures = new();

        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            // The request body is a stream, which is consumed by each call, so build a fresh request per attempt.
            InvokeModelRequest request = new()
            {
                ModelId = ModelId,
                ContentType = "application/json",
                Accept = "application/json",
                Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBody))
            };

            InvokeModelResponse response = await _client.InvokeModelAsync(request);

            using StreamReader reader = new(response.Body);
            string responseJson = await reader.ReadToEndAsync();

            try
            {
                return ParseResponse(responseJson);
            }
            catch (Exception ex) when (IsParseFailure(ex))
            {
                // The model didn't reply in the format we asked for - try again
                parseFailures.Add(ex);
            }
        }

        throw new AggregateException(
            $"Bedrock response could not be parsed after {MaxAttempts} attempts.",
            parseFailures);
    }

    private static bool IsParseFailure(Exception ex)
    {
        return ex is JsonException
            or KeyNotFoundException          // GetProperty on a missing property
            or InvalidOperationException     // unexpected JSON element kind, or null deserialisation result
            or IndexOutOfRangeException      // empty content array / malformed code fence
            or ArgumentOutOfRangeException;  // malformed code fence (no closing ```)
    }

    private static ActionPlanSupportingTextReviewResponse ParseResponse(string responseJson)
    {
        // Nova's response wraps the content in a standard structure.
        using JsonDocument doc = JsonDocument.Parse(responseJson);
        string content = doc.RootElement
            .GetProperty("output")
            .GetProperty("message")
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString() ?? string.Empty;

        // Strip any accidental markdown code fences the model may add.
        content = content.Trim();
        if (content.StartsWith("```")) 
        {
            content = content.Split('\n', 2)[1];
            content = content[..content.LastIndexOf("```")].Trim();
        }

        JsonSerializerOptions options = new()
        {
            Converters = { new JsonStringEnumConverter() },
            PropertyNameCaseInsensitive = true
        };

        ActionPlanSupportingTextReviewResponse result =
            JsonSerializer.Deserialize<ActionPlanSupportingTextReviewResponse>(content, options)
            ?? throw new InvalidOperationException("Failed to parse Bedrock response.");

        if (string.IsNullOrWhiteSpace(result.Feedback))
        {
            throw new InvalidOperationException("Bedrock response did not include any Feedback.");
        }

        return result;
    }
}

public class ActionPlanSupportingTextReviewResponse
{
    // [JsonRequired] makes deserialisation fail (and so trigger a retry) if the model omits a property,
    // rather than silently defaulting MetRequirements to DidNotMeetRequirements.
    [JsonRequired]
    public ActionPlanReviewResponseMetRequirements MetRequirements { get; set; }
    [JsonRequired]
    public string Feedback { get; set; }
}
