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
        
        string prompt = @$"""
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

            Your job is to assess whether the employer's Supporting Text meets the requirements that have been asked of them.
            We only allow 100 words for the employer's Supporting Text, so they don't have space to write extensively about this.
            We also ask them to answer another question as part of their Supporting Text (which we don't need you to assess) so there is even less space for their answer. 

            Respond with ONLY a JSON object in this exact format, with no other text:
            {{
              ""MetRequirements"": ""FullyMetRequirements"" | ""PartiallyMetRequirements"" | ""DidNotMeetRequirements"",
              ""Feedback"": ""Brief explanation of your assessment (1-2 sentences)""
            }}

            Use:
            - ""FullyMetRequirements"" if the Supporting Text correctly and fully addresses the question
            - ""PartiallyMetRequirements"" if the Supporting Text is partially correct or unclear
            - ""DidNotMeetRequirements"" if the Supporting Text is incorrect or does not address the question

            The employer has supplied the following supporting text:
            {actionInActionPlan.SupportingText}

            """;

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
