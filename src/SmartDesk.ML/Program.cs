using Microsoft.ML;
using Microsoft.ML.Data;

// ── Paths ─────────────────────────────────────────────────────
var dataPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Data", "tickets.csv");
var modelsDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "SmartDesk.Infrastructure", "MLModels");
Directory.CreateDirectory(modelsDir);

var categoryModelPath = Path.Combine(modelsDir, "category_model.zip");
var priorityModelPath = Path.Combine(modelsDir, "priority_model.zip");

var mlContext = new MLContext(seed: 42);

// ── Load training data ────────────────────────────────────────
Console.WriteLine("Loading training data...");
var data = mlContext.Data.LoadFromTextFile<TicketData>(
    dataPath, hasHeader: true, separatorChar: ',');

// ── Train Category Model ──────────────────────────────────────
Console.WriteLine("Training Category model...");
var categoryPipeline = mlContext.Transforms.Conversion
    .MapValueToKey("Label", nameof(TicketData.Category))
    .Append(mlContext.Transforms.Text.FeaturizeText(
        "Features", nameof(TicketData.Text)))
    .Append(mlContext.MulticlassClassification.Trainers
        .SdcaMaximumEntropy("Label", "Features"))
    .Append(mlContext.Transforms.Conversion
        .MapKeyToValue("PredictedLabel"));

var categoryModel = categoryPipeline.Fit(data);
mlContext.Model.Save(categoryModel, data.Schema, categoryModelPath);

var categoryMetrics = mlContext.MulticlassClassification
    .Evaluate(categoryModel.Transform(data), "Label");
Console.WriteLine($"Category Accuracy: {categoryMetrics.MicroAccuracy:P1}");
Console.WriteLine($"Category model saved to: {categoryModelPath}");

// ── Train Priority Model ──────────────────────────────────────
Console.WriteLine("\nTraining Priority model...");
var priorityPipeline = mlContext.Transforms.Conversion
    .MapValueToKey("Label", nameof(TicketData.Priority))
    .Append(mlContext.Transforms.Text.FeaturizeText(
        "Features", nameof(TicketData.Text)))
    .Append(mlContext.MulticlassClassification.Trainers
        .SdcaMaximumEntropy("Label", "Features"))
    .Append(mlContext.Transforms.Conversion
        .MapKeyToValue("PredictedLabel"));

var priorityModel = priorityPipeline.Fit(data);
mlContext.Model.Save(priorityModel, data.Schema, priorityModelPath);

var priorityMetrics = mlContext.MulticlassClassification
    .Evaluate(priorityModel.Transform(data), "Label");
Console.WriteLine($"Priority Accuracy:  {priorityMetrics.MicroAccuracy:P1}");
Console.WriteLine($"Priority model saved to: {priorityModelPath}");

// ── Test predictions ──────────────────────────────────────────
Console.WriteLine("\n── Sample Predictions ──");
var categoryEngine = mlContext.Model.CreatePredictionEngine<TicketData, LabelPrediction>(categoryModel);
var priorityEngine  = mlContext.Model.CreatePredictionEngine<TicketData, LabelPrediction>(priorityModel);

var testTexts = new[]
{
    "I cannot login to my account",
    "App crashes when I click submit",
    "Charged twice for my subscription",
    "Please add dark mode feature",
    "Database timeout error on dashboard"
};

foreach (var text in testTexts)
{
    var input = new TicketData { Text = text };
    var cat = categoryEngine.Predict(input).PredictedLabel;
    var pri = priorityEngine.Predict(input).PredictedLabel;
    Console.WriteLine($"  \"{text}\"");
    Console.WriteLine($"   → Category: {cat}  Priority: {pri}\n");
}

Console.WriteLine("Training complete!");

// ── Data classes (must be below top-level statements) ─────────
class TicketData
{
    [LoadColumn(0)] public string Text { get; set; } = string.Empty;
    [LoadColumn(1)] public string Category { get; set; } = string.Empty;
    [LoadColumn(2)] public string Priority { get; set; } = string.Empty;
}

class LabelPrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = string.Empty;
}
