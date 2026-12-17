using Microsoft.Extensions.Logging;
using Microsoft.ML;
using Microsoft.ML.Data;
using SmartDesk.Application.Interfaces;

namespace SmartDesk.Infrastructure.Services;

public class MLService : IMLService
{
    private readonly PredictionEngine<TicketInput, LabelPrediction> _categoryEngine;
    private readonly PredictionEngine<TicketInput, LabelPrediction> _priorityEngine;
    private readonly ILogger<MLService> _logger;

    public MLService(ILogger<MLService> logger)
    {
        _logger = logger;
        var mlContext = new MLContext(seed: 42);

        var basePath = Path.Combine(AppContext.BaseDirectory, "MLModels");
        var categoryPath = Path.Combine(basePath, "category_model.zip");
        var priorityPath = Path.Combine(basePath, "priority_model.zip");

        if (File.Exists(categoryPath) && File.Exists(priorityPath))
        {
            var categoryModel = mlContext.Model.Load(categoryPath, out _);
            var priorityModel = mlContext.Model.Load(priorityPath, out _);

            _categoryEngine = mlContext.Model
                .CreatePredictionEngine<TicketInput, LabelPrediction>(categoryModel);
            _priorityEngine = mlContext.Model
                .CreatePredictionEngine<TicketInput, LabelPrediction>(priorityModel);
        }
        else
        {
            _logger.LogWarning("ML models not found. Using default predictions.");
            _categoryEngine = null!;
            _priorityEngine = null!;
        }
    }

    public string PredictCategory(string text)
    {
        if (_categoryEngine == null) return "Bug";
        try
        {
            return _categoryEngine.Predict(new TicketInput { Text = text }).PredictedLabel;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Category prediction failed.");
            return "Bug";
        }
    }

    public string PredictPriority(string text)
    {
        if (_priorityEngine == null) return "Medium";
        try
        {
            return _priorityEngine.Predict(new TicketInput { Text = text }).PredictedLabel;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Priority prediction failed.");
            return "Medium";
        }
    }
}

class TicketInput
{
    public string Text { get; set; } = string.Empty;
    // The trained model's pipeline includes MapValueToKey on these columns;
    // they must exist in the schema even at prediction time (empty string is fine).
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
}

class LabelPrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = string.Empty;
}
