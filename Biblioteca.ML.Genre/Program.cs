// See https://aka.ms/new-console-template for more information
using Microsoft.ML;
using Microsoft.ML.Data;

var ml = new MLContext(seed: 1);

string csvPath = Path.Combine(AppContext.BaseDirectory, "book-descriptions.csv");
IDataView data = ml.Data.LoadFromTextFile<BookText>(
    csvPath,
    hasHeader: true, separatorChar: ',', allowQuoting: true);

var split = ml.Data.TrainTestSplit(data, testFraction: 0.9);          // (E4)

var pipeline = ml.Transforms.Conversion.MapValueToKey("Label", nameof(BookText.Genre))
    .Append(ml.Transforms.Text.FeaturizeText("Features",              // (E3)
        nameof(BookText.Description)))
    .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy(   // (E2)
        "Label", "Features"))
     
    .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

var model = pipeline.Fit(split.TrainSet);
var m = ml.MulticlassClassification.Evaluate(
    model.Transform(split.TrainSet));                                   // (E5)

Console.WriteLine($"MicroAccuracy: {m.MicroAccuracy:P1}");
Console.WriteLine($"MacroAccuracy: {m.MacroAccuracy:P1}");
Console.WriteLine(m.ConfusionMatrix.GetFormattedConfusionTable());

string modelPath = Path.Combine(AppContext.BaseDirectory, "GenreClassifier.zip");
ml.Model.Save(model, data.Schema, modelPath);

public class BookText
{
    [LoadColumn(0)] public string Description { get; set; } = "";
    [LoadColumn(1)] public string Genre { get; set; } = "";
}

public class GenrePrediction
{
    [ColumnName("PredictedLabel")] public string Genre { get; set; } = "";
    public float[] Score { get; set; } = [];
}
