using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

var ml = new MLContext(seed: 1);

string csvPath = Path.Combine(AppContext.BaseDirectory, "book-ratings.csv");
IDataView data = ml.Data.LoadFromTextFile<BookRating>(
    csvPath, hasHeader: true, separatorChar: ',');

var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

var options = new MatrixFactorizationTrainer.Options
{
    MatrixColumnIndexColumnName = "UserKey",
    MatrixRowIndexColumnName = "BookKey",
    LabelColumnName = "Label",
    NumberOfIterations = 50,
    ApproximationRank = 64
};

var pipeline = ml.Transforms.Conversion.MapValueToKey("UserKey", "UserId")
    .Append(ml.Transforms.Conversion.MapValueToKey("BookKey", "BookId"))
    .Append(ml.Recommendation().Trainers.MatrixFactorization(options));

ITransformer model = pipeline.Fit(split.TrainSet);
var m = ml.Regression.Evaluate(model.Transform(split.TestSet));

Console.WriteLine($"RMSE = {m.RootMeanSquaredError:0.00}");
Console.WriteLine($"R²   = {m.RSquared:0.00}");
Console.WriteLine(new string('-', 60));

string modelPath = Path.Combine(AppContext.BaseDirectory, "BookRecommender.zip");
ml.Model.Save(model, data.Schema, modelPath);

// --- EXPERIMENT ÎNTREBAREA #2: Precision@5 (C1, C2, C3) ---
var allRatings = ml.Data.CreateEnumerable<BookRating>(data, reuseRowObject: false).ToList();
var trainRatings = ml.Data.CreateEnumerable<BookRating>(split.TrainSet, reuseRowObject: false).ToList();
var testRatings = ml.Data.CreateEnumerable<BookRating>(split.TestSet, reuseRowObject: false).ToList();

var totalCountsPerUser = allRatings
    .GroupBy(r => (int)r.UserId)
    .ToDictionary(g => g.Key, g => g.Count());

var trainBooksByUser = trainRatings
    .GroupBy(r => (int)r.UserId)
    .ToDictionary(g => g.Key, g => g.Select(x => (int)x.BookId).ToHashSet());

var relevantTestBooksByUser = testRatings
    .Where(r => r.Rating >= 4.0f)
    .GroupBy(r => (int)r.UserId)
    .ToDictionary(g => g.Key, g => g.Select(x => (int)x.BookId).ToHashSet());

var allBookIds = allRatings.Select(r => (int)r.BookId).Distinct().ToList();

// Regula R1 (Cele mai populare cărți pe setul de antrenare: după Count, apoi Avg)
var popularBooks = trainRatings
    .GroupBy(r => (int)r.BookId)
    .Select(g => new
    {
        BookId = g.Key,
        Count = g.Count(),
        Avg = g.Average(x => x.Rating)
    })
    .OrderByDescending(x => x.Count)
    .ThenByDescending(x => x.Avg)
    .Select(x => x.BookId)
    .ToList();

var engine = ml.Model.CreatePredictionEngine<BookRating, BookRatingPrediction>(model);
const int k = 5;

double EvaluateConfig(int? minRatingsThreshold)
{
    var precisions = new List<double>();

    foreach (var (userId, relevantBooks) in relevantTestBooksByUser)
    {
        if (relevantBooks.Count == 0) continue;

        var seenInTrain = trainBooksByUser.GetValueOrDefault(userId) ?? new HashSet<int>();
        int userRatingCount = totalCountsPerUser.GetValueOrDefault(userId, 0);

        List<int> recommended;
        bool useMf = minRatingsThreshold.HasValue && userRatingCount >= minRatingsThreshold.Value;

        if (useMf)
        {
            recommended = allBookIds
                .Where(bookId => !seenInTrain.Contains(bookId))
                .Select(bookId => new
                {
                    BookId = bookId,
                    Score = engine.Predict(new BookRating { UserId = userId, BookId = bookId }).Score
                })
                .Where(x => !float.IsNaN(x.Score))
                .OrderByDescending(x => x.Score)
                .Take(k)
                .Select(x => x.BookId)
                .ToList();
        }
        else
        {
            recommended = popularBooks
                .Where(bookId => !seenInTrain.Contains(bookId))
                .Take(k)
                .ToList();
        }

        if (recommended.Count == 0) continue;

        int hits = recommended.Count(bookId => relevantBooks.Contains(bookId));
        precisions.Add((double)hits / k);
    }

    return precisions.Count > 0 ? precisions.Average() : 0.0;
}

double pC1 = EvaluateConfig(null); // C1: doar Regula R1 (cele mai populare)
double pC2 = EvaluateConfig(20);   // C2: MF pentru cititori cu >= 20 evaluări, altfel R1
double pC3 = EvaluateConfig(23);   // C3: MF pentru cititori cu >= 23 evaluări, altfel R1

Console.WriteLine($"C1 (Regula R1 - Cele mai populare) : Precision@{k} = {pC1:P2} ({pC1:0.0000})");
Console.WriteLine($"C2 (MF >= 20 evaluări, altfel R1)  : Precision@{k} = {pC2:P2} ({pC2:0.0000})");
Console.WriteLine($"C3 (MF >= 23 evaluări, altfel R1)  : Precision@{k} = {pC3:P2} ({pC3:0.0000})");

public class BookRating
{
    [LoadColumn(0)] public float UserId { get; set; }
    [LoadColumn(1)] public float BookId { get; set; }
    [LoadColumn(2), ColumnName("Label")] public float Rating { get; set; }
}

public class BookRatingPrediction
{
    public float Score { get; set; }
}