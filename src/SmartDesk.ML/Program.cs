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
var allData = mlContext.Data.LoadFromTextFile<TicketData>(
    dataPath, hasHeader: true, separatorChar: ',');

// ── 80/20 Train-Test Split ────────────────────────────────────
// 80% used to train, 20% held back to honestly evaluate the model
var split = mlContext.Data.TrainTestSplit(allData, testFraction: 0.2, seed: 42);
var trainData = split.TrainSet;
var testData  = split.TestSet;

int totalRows  = mlContext.Data.CreateEnumerable<TicketData>(allData,  reuseRowObject: false).Count();
int trainRows  = mlContext.Data.CreateEnumerable<TicketData>(trainData, reuseRowObject: false).Count();
int testRows   = mlContext.Data.CreateEnumerable<TicketData>(testData,  reuseRowObject: false).Count();
Console.WriteLine($"Dataset: {totalRows} total → {trainRows} train / {testRows} test (80/20 split)");

// ── Train Category Model ──────────────────────────────────────
Console.WriteLine("\nTraining Category model...");
var categoryPipeline = mlContext.Transforms.Conversion
    .MapValueToKey("Label", nameof(TicketData.Category))
    .Append(mlContext.Transforms.Text.FeaturizeText(
        "Features", nameof(TicketData.Text)))
    .Append(mlContext.MulticlassClassification.Trainers
        .SdcaMaximumEntropy("Label", "Features"))
    .Append(mlContext.Transforms.Conversion
        .MapKeyToValue("PredictedLabel"));

// Train on 80%, then save the FULL-data model for production use
var categoryModel = categoryPipeline.Fit(trainData);
var categoryTestMetrics = mlContext.MulticlassClassification
    .Evaluate(categoryModel.Transform(testData), "Label");
Console.WriteLine($"Category Test Accuracy : {categoryTestMetrics.MicroAccuracy:P1}  (on {testRows} unseen examples)");
Console.WriteLine($"Category Log-Loss      : {categoryTestMetrics.LogLoss:F3}  (lower = better; 0 = perfect)");

// Retrain on ALL data for production so the saved model benefits from every example
var categoryModelFull = categoryPipeline.Fit(allData);
mlContext.Model.Save(categoryModelFull, allData.Schema, categoryModelPath);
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

var priorityModel = priorityPipeline.Fit(trainData);
var priorityTestMetrics = mlContext.MulticlassClassification
    .Evaluate(priorityModel.Transform(testData), "Label");
Console.WriteLine($"Priority Test Accuracy : {priorityTestMetrics.MicroAccuracy:P1}  (on {testRows} unseen examples)");
Console.WriteLine($"Priority Log-Loss      : {priorityTestMetrics.LogLoss:F3}  (lower = better; 0 = perfect)");

// Retrain on ALL data for production
var priorityModelFull = priorityPipeline.Fit(allData);
mlContext.Model.Save(priorityModelFull, allData.Schema, priorityModelPath);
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
